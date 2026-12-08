"use client";
// Pieces used by more than one tab.
import { useEffect, useState } from "react";
import { api, num, short, val, whole, type Bin, type Classification, type DistributionView, type Params, type TimeSetting } from "@/lib/api";
import { Card, Field, Select, Table } from "@/components/ui";
import { Bars, Lines } from "@/components/charts";

// Runs once when a tab opens, so results and graphs appear straight away
export function useRunOnOpen(run: () => Promise<void>) {
  useEffect(() => {
    const timer = setTimeout(run, 0);
    return () => clearTimeout(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);
}

// A histogram card. The counts are calculated in C#.
export function Histogram({ title, data }: { title: string; data: number[] }) {
  const [bins, setBins] = useState<Bin[]>([]);
  const key = JSON.stringify(data); // recalculate only when the numbers change
  useEffect(() => {
    let active = true;
    api<Bin[]>("histogram", { data: JSON.parse(key), classes: 6 })
      .then((b) => { if (active) setBins(b); })
      .catch(() => { if (active) setBins([]); });
    return () => { active = false; };
  }, [key]);
  return (
    <Card title={title}>
      {bins.length
        ? <Bars label={title} data={bins.map((x) => ({ Bin: x.class, Count: x.count }))} x="Bin" series={["Count"]} />
        : <p className="note">No data to show.</p>}
    </Card>
  );
}

// ---------- Simulation settings (used by Simulation and Compare) ----------

const TIME_TYPES: [string, string][] = [["exponential", "Exponential (M)"], ["normal", "Normal (G)"], ["uniform", "Uniform (G)"]];
type Side = "arrival" | "service";

export function useSimSettings(params: Params | null, customers: string) {
  const [form, setForm] = useState({
    n: customers, c: "1", runs: "10",
    arrivalKind: "exponential", arrivalRate: short(params?.lambda ?? 0.1),
    arrivalMin: "0", arrivalMax: short(2 * (params?.meanInterArrival ?? 10)),
    arrivalMean: short(params?.meanInterArrival ?? 10), arrivalSd: short(Math.max(0.01, (params?.ca ?? 1) * (params?.meanInterArrival ?? 10))), arrivalConstant: short(params?.meanInterArrival ?? 10),
    serviceKind: "exponential", serviceRate: short(params?.mu ?? 0.125),
    serviceMin: "0", serviceMax: short(2 * (params?.meanService ?? 8)),
    serviceMean: short(params?.meanService ?? 8), serviceSd: short(Math.max(0.01, (params?.cs ?? 1) * (params?.meanService ?? 8))), serviceConstant: short(params?.meanService ?? 8),
    arrivalSeed: "12345", serviceSeed: "987654321", a: "16807", increment: "0", m: "2147483647",
  });
  const set = (key: keyof typeof form) => (value: string) => setForm({ ...form, [key]: value });
  const [intervals, setIntervals] = useState("10");
  const [precision, setPrecision] = useState("4");
  const [range, setRange] = useState("auto");
  const [width, setWidth] = useState("1");
  const [views, setViews] = useState<{ arrival: DistributionView; service: DistributionView } | null>(null);
  const [classification, setClassification] = useState<Classification | null>(null);
  const [distributionError, setDistributionError] = useState("");

  function time(side: Side): TimeSetting {
    const kind = form[`${side}Kind`];
    switch (kind) {
      case "exponential": return { kind, rate: val(form[`${side}Rate`], `${side} rate`) };
      case "uniform": return { kind, min: val(form[`${side}Min`], `${side} minimum`), max: val(form[`${side}Max`], `${side} maximum`) };
      case "normal": return { kind, mean: val(form[`${side}Mean`], `${side} mean`), sd: val(form[`${side}Sd`], `${side} standard deviation`) };
      case "deterministic": return { kind, constant: val(form[`${side}Constant`], `${side} constant`) };
      default: throw new Error(`Unknown ${side} distribution.`);
    }
  }

  // Turns the text boxes into the numbers the C# program expects (errors if a box is wrong)
  function request() {
    const lcg = (seed: string) => ({ seed: whole(seed, "Seed"), a: whole(form.a, "LCG a"), c: whole(form.increment, "LCG c"), m: whole(form.m, "LCG m") });
    return {
      n: whole(form.n, "Customers"),
      c: whole(form.c, "Servers"),
      runs: whole(form.runs, "Replications"),
      arrival: time("arrival"),
      service: time("service"),
      arrivalLcg: lcg(form.arrivalSeed),
      serviceLcg: lcg(form.serviceSeed),
    };
  }
  function randomRequest() {
    return { n: whole(form.n, "Customers"), c: whole(form.c, "Servers"), arrival: time("arrival"), service: time("service") };
  }
  const distributionKey = JSON.stringify({
    arrival: [form.arrivalKind, form.arrivalRate, form.arrivalMin, form.arrivalMax, form.arrivalMean, form.arrivalSd, form.arrivalConstant],
    service: [form.serviceKind, form.serviceRate, form.serviceMin, form.serviceMax, form.serviceMean, form.serviceSd, form.serviceConstant],
    c: form.c, intervals, precision, range, width,
  });
  useEffect(() => {
    let active = true;
    const update = async () => {
      try {
        const arrival = time("arrival"), service = time("service");
        const controls = { intervals: whole(intervals, "Intervals"), precision: whole(precision, "Decimal precision"), width: range === "custom" ? val(width, "Interval width") : null };
        const [a, s, model] = await Promise.all([
          api<DistributionView>("distribution", { setting: arrival, ...controls }),
          api<DistributionView>("distribution", { setting: service, ...controls }),
          api<Classification>("classify", { arrival, service, c: whole(form.c, "Servers") }),
        ]);
        if (active) { setViews({ arrival: a, service: s }); setClassification(model); setDistributionError(""); }
      } catch (e) {
        if (active) { setViews(null); setClassification(null); setDistributionError((e as Error).message); }
      }
    };
    const timer = setTimeout(update, 180);
    return () => { active = false; clearTimeout(timer); };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [distributionKey]);
  return { form, set, request, randomRequest, time, intervals, setIntervals, precision, setPrecision, range, setRange, width, setWidth, views, classification, distributionError };
}

function DistributionInputs({ settings, side }: { settings: ReturnType<typeof useSimSettings>; side: Side }) {
  const { form, set } = settings;
  const kind = form[`${side}Kind`];
  return <>
    <Select label={side === "arrival" ? "Arrival times" : "Service times"} value={kind} options={TIME_TYPES} onChange={set(`${side}Kind`)} />
    {kind === "exponential" && <Field label={side === "arrival" ? "Rate (λ)" : "Rate (μ)"} value={form[`${side}Rate`]} onChange={set(`${side}Rate`)} />}
    {kind === "uniform" && <><Field label="Minimum (a)" value={form[`${side}Min`]} onChange={set(`${side}Min`)} /><Field label="Maximum (b)" value={form[`${side}Max`]} onChange={set(`${side}Max`)} /></>}
    {kind === "normal" && <><Field label="Mean (μ)" value={form[`${side}Mean`]} onChange={set(`${side}Mean`)} /><Field label="Standard deviation (σ)" value={form[`${side}Sd`]} onChange={set(`${side}Sd`)} /></>}
  </>;
}

function Stats({ title, view, coefficient }: { title: string; view: DistributionView; coefficient: string }) {
  const s = view.statistics;
  return <Card title={title}><Table head={["Statistic", "Value"]} rows={[
    ["Mean", num(s.mean, 6)], ["Variance", num(s.variance, 6)], ["Standard deviation", num(s.standardDeviation, 6)],
    [coefficient, num(s.cv, 6)], [`${coefficient}²`, num(s.cvSquared, 6)], ["Rate", num(s.rate, 6)],
  ]} /></Card>;
}

export function SimSettings({ settings, showLcg = true }: { settings: ReturnType<typeof useSimSettings>; showLcg?: boolean }) {
  const { form, set } = settings;
  return (
    <>
      <div className="row">
        <Field label="Customers" value={form.n} onChange={set("n")} />
        <DistributionInputs settings={settings} side="arrival" />
        <DistributionInputs settings={settings} side="service" />
      </div>
      {showLcg && <div className="row">
        <Field label="Arrival seed" value={form.arrivalSeed} onChange={set("arrivalSeed")} />
        <Field label="Service seed" value={form.serviceSeed} onChange={set("serviceSeed")} />
        <Field label="LCG a" value={form.a} onChange={set("a")} />
        <Field label="LCG c" value={form.increment} onChange={set("increment")} />
        <Field label="LCG m" value={form.m} onChange={set("m")} />
      </div>}
      {showLcg && <p className="note">X(n+1) = (a X + c) mod m, U = X / m.</p>}
      <p className="note">Normal uses its ordinary mean, standard deviation and CDF. A negative sampled duration causes a validation error.</p>
      {settings.views && <div className="grid2"><Stats title="Arrival statistics" view={settings.views.arrival} coefficient="Ca" /><Stats title="Service statistics" view={settings.views.service} coefficient="Cs" /></div>}
      {settings.classification && <p className="note">Queueing model: <strong>{settings.classification.model}</strong> · Rho = {num(settings.classification.rho, 4)} · {settings.classification.formula}. {settings.classification.warning}</p>}
      {settings.distributionError && <p className="error" role="alert">{settings.distributionError}</p>}
    </>
  );
}

export function CdfSection({ settings }: { settings: ReturnType<typeof useSimSettings> }) {
  const [side, setSide] = useState<Side>("arrival");
  const view = settings.views?.[side];
  const digits = Number(settings.precision);
  const display = (x: number) => Number.isFinite(x) ? x.toFixed(digits) : String(x);
  function download() {
    if (!view) return;
    const header = view.discrete ? "Value (x),Probability P(X=x),Cumulative Probability F(x),Random Number Lower Bound,Random Number Upper Bound" : "Time Interval,Interval Probability,Cumulative Probability,Random Number Lower Bound,Random Number Upper Bound";
    const csv = [header, ...view.rows.map((r) => [r.interval, r.probability, r.cumulative, r.randomLower, r.randomUpper].map((v) => `"${String(v).replaceAll('"', '""')}"`).join(","))].join("\r\n");
    const url = URL.createObjectURL(new Blob([csv], { type: "text/csv" }));
    const link = document.createElement("a"); link.href = url; link.download = `${side}-cdf.csv`; link.click(); URL.revokeObjectURL(url);
  }
  return <Card title="Cumulative Distribution Function (CDF)">
    <div className="cdf-tabs" role="tablist" aria-label="CDF distribution">
      <button role="tab" aria-selected={side === "arrival"} className={side === "arrival" ? "active" : ""} onClick={() => setSide("arrival")}>Arrival Distribution CDF</button>
      <button role="tab" aria-selected={side === "service"} className={side === "service" ? "active" : ""} onClick={() => setSide("service")}>Service Distribution CDF</button>
    </div>
    <div className="row">
      <Field label="Number of intervals" value={settings.intervals} onChange={settings.setIntervals} />
      <Select label="Range" value={settings.range} onChange={settings.setRange} options={[["auto", "Automatic"], ["custom", "Interval width"]]} />
      {settings.range === "custom" && <Field label="Interval width" value={settings.width} onChange={settings.setWidth} />}
      <Field label="Decimal precision" value={settings.precision} onChange={settings.setPrecision} />
    </div>
    {view ? <>
      <p className="note">{view.kind} · theoretical probabilities. Intervals use [start, end); the final finite interval includes its endpoint. Tail rows contain remaining probability.</p>
      <Table head={view.discrete ? ["Value (x)", "Probability P(X=x)", "Cumulative Probability F(x)", "Random Number Lower Bound", "Random Number Upper Bound"] : ["Time Interval", "Interval Probability", "Cumulative Probability", "Random Number Lower Bound", "Random Number Upper Bound"]} rows={view.rows.map((r) => [r.interval, display(r.probability), display(r.cumulative), display(r.randomLower), display(r.randomUpper)])} />
      <button onClick={download}>Export CDF as CSV</button>
      <div className="grid2">
        <Card title={view.discrete ? "Probability mass function (PMF)" : "Probability density function (PDF)"}>
          {view.discrete ? <Bars label="Probability mass by value" data={view.points.map((p) => ({ Value: p.x, Probability: p.density }))} x="Value" series={["Probability"]} />
            : <Lines label="Probability density by time" data={view.points.map((p) => ({ Time: p.x, Density: p.density }))} x="Time" y="Density" xLabel="Time" yLabel="Density" format={(n) => num(n, 2)} />}
        </Card>
        <Card title="Cumulative distribution function (CDF)"><Lines label="Cumulative probability by time" data={view.points.map((p) => ({ Time: p.x, "F(x)": p.cumulative }))} x="Time" y="F(x)" xLabel="Time" yLabel="F(x)" step={view.discrete} format={(n) => num(n, 2)} /></Card>
      </div>
    </> : <p className="note">{settings.distributionError || "Calculating distribution..."}</p>}
  </Card>;
}
