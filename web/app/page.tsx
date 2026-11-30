"use client";
import { Fragment, useEffect, useState } from "react";
import { api, clock, exactTime, num, short, val, whole, type Bin, type Chi, type Compare, type Curve, type Data, type Draw, type ModelAnswer, type Params, type Sim } from "@/lib/api";
import { Card, ErrorBox, Field, Select, Table, Tiles } from "@/components/ui";
import { useLoading } from "@/components/loading";
import { Bars, CustomerGantt, Gantt, Lines, MultiLines, Reveal } from "@/components/charts";

const KEY = "mas-data";
const ABOUT: Record<string, string> = {
  Data: "View, edit or replace the customer data",
  "Chi-square": "Test which distribution the data follows",
  Models: "Single and multi server formulas with steps",
  Simulation: "Discrete event simulation, Gantt charts and graphs",
  Compare: "Simulation results against the formulas",
};
const TABS = ["Data", "Chi-square", "Models", "Simulation", "Compare"];

function load(): Data | null {
  try {
    const d = JSON.parse(localStorage.getItem(KEY) ?? "null");
    return Array.isArray(d?.arrivals) && Array.isArray(d?.service) && d.arrivals.length === d.service.length ? d : null;
  } catch { return null; }
}

export default function Home() {
  const [tab, setTab] = useState(TABS[0]);
  const [data, setData] = useState<Data | null>(null);
  const [params, setParams] = useState<Params | null>(null);
  const [error, setError] = useState("");

  async function change(next: Data) {
    setData(next);
    try { localStorage.setItem(KEY, JSON.stringify(next)); } catch { /* storage may be blocked */ }
    try { setParams(await api<Params>("analyse", next)); setError(""); }
    catch (e) { setParams(null); setError((e as Error).message); }
  }
  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const start = load() ?? await api<Data>("sample");
        if (active) await change(start);
      } catch (e) { if (active) setError((e as Error).message); }
    })();
    return () => { active = false; };
  }, []);

  const key = JSON.stringify(params);
  return (
    <div className="shell">
      <aside><header><div className="logo" aria-hidden="true"><i /><i /><i /></div><h1>MAS Simulator</h1><p>Queuing models and simulation</p></header>
      <nav>{TABS.map((t) => <button key={t} className={t === tab ? "on" : ""} aria-current={t === tab ? "page" : undefined} onClick={() => setTab(t)}>{t}</button>)}</nav></aside>
      <main>
      <div className="title" key={tab}><h1>{tab}</h1><p>{ABOUT[tab]}</p></div>
      <ErrorBox text={error} />
      {data && tab === "Data" && <DataTab data={data} params={params} change={change} />}
      {data && tab === "Chi-square" && <ChiTab data={data} />}
      {tab === "Models" && <ModelsTab key={key} params={params} />}
      {data && tab === "Simulation" && <SimTab key={key} data={data} params={params} />}
      {tab === "Compare" && <CompareTab key={key} params={params} />}
      </main>
    </div>
  );
}

