"use client";
// Small building blocks used on every tab: cards, input boxes, tables, number tiles.
import { useEffect, useRef, type ReactNode } from "react";

export function Card({ title, children }: { title: string; children: ReactNode }) {
  return <section className="card"><h2>{title}</h2>{children}</section>;
}

export function Field({ label, value, onChange }: { label: string; value: string; onChange: (v: string) => void }) {
  return <label className="field">{label}<input value={value} onChange={(e) => onChange(e.target.value)} /></label>;
}

export function Select({ label, value, options, onChange }: { label: string; value: string; options: [string, string][]; onChange: (v: string) => void }) {
  return (
    <label className="field">{label}
      <select value={value} onChange={(e) => onChange(e.target.value)}>
        {options.map(([v, t]) => <option key={v} value={v}>{t}</option>)}
      </select>
    </label>
  );
}

export function ErrorBox({ text }: { text: string }) {
  return text ? <p className="error" role="alert">Error: {text}</p> : null;
}

export function Table({ head, rows }: { head: string[]; rows: (string | number)[][] }) {
  return (
    <div className="scroll">
      <table>
        <thead><tr>{head.map((h) => <th key={h}>{h}</th>)}</tr></thead>
        <tbody>{rows.map((r, i) => <tr key={i}>{r.map((c, j) => <td key={j}>{c}</td>)}</tr>)}</tbody>
      </table>
    </div>
  );
}

// Counts up to the value, ending on exactly the given text
function CountUp({ text }: { text: string }) {
  const ref = useRef<HTMLElement>(null);
  useEffect(() => {
    const el = ref.current, target = Number(text.replaceAll(",", ""));
    if (!el || !Number.isFinite(target) || matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    const digits = (text.split(".")[1] ?? "").length, started = performance.now();
    let frame = 0;
    const tick = (time: number) => {
      const p = Math.min(Math.max(0, time - started) / 900, 1);
      el.textContent = p === 1 ? text : (target * (1 - (1 - p) ** 3)).toFixed(digits);
      if (p < 1) frame = requestAnimationFrame(tick);
    };
    frame = requestAnimationFrame(tick);
    return () => { cancelAnimationFrame(frame); el.textContent = text; };
  }, [text]);
  return <b ref={ref} key={text}>{text}</b>;
}

export function Tiles({ items }: { items: [string, string][] }) {
  return <div className="tiles">{items.map(([k, v]) => <div key={k} className="tile"><span>{k}</span><CountUp text={v} /></div>)}</div>;
}
