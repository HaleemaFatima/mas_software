"use client";
// Simulation tab: runs the discrete event simulation and shows tables, Gantt charts and graphs.
import { Fragment, useState } from "react";
import { api, clock, num, whole, type Data, type Draw, type Params, type PriorityDraw, type Sim } from "@/lib/api";
import { Card, ErrorBox, Field, Select, Table, Tiles } from "@/components/ui";
import { useLoading } from "@/components/loading";
import { Bars, Lines, Reveal } from "@/components/charts";
import { CustomerGantt, Gantt } from "@/components/gantt";
import { CdfSection, Histogram, SimSettings, useRunOnOpen, useSimSettings } from "@/components/shared";

type Props = { data: Data; params: Params | null };
type SimulateAnswer = { draws: Draw[]; result: Sim; repeats: boolean; zeroTimes: number; priorities: PriorityDraw[] | null; effectiveSeeds?: { arrival: number; service: number; priority: number | null } };

const MAX_ROWS = 200; // tables show this many rows

// "08:00" -> 480 minutes; "" -> null; anything else -> error
function readOpening(text: string): number | null {
  if (!text.trim()) return null;
  const m = /^(\d{1,2}):(\d{2})$/.exec(text.trim());
  if (!m || Number(m[1]) > 23 || Number(m[2]) > 59) throw new Error("Opening time must be HH:MM, or empty.");
  return Number(m[1]) * 60 + Number(m[2]);
}

