"use client";
// Compare tab: runs the simulation several times and compares it with the formula.
import { useState } from "react";
import { api, num, type Compare, type Params } from "@/lib/api";
import { Card, ErrorBox, Field, Table } from "@/components/ui";
import { useLoading } from "@/components/loading";
import { Bars } from "@/components/charts";
import { SimSettings, useRunOnOpen, useSimSettings } from "@/components/shared";

export function CompareTab({ params }: { params: Params | null }) {
  const settings = useSimSettings(params, "5000");
  const [result, setResult] = useState<Compare | null>(null);
  const [error, setError] = useState("");
  const { go, loader, id } = useLoading();
  const f = settings.form;

  async function run(auto = false) {
    try {
      const request = settings.request();
      const loading = ["Comparing simulation with formula", `${f.runs} runs of ${f.n} customers, servers: ${f.c}`, `Arrivals: ${f.arrivalKind}, service: ${f.serviceKind}`, "Calculating 95% intervals"];
      await go(auto ? null : loading, async () => {
        const answer = await api<Compare>("compare", request);
        return () => { setResult(answer); setError(""); };
      });
    } catch (e) {
      setResult(null);
      setError((e as Error).message);
    }
  }
  useRunOnOpen(() => run(true));

  return (
    <>
      <Card title="Simulation vs formula">
        <div className="row">
          <Field label="Servers" value={f.c} onChange={settings.set("c")} />
          <Field label="Replications" value={f.runs} onChange={settings.set("runs")} />
        </div>
        <SimSettings settings={settings} />
        {loader}
        <button onClick={() => run()}>Compare</button>
        <ErrorBox text={error} />
      </Card>

      {result && (
        <Card key={id} title={`Result for ${result.model}`}>
          {result.warning && <p className="error" role="alert">{result.warning}</p>}
          {result.rows.length > 0 && <>
          <Table
            head={["Measure", "Formula", "Simulation", "95% interval", "Difference"]}
            rows={result.rows.map((x) => [x.measure, num(x.formula), num(x.simulation), `${num(x.simulation - x.halfWidth)} to ${num(x.simulation + x.halfWidth)}`, num(x.differencePercent, 2) + " %"])}
          />
          <Bars
            label="Formula and simulated waiting times"
            data={result.rows.filter((x) => x.measure.startsWith("W")).map((x) => ({ Measure: x.measure, Formula: x.formula, Simulation: x.simulation }))}
            x="Measure"
            series={["Formula", "Simulation"]}
          />
          <p className="note">Each run starts empty, so short runs can differ from the long-run formula. General models use approximate formulas. A negative Normal duration produces a validation error.</p>
          </>}
        </Card>
      )}
    </>
  );
}
