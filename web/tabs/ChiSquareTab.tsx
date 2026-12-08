"use client";
// Chi-square tab: tests whether the data follows Poisson, Uniform or Normal.
import { useEffect, useState } from "react";
import { api, num, val, whole, type Chi, type Data, type DistributionView } from "@/lib/api";
import { Card, ErrorBox, Field, Select, Table, Tiles } from "@/components/ui";
import { useLoading } from "@/components/loading";
import { Bars, Lines } from "@/components/charts";
import { useRunOnOpen } from "@/components/shared";

// "exponential" = Poisson times; "poisson" = Poisson counts
const DISTRIBUTIONS: [string, string][] = [
  ["exponential", "Poisson: times (exponential)"],
  ["poisson", "Poisson: arrival counts"],
  ["uniform", "Uniform U(a,b)"],
  ["normal", "Normal"],
];
const NAMES: Record<string, string> = { exponential: "Poisson (exponential times)", poisson: "Poisson (counts)", uniform: "Uniform", normal: "Normal" };
const CHI_ROW_LIMIT = 20;

// "1, 2; 3" -> [1, 2, 3]
const toNumbers = (text: string) => text.split(/[\s,;]+/).filter(Boolean).map(Number);

export function ChiSquareTab({ data }: { data: Data }) {
  const [form, setForm] = useState({ kind: "exponential", source: "gaps", paste: "", a: "5", b: "10", classes: "5", upper: "4, 9, 15", interval: "15", countRate: "3", alpha: "0.05" });
  const [result, setResult] = useState<Chi | null>(null);
  const [countCdf, setCountCdf] = useState<DistributionView | null>(null);
  const [error, setError] = useState("");
  const { go, loader, id } = useLoading();
  const set = (key: keyof typeof form) => (value: string) => { setForm({ ...form, [key]: value }); setResult(null); };
  const kind = form.kind;
  useEffect(() => {
    if (kind !== "poisson") return;
    let active = true;
    Promise.resolve().then(() => val(form.countRate, "Poisson expected count"))
      .then((rate) => api<DistributionView>("poisson-cdf", { rate }))
      .then((view) => { if (active) setCountCdf(view); })
      .catch(() => { if (active) setCountCdf(null); });
    return () => { active = false; };
  }, [kind, form.countRate]);

  // The values to test
  function chosenValues() {
    const arrivals = data.arrivals.slice(0, CHI_ROW_LIMIT);
    if (kind === "poisson") return arrivals;
    if (form.source === "gaps") return arrivals.slice(1).map((x, i) => x - arrivals[i]);
    if (form.source === "service") return data.service.slice(0, CHI_ROW_LIMIT);
    return toNumbers(form.paste).slice(0, CHI_ROW_LIMIT);
  }

  async function run(auto = false) {
    try {
      const values = chosenValues();
      if (kind === "exponential" && toNumbers(form.upper).some((x) => !Number.isFinite(x))) throw new Error("Bin upper limits must be numbers, for example 4, 9, 15.");
      if (values.some((x) => !Number.isFinite(x))) throw new Error("The pasted data contains something that is not a number.");

      const request = {
        kind,
        data: values,
        a: kind === "uniform" ? val(form.a, "a") : 0,
        b: kind === "uniform" ? val(form.b, "b") : 0,
        classes: kind === "exponential" ? 0 : whole(form.classes, "Bins"),
        upper: kind === "exponential" ? toNumbers(form.upper) : [],
        interval: kind === "poisson" ? val(form.interval, "Interval") : 0,
        alpha: val(form.alpha, "Alpha"),
      };
      const loading = ["Running chi-square test", `Distribution: ${NAMES[kind]}`, `Values: ${values.length}, alpha = ${form.alpha}`, "Comparing observed and expected counts"];

      await go(auto ? null : loading, async () => {
        const answer = await api<Chi>("chi", request);
        return () => { setResult(answer); setError(""); };
      });
    } catch (e) {
      setResult(null);
      setError((e as Error).message);
    }
  }
  useRunOnOpen(() => run(true));

  const estimated = kind === "uniform" ? "a and b are given, so no parameter is estimated (p = 0)."
    : kind === "normal" ? "The mean and standard deviation are estimated from the data (p = 2)."
    : "The mean is estimated from the data (p = 1).";

  return (
    <>
      <Card title="Chi-square goodness of fit">
        <div className="row">
          <Select label="Distribution" value={kind} onChange={set("kind")} options={DISTRIBUTIONS} />
          {kind !== "poisson" && <Select label="Data" value={form.source} onChange={set("source")} options={[["gaps", "Inter-arrival times"], ["service", "Service times"], ["paste", "Paste values"]]} />}
          {kind === "uniform" && <><Field label="a" value={form.a} onChange={set("a")} /><Field label="b" value={form.b} onChange={set("b")} /></>}
          {kind === "exponential" && <Field label="Bin upper limits" value={form.upper} onChange={set("upper")} />}
          {kind !== "exponential" && <Field label="Bins" value={form.classes} onChange={set("classes")} />}
          {kind === "poisson" && <Field label="Interval (min)" value={form.interval} onChange={set("interval")} />}
          {kind === "poisson" && <Field label="Expected count (λ) for CDF" value={form.countRate} onChange={set("countRate")} />}
          <Field label="Alpha" value={form.alpha} onChange={set("alpha")} />
        </div>
        {kind !== "poisson" && form.source === "paste" && (
          <textarea aria-label="Values" rows={5} value={form.paste} onChange={(e) => set("paste")(e.target.value)} placeholder="6.12, 5.43, 8.37 ..." />
        )}
        <p className="note">{kind !== "poisson" && form.source === "paste"
          ? `Chi-square uses the first ${CHI_ROW_LIMIT} pasted values.`
          : `Chi-square uses the first ${Math.min(data.arrivals.length, CHI_ROW_LIMIT)} dataset rows${form.source === "gaps" && kind !== "poisson" ? " (one fewer inter-arrival time)" : ""}.`}</p>
        {loader}
        <button onClick={() => run()}>Run test</button>
        <ErrorBox text={error} />
      </Card>

      {kind === "poisson" && countCdf && <Card title="Poisson count CDF (separate from duration sampling)">
        <p className="note">Poisson describes counts during an interval. Exponential describes the time between events in a Poisson process.</p>
        <Table head={["Value (x)", "P(X=x)", "F(x)", "Random lower", "Random upper"]} rows={countCdf.rows.map((r) => [r.interval, num(r.probability, 8), num(r.cumulative, 8), num(r.randomLower, 8), num(r.randomUpper, 8)])} />
        <div className="grid2"><Card title="Probability mass function (PMF)"><Bars label="Poisson probability by count" data={countCdf.points.map((p) => ({ Count: p.x, Probability: p.density }))} x="Count" series={["Probability"]} /></Card>
          <Card title="Cumulative distribution function (CDF)"><Lines label="Poisson cumulative probability by count" data={countCdf.points.map((p) => ({ Count: p.x, "F(x)": p.cumulative }))} x="Count" y="F(x)" step xLabel="Count" yLabel="F(x)" format={(n) => num(n, 0)} /></Card></div>
      </Card>}

      {result && (
        <Card key={id} title="Result">
          <Table
            head={["Bin", "Observed O", "Expected E", "(O-E)^2 / E"]}
            rows={result.rows.map((x) => [x.class, x.observed, num(x.expected), num(x.contribution)])}
          />
          <Tiles items={[
            ["Chi-square", num(result.statistic)],
            ["Degrees of freedom", String(result.df)],
            [`Critical (alpha ${form.alpha})`, num(result.critical)],
            ["p-value", num(result.pValue)],
          ]} />
          <p><b>{result.acceptH0
            ? `Accept H0: ${num(result.statistic)} < ${num(result.critical)}. The data is consistent with this distribution.`
            : `Reject H0: ${num(result.statistic)} is not below ${num(result.critical)}. The data does not follow this distribution.`}</b></p>
          {result.acceptH0 && <p className="note">Statistically this means &quot;fail to reject H0&quot;.</p>}
          {result.lowExpected && <p className="note">Warning: some expected values are below 5, so use fewer bins or more data.</p>}
          <p className="note">{estimated} {kind !== "uniform" && "M models need exponential times (Poisson arrivals); otherwise use G."}</p>
          <Bars
            label="Observed and expected counts"
            data={result.rows.map((x) => ({ Bin: x.class, Observed: x.observed, Expected: x.expected }))}
            x="Bin"
            series={["Observed", "Expected"]}
          />
        </Card>
      )}
    </>
  );
}