// ---------- Data ----------
function DataTab({ data, params, change }: { data: Data; params: Params | null; change: (d: Data) => Promise<void> }) {
  const [draft, setDraft] = useState(() => data.arrivals.map((a, i) => [exactTime(a), String(data.service[i])]));
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");

  function reset(d: Data) { setDraft(d.arrivals.map((a, i) => [exactTime(a), String(d.service[i])])); }
  const csv = () => "ArrivalTime,ServiceTime_Min\n" + draft.map((r) => r.join(",")).join("\n");
  const { go, loader } = useLoading();
  async function use(title: string, read: () => Promise<Data>) {
    try { await go([title, "Checking every row", "Calculating Lambda, Mu, Ca and Cs"], async () => { const d = await read(); return () => { reset(d); change(d); setError(""); setSaved("Data applied."); }; }); }
    catch (e) { setError((e as Error).message); setSaved(""); }
  }
  function edit(i: number, j: number, v: string) { setSaved(""); setDraft(draft.map((r, k) => k === i ? r.map((c, m) => m === j ? v : c) : r)); }
  function download() {
    const url = URL.createObjectURL(new Blob([csv()], { type: "text/csv" }));
    const a = document.createElement("a");
    a.href = url; a.download = "mas-data.csv"; a.click();
    URL.revokeObjectURL(url);
  }
  return (
    <>
      {loader}<Card title="Dataset">
        <p className="note">Starts with a 20-customer sample dataset. Edit the table or upload a CSV with ArrivalTime (HH:MM) and ServiceTime_Min columns, then apply.</p>
        <div className="row">
          <label className="button">Upload CSV<input type="file" accept=".csv" hidden onChange={async (e) => {
            const input = e.target; const file = input.files?.[0];
            if (file) await use(`Reading ${file.name}`, async () => api<Data>("csv", { text: await file.text() }));
            input.value = "";
          }} /></label>
          <button onClick={() => use("Applying your changes", () => api<Data>("csv", { text: csv() }))}>Apply changes</button>
          <button onClick={() => setDraft([...draft, ["", ""]])}>Add row</button>
          <button onClick={download}>Download CSV</button>
          <button onClick={() => use("Loading the sample dataset", () => api<Data>("sample"))}>Reset to sample</button>
        </div>
        <ErrorBox text={error} />{saved && <p role="status">{saved}</p>}
        <div className="scroll tall"><table>
          <thead><tr><th>#</th><th>Arrival</th><th>Service (min)</th><th></th></tr></thead>
          <tbody>{draft.map((r, i) => (
            <tr key={i}><td>{i + 1}</td>
              {[0, 1].map((j) => <td key={j}><input aria-label={`${j ? "Service" : "Arrival"} ${i + 1}`} value={r[j]} onChange={(e) => edit(i, j, e.target.value)} /></td>)}
              <td><button onClick={() => { setSaved(""); setDraft(draft.filter((_, k) => k !== i)); }}>Delete</button></td></tr>
          ))}</tbody>
        </table></div>
      </Card>
      {params && <Card title="Calculated from the data"><Tiles items={[
        ["Lambda (per min)", num(params.lambda, 6)], ["Mu (per min)", num(params.mu, 6)], ["Ca", num(params.ca)], ["Cs", num(params.cs)],
        ["Mean inter-arrival", num(params.meanInterArrival)], ["Mean service", num(params.meanService)]]} /></Card>}
      {params && <div className="grid2">
        <Histogram title="Inter-arrival times (min)" data={data.arrivals.slice(1).map((x, i) => x - data.arrivals[i])} />
        <Histogram title="Service times (min)" data={data.service} />
      </div>}
    </>
  );
}

