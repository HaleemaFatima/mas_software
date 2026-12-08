"use client";
// Graphs (Recharts): bar charts and line charts. Each draws when scrolled into view.
import { useEffect, useRef, useState, type ReactNode } from "react";
import { Bar, BarChart, CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { num } from "@/lib/api";

const tip = { background: "var(--surface)", border: "1px solid var(--line)", color: "var(--text)" };
const axis = { fill: "var(--muted)", fontSize: 12 };
const legendText = (v: unknown) => <span style={{ color: "var(--text)" }}>{String(v)}</span>;
const show = (v: unknown) => num(Number(v), 3);
type Row = Record<string, string | number>;

// Draws its content when scrolled into view, so the animation is seen
export function Reveal({ label, children }: { label?: string; children: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);
  const [seen, setSeen] = useState(false);
  useEffect(() => {
    if (!ref.current) return;
    const watcher = new IntersectionObserver(([e]) => { if (e.isIntersecting) { setSeen(true); watcher.disconnect(); } }, { threshold: 0.2 });
    watcher.observe(ref.current);
    return () => watcher.disconnect();
  }, []);
  return <div ref={ref} className="chart" role={label ? "img" : undefined} aria-label={label} style={{ minHeight: seen ? undefined : 260 }}>{seen && children}</div>;
}

export function Bars({ data, x, series, label }: { data: Row[]; x: string; series: string[]; label: string }) {
  return (
    <Reveal label={label}>
      <ResponsiveContainer width="100%" height={260}>
        <BarChart data={data} barGap={2} margin={{ left: 12 }}>
          <CartesianGrid stroke="var(--line)" vertical={false} />
          <XAxis dataKey={x} tick={{ ...axis, fontSize: 11 }} interval={data.length <= 12 ? 0 : "preserveEnd"} angle={-25} textAnchor="end" height={48} /><YAxis tick={axis} width={48} />
          <Tooltip contentStyle={tip} formatter={show} />
          {series.length > 1 && <Legend formatter={legendText} itemSorter={null} />}
          {series.map((s, i) => <Bar key={s} dataKey={s} fill={`var(--s${i + 1})`} radius={[4, 4, 0, 0]} maxBarSize={36} animationDuration={1100} />)}
        </BarChart>
      </ResponsiveContainer>
    </Reveal>
  );
}

export function Lines({ data, x, y, label, step, format, xLabel, yLabel }: { data: Row[]; x: string; y: string; label: string; step?: boolean; format: (n: number) => string; xLabel?: string; yLabel?: string }) {
  return (
    <Reveal label={label}>
      <ResponsiveContainer width="100%" height={260}>
        <LineChart data={data}>
          <CartesianGrid stroke="var(--line)" vertical={false} />
          <XAxis dataKey={x} type="number" domain={["dataMin", "dataMax"]} tick={axis} tickFormatter={(v) => format(Number(v))} label={xLabel ? { value: xLabel, position: "insideBottom", offset: -5 } : undefined} height={xLabel ? 48 : undefined} />
          <YAxis tick={axis} width={yLabel ? 64 : 48} label={yLabel ? { value: yLabel, angle: -90, position: "insideLeft" } : undefined} />
          <Tooltip contentStyle={tip} formatter={show} labelFormatter={(v) => `${x}: ${format(Number(v))}`} />
          <Line dataKey={y} type={step ? "stepAfter" : "linear"} stroke="var(--s1)" strokeWidth={2} dot={false} animationDuration={1100} />
        </LineChart>
      </ResponsiveContainer>
    </Reveal>
  );
}

export function MultiLines({ data, x, series, label }: { data: Row[]; x: string; series: string[]; label: string }) {
  return (
    <Reveal label={label}>
      <ResponsiveContainer width="100%" height={280}>
        <LineChart data={data}>
          <CartesianGrid stroke="var(--line)" vertical={false} />
          <XAxis dataKey={x} tick={axis} /><YAxis tick={axis} width={48} />
          <Tooltip contentStyle={tip} formatter={show} labelFormatter={(v) => `${x}: ${v}`} />
          <Legend formatter={legendText} itemSorter={null} />
          {series.map((s, i) => <Line key={s} dataKey={s} stroke={`var(--s${i + 1})`} strokeWidth={2} dot={false} animationDuration={1100} />)}
        </LineChart>
      </ResponsiveContainer>
    </Reveal>
  );
}