export function SimulationTab({ data, params }: Props) {
  const settings = useSimSettings(params, "20");
  const [source, setSource] = useState("data");
  const changeSource = (next: string) => { setSource(next); setSim(null); setDraws([]); setPriorityDraws([]); setEffectiveSeeds(undefined); setError(""); };
  const [opening, setOpening] = useState("08:00");
  const [discipline, setDiscipline] = useState("fcfs"); // "fcfs" or "priority"
  const [levels, setLevels] = useState("3");
  const [effectiveSeeds, setEffectiveSeeds] = useState<SimulateAnswer["effectiveSeeds"]>();
  const [priorityDraws, setPriorityDraws] = useState<PriorityDraw[]>([]);
  const [sim, setSim] = useState<Sim | null>(null);
  const [draws, setDraws] = useState<Draw[]>([]); // the random numbers used
  const [zeroTimes, setZeroTimes] = useState(0);  // normal times that were below 0
  const [repeats, setRepeats] = useState(false);  // the LCG repeated a number
  const [isClockTime, setIsClockTime] = useState(false);
  const [error, setError] = useState("");
  const { go, loader, id } = useLoading();

  // Dataset times are shown as 08:30; random times as plain minutes
  const time = isClockTime ? clock : (x: number) => num(x, 2);

  const priorityLevels = () => discipline === "priority" ? whole(levels, "Priority levels") : null;
  const disciplineText = discipline === "priority" ? `Priority (${levels} levels, 1 = highest)` : "FCFS";

  async function replayDataset(auto: boolean) {
    const request = { ...data, c: whole(settings.form.c, "Servers"), opening: readOpening(opening), priorityLevels: priorityLevels() };
    const loading = ["Replaying the dataset", `Customers: ${data.arrivals.length}, servers: ${settings.form.c}`, `Opening time: ${opening || "first arrival"}`, `Queue: ${disciplineText}`, "Building the event list and Gantt chart"];
    await go(auto ? null : loading, async () => {
      const answer = await api<Sim>("replay", request);
      return () => { setSim(answer); setDraws([]); setPriorityDraws([]); setEffectiveSeeds(undefined); setIsClockTime(true); setRepeats(false); setZeroTimes(0); setError(""); };
    });
  }

  async function simulateRandom(auto: boolean) {
    const request = { ...(source === "lcg" ? settings.request() : settings.randomRequest()), priorityLevels: priorityLevels() };
    const f = settings.form;
    const loading = ["Running simulation", `Customers: ${f.n}, servers: ${f.c}`, `Arrivals: ${f.arrivalKind}, service: ${f.serviceKind}`, `Queue: ${disciplineText}`, source === "lcg" ? "Generating LCG random numbers" : "Generating built-in random numbers"];
    await go(auto ? null : loading, async () => {
      const answer = await api<SimulateAnswer>(source === "lcg" ? "simulate" : "simulate-random", request);
      return () => { setSim(answer.result); setDraws(answer.draws); setPriorityDraws(answer.priorities ?? []); setEffectiveSeeds(answer.effectiveSeeds); setIsClockTime(false); setRepeats(answer.repeats); setZeroTimes(answer.zeroTimes); setError(""); };
    });
  }

  async function run(auto = false) {
    try {
      if (source === "data") await replayDataset(auto);
      else await simulateRandom(auto);
    } catch (e) {
      setSim(null);
      setDraws([]);
      setError((e as Error).message);
    }
  }
  useRunOnOpen(() => run(true));

  return (
    <>
      <Card title={discipline === "priority" ? "Discrete event simulation (priority)" : "Discrete event simulation (FCFS)"}>
        <div className="row">
          <Select label="Source" value={source} onChange={changeSource} options={[["random", "Random numbers"], ["lcg", "LCG"], ["data", "Replay dataset"]]} />
          <Field label="Servers" value={settings.form.c} onChange={settings.set("c")} />
          {source === "data" && <Field label="Opening time" value={opening} onChange={setOpening} />}
          <Select label="Queue discipline" value={discipline} onChange={setDiscipline} options={[["fcfs", "Without priority (FCFS)"], ["priority", "With priority (non-preemptive)"]]} />
          {discipline === "priority" && <Field label="Priority levels" value={levels} onChange={setLevels} />}
        </div>
        {discipline === "priority" && <p className="note">Each customer gets a priority from an independent random stream: 1 + floor(R x levels). 1 is the highest. A customer in service is never interrupted.</p>}
        {source !== "data" && <SimSettings settings={settings} showLcg={source === "lcg"} />}
        {loader}
        <button onClick={() => run()}>Run simulation</button>
        <ErrorBox text={error} />
      </Card>

      {source !== "data" && <CdfSection settings={settings} />}

      {sim && (
        <Fragment key={id}>
          {zeroTimes > 0 && <p className="error" role="alert">{zeroTimes} zero durations were generated.</p>}
          {repeats && <p className="error" role="alert">Warning: these LCG settings repeat the same numbers, so the results are not reliable. Use a larger m or different values.</p>}

          <Card title="Summary">
            {effectiveSeeds && <p className="note">Built-in RNG seeds for this run: arrival {effectiveSeeds.arrival}, service {effectiveSeeds.service}{effectiveSeeds.priority != null ? `, priority ${effectiveSeeds.priority}` : ""}.</p>}
            <Tiles items={[["Rho", num(sim.rho)], ["Lq", num(sim.lq)], ["Wq", num(sim.wq)], ["W", num(sim.w)], ["L", num(sim.l)], ["Duration", num(sim.duration, 2)]]} />
            <Table head={["Server", "Busy", "Idle", "Utilisation"]} rows={sim.servers.map((x) => [x.server, num(x.busy, 2), num(x.idle, 2), num(x.utilisation * 100, 2) + " %"])} />
          </Card>

          {sim.priorities.length > 0 && (
            <Card title="Results by priority (1 = highest)">
              <Table head={["Priority", "Customers", "Average wait (Wq)", "Average turnaround (W)"]} rows={sim.priorities.map((p) => [p.priority, p.customers, num(p.wq, 2), num(p.w, 2)])} />
              <Bars label="Average wait and turnaround by priority" data={sim.priorities.map((p) => ({ Priority: `P${p.priority}`, Wq: p.wq, W: p.w }))} x="Priority" series={["Wq", "W"]} />
            </Card>
          )}

          <Card title="Gantt chart">
            {sim.customers.length <= 500 && sim.servers.length <= 50
              ? <Reveal><Gantt sim={sim} format={time} /></Reveal>
              : <p>Shown for up to 500 customers and 50 servers.</p>}
          </Card>
          <Card title="Customer timeline"><Reveal><CustomerGantt sim={sim} format={time} /></Reveal></Card>

          <Card title="Queue length over time">
            <Lines label="Queue length over time" data={sim.events.map((e) => ({ Time: e.time, "Queue length": e.queueLength }))} x="Time" y="Queue length" step format={time} />
          </Card>
          <Card title="Waiting time per customer">
            <Lines label="Waiting time per customer" data={sim.customers.map((c) => ({ Customer: c.id, Wait: c.wait }))} x="Customer" y="Wait" format={(x) => num(x, 0)} />
          </Card>
          <Card title="Inter-arrival time vs time">
            <Lines label="Inter-arrival time against arrival time" data={sim.customers.slice(1).map((c, i) => ({ Time: c.arrival, "Inter-arrival": c.arrival - sim.customers[i].arrival }))} x="Time" y="Inter-arrival" format={time} />
          </Card>
          <Card title="Turnaround time per customer">
            <Lines label="Turnaround time per customer" data={sim.customers.map((c) => ({ Customer: c.id, Turnaround: c.inSystem }))} x="Customer" y="Turnaround" format={(x) => num(x, 0)} />
            <p className="note">Turnaround = service end - arrival (time in system, W).</p>
          </Card>
          <div className="grid2">
            <Histogram title="Distribution of waiting times" data={sim.customers.map((c) => c.wait)} />
            <Card title="Server busy and idle time">
              {sim.servers.length <= 50
                ? <Bars label="Busy and idle time per server" data={sim.servers.map((x) => ({ Server: `S${x.server}`, Busy: x.busy, Idle: x.idle }))} x="Server" series={["Busy", "Idle"]} />
                : <p>Shown for up to 50 servers.</p>}
            </Card>
          </div>

          {priorityDraws.length > 0 && (
            <Card title="Priority random numbers">
              <Table head={["#", "X", "R", "Priority = 1 + floor(R x levels)"]} rows={priorityDraws.slice(0, MAX_ROWS).map((p) => [p.customer, p.x < 0 ? "-" : p.x, num(p.r, 6), p.priority])} />
            </Card>
          )}
          {draws.length > 0 && (
            <Card title="Random number and duration trace">
              <Table
                head={["Customer", "X arrival", "Arrival random U", "Inter-arrival", "Arrival time", "X service", "Service random U", "Service time", "Service start", "Service end", "Waiting time"]}
                rows={draws.slice(0, MAX_ROWS).map((d, i) => [d.customer, d.xArrival < 0 ? "-" : d.xArrival, num(d.rArrival, 6), num(d.gap), num(d.arrival), d.xService < 0 ? "-" : d.xService, num(d.rService, 6), num(d.service), num(sim.customers[i].start), num(sim.customers[i].end), num(sim.customers[i].wait)])}
              />
              <p className="note">Each U maps through the selected distribution&apos;s inverse CDF to the exact generated duration.</p>
            </Card>
          )}
          <Card title="Customer table">
            <Table
              head={["#", ...(sim.priorities.length ? ["Priority"] : []), "Arrival", "Service start", "Service time", "Service end", "Wait", "Turnaround", "Server"]}
              rows={sim.customers.slice(0, MAX_ROWS).map((c) => [c.id, ...(sim.priorities.length ? [c.priority] : []), time(c.arrival), time(c.start), num(c.service, 2), time(c.end), num(c.wait, 2), num(c.inSystem, 2), c.server])}
            />
          </Card>
          <Card title="Event log">
            <Table
              head={["Time", "Event", "Customer", "Queue length", "Busy servers"]}
              rows={sim.events.slice(0, MAX_ROWS).map((e) => [time(e.time), e.type, e.customer || "-", e.queueLength, e.busyServers])}
            />
          </Card>
          {sim.customers.length > MAX_ROWS && <p className="note">Tables show the first {MAX_ROWS} rows. The averages use all customers.</p>}
        </Fragment>
      )}
    </>
  );
}