// Runs once when a tab opens, so graphs appear immediately
function useOnce(run: () => Promise<void>) {
  useEffect(() => {
    const timer = setTimeout(run, 0);
    return () => clearTimeout(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);
}

function Histogram({ title, data }: { title: string; data: number[] }) {
  const [bins, setBins] = useState<Bin[]>([]);
  const key = JSON.stringify(data);
  useEffect(() => {
    let active = true;
    api<Bin[]>("histogram", { data: JSON.parse(key), classes: 6 }).then((b) => { if (active) setBins(b); }).catch(() => { if (active) setBins([]); });
    return () => { active = false; };
  }, [key]);
  return <Card title={title}>{bins.length ? <Bars label={title} data={bins.map((x) => ({ Class: x.class, Count: x.count }))} x="Class" series={["Count"]} /> : <p className="note">No data to show.</p>}</Card>;
}

// ---------- Chi-square ----------
function ChiTab({ data }: { data: Data }) {
  const [f, setF] = useState({ kind: "exponential", source: "gaps", paste: "", a: "5", b: "10", classes: "5", upper: "4, 9, 15", interval: "15", alpha: "0.05" });
  const [r, setR] = useState<Chi | null>(null);
  const [error, setError] = useState("");
  const set = (k: keyof typeof f) => (v: string) => { setF({ ...f, [k]: v }); setR(null); };
  useOnce(() => run(true));
  const list = (s: string) => s.split(/[\s,;]+/).filter(Boolean).map(Number);
  const { go, loader, id } = useLoading();
  async function run(auto = false) {
    try {
      const gaps = data.arrivals.slice(1).map((x, i) => x - data.arrivals[i]);
      const values = f.kind === "poisson" ? data.arrivals : f.source === "gaps" ? gaps : f.source === "service" ? data.service : list(f.paste);
      if (f.kind === "exponential" && list(f.upper).some((x) => !Number.isFinite(x))) throw new Error("Class upper limits must be numbers, for example 4, 9, 15.");
      if (values.some((x) => !Number.isFinite(x))) throw new Error("The pasted data contains something that is not a number.");
      const name = { exponential: "Poisson (exponential times)", poisson: "Poisson (counts)", uniform: "Uniform", normal: "Normal" }[f.kind];
      await go(auto ? null : ["Running chi-square test", `Distribution: ${name}`, `Values: ${values.length}, alpha = ${f.alpha}`, "Comparing observed and expected counts"], async () => { const x = await api<Chi>("chi", { kind: f.kind, data: values, a: f.kind === "uniform" ? val(f.a, "a") : 0, b: f.kind === "uniform" ? val(f.b, "b") : 0, classes: f.kind === "exponential" ? 0 : whole(f.classes, "Classes"), upper: f.kind === "exponential" ? list(f.upper) : [], interval: f.kind === "poisson" ? val(f.interval, "Interval") : 0, alpha: val(f.alpha, "Alpha") }); return () => { setR(x); setError(""); }; });
    } catch (e) { setR(null); setError((e as Error).message); }
  }
  return (
    <>
      <Card title="Chi-square goodness of fit">
        <div className="row">
          <Select label="Distribution" value={f.kind} onChange={set("kind")} options={[["exponential", "Poisson: times (exponential)"], ["poisson", "Poisson: arrival counts"], ["uniform", "Uniform U(a,b)"], ["normal", "Normal"]]} />
          {f.kind !== "poisson" && <Select label="Data" value={f.source} onChange={set("source")} options={[["gaps", "Inter-arrival times"], ["service", "Service times"], ["paste", "Paste values"]]} />}
          {f.kind === "uniform" && <><Field label="a" value={f.a} onChange={set("a")} /><Field label="b" value={f.b} onChange={set("b")} /></>}
          {f.kind === "exponential" && <Field label="Class upper limits" value={f.upper} onChange={set("upper")} />}
          {f.kind !== "exponential" && <Field label="Classes" value={f.classes} onChange={set("classes")} />}
          {f.kind === "poisson" && <Field label="Interval (min)" value={f.interval} onChange={set("interval")} />}
          <Field label="Alpha" value={f.alpha} onChange={set("alpha")} />
        </div>
        {f.kind !== "poisson" && f.source === "paste" && <textarea aria-label="Values" rows={5} value={f.paste} onChange={(e) => set("paste")(e.target.value)} placeholder="6.12, 5.43, 8.37 ..." />}
        {loader}<button onClick={() => run()}>Run test</button><ErrorBox text={error} />
      </Card>
      {r && <Card key={id} title="Result">
        <Table head={["Class", "Tally", "Observed O", "Expected E", "(O-E)^2 / E"]} rows={r.rows.map((x) => [x.class, tally(x.observed), x.observed, num(x.expected), num(x.contribution)])} />
        <Tiles items={[["Chi-square", num(r.statistic)], ["Degrees of freedom", String(r.df)], [`Critical (alpha ${f.alpha})`, num(r.critical)], ["p-value", num(r.pValue)]]} />
        <p><b>{r.acceptH0 ? `Accept H0: ${num(r.statistic)} < ${num(r.critical)}. The data is consistent with this distribution.` : `Reject H0: ${num(r.statistic)} is not below ${num(r.critical)}. The data does not follow this distribution.`}</b></p>
        {r.acceptH0 && <p className="note">Statistically this means &quot;fail to reject H0&quot;.</p>}
        {r.lowExpected && <p className="note">Warning: some expected values are below 5, so use fewer classes or more data.</p>}
        <p className="note">{f.kind === "uniform" ? "a and b are given, so no parameter is estimated (p = 0)." : f.kind === "normal" ? "The mean and standard deviation are estimated from the data (p = 2)." : "The mean is estimated from the data (p = 1)."} {f.kind !== "uniform" && "M models need exponential times (Poisson arrivals); otherwise use G."}</p>
        <Bars label="Observed and expected counts" data={r.rows.map((x) => ({ Class: x.class, Observed: x.observed, Expected: x.expected }))} x="Class" series={["Observed", "Expected"]} />
      </Card>}
    </>
  );
}
const tally = (n: number) => (n > 40 ? String(n) : "||||/ ".repeat(Math.floor(n / 5)) + "|".repeat(n % 5));

// ---------- Models ----------
function ModelsTab({ params }: { params: Params | null }) {
  const [f, setF] = useState({ lambda: short(params?.lambda ?? 0.1), mu: short(params?.mu ?? 0.125), ca: short(params?.ca ?? 1), cs: short(params?.cs ?? 1), c: "2" });
  const [rows, setRows] = useState<ModelAnswer[]>([]);
  const [curve, setCurve] = useState<Curve[]>([]);
  const [pick, setPick] = useState("M/M/1");
  const [error, setError] = useState("");
  const set = (k: keyof typeof f) => (v: string) => { setF({ ...f, [k]: v }); setRows([]); setCurve([]); };
  useOnce(() => run(true));
  const { go, loader, id } = useLoading();
  async function run(auto = false) {
    try { const body = { lambda: val(f.lambda, "Lambda"), mu: val(f.mu, "Mu"), ca: val(f.ca, "Ca"), cs: val(f.cs, "Cs"), c: whole(f.c, "Servers") }; 
      await go(auto ? null : ["Calculating queuing models", `Lambda = ${f.lambda}, Mu = ${f.mu}`, `Ca = ${f.ca}, Cs = ${f.cs}, servers = ${f.c}`, "M/M/1, M/G/1, G/G/1, M/M/c, M/G/c, G/G/c"], async () => {
        const answers = await api<ModelAnswer[]>("models", body);
        if (answers.every((a) => a.error && a.error === answers[0].error)) throw new Error(answers[0].error ?? "");
        const points = await api<Curve[]>("curve", body);
        return () => { setRows(answers); setCurve(points); setError(""); };
      }); }
    catch (e) { setRows([]); setCurve([]); setError((e as Error).message); }
  }
  const good = rows.filter((r) => r.result);
  const chosen = rows.find((r) => r.name === pick);
  return (
    <>
      <Card title="Queuing models">
        <div className="row">
          <Field label="Lambda" value={f.lambda} onChange={set("lambda")} /><Field label="Mu (one server)" value={f.mu} onChange={set("mu")} />
          <Field label="Ca" value={f.ca} onChange={set("ca")} /><Field label="Cs" value={f.cs} onChange={set("cs")} /><Field label="Servers c (multi)" value={f.c} onChange={set("c")} />
        </div>
        {loader}<button onClick={() => run()}>Calculate</button><ErrorBox text={error} />
      </Card>
      {rows.length > 0 && <Card key={`r${id}`} title="Results">
        <Table head={["Model", "Rho", "Lq", "Wq", "W", "L", "Idle", "Type"]} rows={rows.map((r) => r.result
          ? [r.name, ...[r.result.rho, r.result.lq, r.result.wq, r.result.w, r.result.l, r.result.idle].map((x) => num(x)), r.result.isApproximation ? "Approximate" : "Exact"]
          : [r.name, "-", "-", "-", "-", "-", "-", r.error ?? ""])} />
        <Select label="Show steps for" value={pick} onChange={setPick} options={rows.map((r) => [r.name, r.name])} />
        <ol>{chosen?.result ? chosen.result.steps.map((s) => <li key={s}><code>{s}</code></li>) : <li>{chosen?.error}</li>}</ol>
      </Card>}
      {good.length > 0 && <div key={`g${id}`} className="grid2">
        <Card title="Waiting time by model (Wq and W)"><Bars label="Wq and W by model" data={good.map((r) => ({ Model: r.name, Wq: r.result!.wq, W: r.result!.w }))} x="Model" series={["Wq", "W"]} /></Card>
        <Card title="Customers by model (Lq and L)"><Bars label="Lq and L by model" data={good.map((r) => ({ Model: r.name, Lq: r.result!.lq, L: r.result!.l }))} x="Model" series={["Lq", "L"]} /></Card>
      </div>}
      {curve.length > 0 && <Card key={`c${id}`} title={`Wq as utilisation grows (servers: ${f.c})`}>
        <MultiLines label="Waiting time against utilisation" data={curve.map((p) => ({ Rho: num(p.rho, 2), [`M/M/${f.c}`]: p.m, [`M/G/${f.c}`]: p.mg, [`G/G/${f.c}`]: p.gg }))} x="Rho" series={[`M/M/${f.c}`, `M/G/${f.c}`, `G/G/${f.c}`]} />
        <details><summary>Show numbers</summary><Table head={["Rho", `M/M/${f.c}`, `M/G/${f.c}`, `G/G/${f.c}`]} rows={curve.map((p) => [num(p.rho, 2), num(p.m), num(p.mg), num(p.gg)])} /></details>
      </Card>}
    </>
  );
}

// ---------- Settings shared by Simulation and Compare ----------
const KINDS: [string, string][] = [["poisson", "Poisson (M)"], ["normal", "Normal (G)"], ["uniform", "Uniform (G)"]];
function useSettings(params: Params | null, n: string) {
  const [f, setF] = useState({
    n, c: "1", runs: "10", ak: "poisson", sk: "poisson", am: short(params?.meanInterArrival ?? 10), sm: short(params?.meanService ?? 8),
    ca: short(params?.ca ?? 1), cs: short(params?.cs ?? 1), seedA: "12345", seedS: "987654321", a: "16807", inc: "0", m: "2147483647",
  });
  const set = (k: keyof typeof f) => (v: string) => setF({ ...f, [k]: v });
  const lcg = (seed: string) => ({ seed: whole(seed, "Seed"), a: whole(f.a, "LCG a"), c: whole(f.inc, "LCG c"), m: whole(f.m, "LCG m") });
  const time = (kind: string, mean: string, cv: string, name: string) => ({ kind, mean: val(mean, `Mean ${name}`), cv: kind === "poisson" ? 1 : val(cv, `${name} variation`) });
  const body = () => ({ n: whole(f.n, "Customers"), c: whole(f.c, "Servers"), runs: whole(f.runs, "Replications"), arrival: time(f.ak, f.am, f.ca, "inter-arrival"), service: time(f.sk, f.sm, f.cs, "service"), arrivalLcg: lcg(f.seedA), serviceLcg: lcg(f.seedS) });
  return { f, set, body };
}
function Settings({ s }: { s: ReturnType<typeof useSettings> }) {
  const { f, set } = s;
  return (
    <>
      <div className="row">
        <Field label="Customers" value={f.n} onChange={set("n")} />
        <Select label="Arrival times" value={f.ak} options={KINDS} onChange={set("ak")} /><Field label="Mean inter-arrival" value={f.am} onChange={set("am")} />
        {f.ak !== "poisson" && <Field label="Ca" value={f.ca} onChange={set("ca")} />}
        <Select label="Service times" value={f.sk} options={KINDS} onChange={set("sk")} /><Field label="Mean service" value={f.sm} onChange={set("sm")} />
        {f.sk !== "poisson" && <Field label="Cs" value={f.cs} onChange={set("cs")} />}
      </div>
      <div className="row">
        <Field label="Arrival seed" value={f.seedA} onChange={set("seedA")} /><Field label="Service seed" value={f.seedS} onChange={set("seedS")} />
        <Field label="LCG a" value={f.a} onChange={set("a")} /><Field label="LCG c" value={f.inc} onChange={set("inc")} /><Field label="LCG m" value={f.m} onChange={set("m")} />
      </div>
      <p className="note">X(n+1) = (a X + c) mod m, R = X / m. Poisson means exponential times: -mean ln(1 - R). Normal: mean + sd Z, with values below 0 set to 0.</p>
    </>
  );
}

// ---------- Simulation ----------
function SimTab({ data, params }: { data: Data; params: Params | null }) {
  const s = useSettings(params, "20");
  const [mode, setMode] = useState("data");
  const [opening, setOpening] = useState("08:00");
  const [sim, setSim] = useState<Sim | null>(null);
  const [draws, setDraws] = useState<Draw[]>([]);
  const [zeros, setZeros] = useState(0);
  const [repeats, setRepeats] = useState(false);
  const [usedClock, setUsedClock] = useState(false);
  const [error, setError] = useState("");
  const time = usedClock ? clock : (x: number) => num(x, 2);

  const { go, loader, id } = useLoading();
  async function run(auto = false) {
    try {
      if (mode === "data") {
        const m = /^(\d{1,2}):(\d{2})$/.exec(opening.trim());
        if (opening.trim() && (!m || Number(m[1]) > 23 || Number(m[2]) > 59)) throw new Error("Opening time must be HH:MM, or empty.");
        await go(auto ? null : ["Replaying the dataset", `Customers: ${data.arrivals.length}, servers: ${s.f.c}`, `Opening time: ${opening || "first arrival"}`, "Building the event list and Gantt chart"], async () => { const x = await api<Sim>("replay", { ...data, c: whole(s.f.c, "Servers"), opening: m ? Number(m[1]) * 60 + Number(m[2]) : null }); return () => { setSim(x); setDraws([]); setUsedClock(true); setRepeats(false); setZeros(0); setError(""); }; });
      } else {
        const body = s.body();
        await go(auto ? null : ["Running simulation", `Customers: ${s.f.n}, servers: ${s.f.c}`, `Arrivals: ${s.f.ak}, service: ${s.f.sk}`, "Generating LCG random numbers"], async () => { const r = await api<{ draws: Draw[]; result: Sim; repeats: boolean; zeroTimes: number }>("simulate", body);
        return () => { setSim(r.result); setDraws(r.draws); setUsedClock(false); setRepeats(r.repeats); setZeros(r.zeroTimes); setError(""); }; });
      }
    } catch (e) { setSim(null); setDraws([]); setError((e as Error).message); }
  }
  useOnce(() => run(true));
  const first = <T,>(x: T[]) => x.slice(0, 200);
  return (
    <>
      <Card title="Discrete event simulation (FCFS)">
        <div className="row">
          <Select label="Source" value={mode} onChange={setMode} options={[["random", "Random numbers (LCG)"], ["data", "Replay the dataset"]]} />
          <Field label="Servers" value={s.f.c} onChange={s.set("c")} />
          {mode === "data" && <Field label="Opening time" value={opening} onChange={setOpening} />}
        </div>
        {mode === "random" && <Settings s={s} />}
        {loader}<button onClick={() => run()}>Run simulation</button><ErrorBox text={error} />
      </Card>
      {sim && <Fragment key={id}>
        {zeros > 0 && <p className="error" role="alert">Note: {zeros} normal time(s) were below 0 and became 0, so the average is slightly higher than the mean you entered. A smaller Ca or Cs avoids this.</p>}
        {repeats && <p className="error" role="alert">Warning: these LCG settings repeat the same numbers, so the results are not reliable. Use a larger m or different values.</p>}
        <Card title="Summary">
          <Tiles items={[["Rho", num(sim.rho)], ["Lq", num(sim.lq)], ["Wq", num(sim.wq)], ["W", num(sim.w)], ["L", num(sim.l)], ["Duration", num(sim.duration, 2)]]} />
          <Table head={["Server", "Busy", "Idle", "Utilisation"]} rows={sim.servers.map((x) => [x.server, num(x.busy, 2), num(x.idle, 2), num(x.utilisation * 100, 2) + " %"])} />
        </Card>
        <Card title="Gantt chart">{sim.customers.length <= 500 && sim.servers.length <= 50 ? <Reveal><Gantt sim={sim} format={time} /></Reveal> : <p>Shown for up to 500 customers and 50 servers.</p>}</Card>
        <Card title="Customer timeline"><Reveal><CustomerGantt sim={sim} format={time} /></Reveal></Card>
        <Card title="Queue length over time"><Lines label="Queue length over time" data={sim.events.map((e) => ({ Time: e.time, "Queue length": e.queueLength }))} x="Time" y="Queue length" step format={time} /></Card>
        <Card title="Waiting time per customer"><Lines label="Waiting time per customer" data={sim.customers.map((c) => ({ Customer: c.id, Wait: c.wait }))} x="Customer" y="Wait" format={(x) => num(x, 0)} /></Card>
        <div className="grid2">
          <Histogram title="Distribution of waiting times" data={sim.customers.map((c) => c.wait)} />
          <Card title="Server busy and idle time">{sim.servers.length <= 50 ? <Bars label="Busy and idle time per server" data={sim.servers.map((x) => ({ Server: `S${x.server}`, Busy: x.busy, Idle: x.idle }))} x="Server" series={["Busy", "Idle"]} /> : <p>Shown for up to 50 servers.</p>}</Card>
        </div>
        {draws.length > 0 && <Card title="Random numbers"><Table head={["#", "X arrival", "R arrival", "Inter-arrival", "Arrival", "X service", "R service", "Service"]}
          rows={first(draws).map((d) => [d.customer, d.xArrival, num(d.rArrival, 6), num(d.gap), num(d.arrival), d.xService, num(d.rService, 6), num(d.service)])} /></Card>}
        <Card title="Customer table"><Table head={["#", "Arrival", "Service start", "Service time", "Service end", "Wait", "In system", "Server"]}
          rows={first(sim.customers).map((c) => [c.id, time(c.arrival), time(c.start), num(c.service, 2), time(c.end), num(c.wait, 2), num(c.inSystem, 2), c.server])} /></Card>
        <Card title="Event log"><Table head={["Time", "Event", "Customer", "Queue length", "Busy servers"]}
          rows={first(sim.events).map((e) => [time(e.time), e.type, e.customer || "-", e.queueLength, e.busyServers])} /></Card>
        {sim.customers.length > 200 && <p className="note">Tables show the first 200 rows. The averages use all customers.</p>}
      </Fragment>}
    </>
  );
}

// ---------- Compare ----------
function CompareTab({ params }: { params: Params | null }) {
  const s = useSettings(params, "5000");
  const [r, setR] = useState<Compare | null>(null);
  const [error, setError] = useState("");
  useOnce(() => run(true));
  const { go, loader, id } = useLoading();
  async function run(auto = false) {
    try { const body = s.body(); await go(auto ? null : ["Comparing simulation with formula", `${s.f.runs} runs of ${s.f.n} customers, servers: ${s.f.c}`, `Arrivals: ${s.f.ak}, service: ${s.f.sk}`, "Calculating 95% intervals"], async () => { const x = await api<Compare>("compare", body); return () => { setR(x); setError(""); }; }); }
    catch (e) { setR(null); setError((e as Error).message); }
  }
  return (
    <>
      <Card title="Simulation vs formula">
        <div className="row"><Field label="Servers" value={s.f.c} onChange={s.set("c")} /><Field label="Replications" value={s.f.runs} onChange={s.set("runs")} /></div>
        <Settings s={s} />{loader}<button onClick={() => run()}>Compare</button><ErrorBox text={error} />
      </Card>
      {r && <Card key={id} title={`Result for ${r.model}`}>
        <Table head={["Measure", "Formula", "Simulation", "95% interval", "Difference"]} rows={r.rows.map((x) => [x.measure, num(x.formula), num(x.simulation), `${num(x.simulation - x.halfWidth)} to ${num(x.simulation + x.halfWidth)}`, num(x.differencePercent, 2) + " %"])} />
        <Bars label="Formula and simulated waiting times" data={r.rows.filter((x) => x.measure.startsWith("W")).map((x) => ({ Measure: x.measure, Formula: x.formula, Simulation: x.simulation }))} x="Measure" series={["Formula", "Simulation"]} />
        <p className="note">Each run starts empty, so short runs can differ from the long-run formula. G/G models use approximate formulas. Normal times below 0 become 0, which shifts results when Ca or Cs is large.</p>
      </Card>}
    </>
  );
}
