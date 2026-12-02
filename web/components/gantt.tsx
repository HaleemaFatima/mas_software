"use client";
// Gantt charts, drawn as SVG.
//   Gantt         - one row per server; Play replays the simulation through time
//   CustomerGantt - one row per customer: waiting (orange), then service (blue)
import { useEffect, useState } from "react";
import { num, type Customer, type Sim } from "@/lib/api";

// A small colour legend
export function Key({ items }: { items: [string, string][] }) {
  return <p className="key">{items.map(([color, text]) => <span key={text}><i style={{ background: color }} />{text}</span>)}</p>;
}

// Round tick steps, so labels read 08:00, 08:30 ...
function niceTicks(from: number, to: number, count: number) {
  const steps = [0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 240, 480, 960, 1440];
  const want = (to - from) / count;
  const step = steps.find((s) => s >= want) ?? Math.ceil(want / 1440) * 1440;
  const list: number[] = [];
  for (let t = Math.ceil(from / step) * step; t <= to + 1e-9; t += step) list.push(t);
  return list;
}

// One row per customer: waiting, then service
export function CustomerGantt({ sim, format }: { sim: Sim; format: (n: number) => string }) {
  const list = sim.customers.slice(0, 60);
  const from = Math.min(...list.map((c) => c.arrival)), to = Math.max(...list.map((c) => c.end));
  const width = 900, left = 44, row = 20, height = list.length * row + 26;
  const px = (t: number) => left + ((t - from) / (to - from || 1)) * (width - left - 30);
  return (
    <>
      <Key items={[["var(--s2)", "Waiting"], ["var(--s1)", "In service"]]} />
      <div className="scroll full">
        <svg viewBox={`0 0 ${width} ${height}`} style={{ width: "100%", minWidth: 700 }} role="img" aria-label="Customer timeline: waiting and service">
          {niceTicks(from, to, 8).map((t) => <g key={t}><line x1={px(t)} x2={px(t)} y1={0} y2={height - 22} stroke="var(--line)" /><text x={px(t)} y={height - 6} fontSize={11} textAnchor="middle" fill="var(--muted)">{format(t)}</text></g>)}
          {list.map((c, i) => (
            <g key={c.id}>
              <title>{`Customer ${c.id}: arrived ${format(c.arrival)}, waited ${num(c.wait, 2)}, served ${format(c.start)} to ${format(c.end)}`}</title>
              <text x={4} y={i * row + 14} fontSize={11} fill="var(--text)">C{c.id}</text>
              <rect className="grow" style={{ animationDelay: `${i * 30}ms` }} x={px(c.arrival)} y={i * row + 4} width={Math.max(px(c.start) - px(c.arrival) - 1, 0)} height={12} rx={2} fill="var(--s2)" />
              <rect className="grow" style={{ animationDelay: `${i * 30 + 300}ms` }} x={px(c.start) + 1} y={i * row + 4} width={Math.max(px(c.end) - px(c.start) - 1, 1)} height={12} rx={2} fill="var(--s1)" />
            </g>
          ))}
        </svg>
      </div>
      {sim.customers.length > 60 && <p className="note">First 60 customers shown.</p>}
    </>
  );
}

// One row per server: filled bar = busy, empty track = idle. Play replays it through time.
const PLAY_MS = 9000;
export function Gantt({ sim, format }: { sim: Sim; format: (n: number) => string }) {
  const [zoom, setZoom] = useState(1);
  const [picked, setPicked] = useState<Customer | null>(null);
  const [now, setNow] = useState<number | null>(null); // replay clock; null = show everything
  const [playing, setPlaying] = useState(false);
  const from = Math.min(...sim.customers.map((c) => c.start));
  const to = Math.max(...sim.customers.map((c) => c.end));

  useEffect(() => {
    if (!playing) return;
    let frame = 0;
    const started = performance.now();
    const tick = (time: number) => {
      const p = Math.max(0, time - started) / PLAY_MS;
      if (p >= 1) { setPlaying(false); setNow(null); return; }
      setNow(from + (to - from) * p);
      frame = requestAnimationFrame(tick);
    };
    frame = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frame);
  }, [playing, from, to]);

  const width = 900 * zoom, row = 44, left = 40;
  const px = (t: number) => left + ((t - from) / (to - from || 1)) * (width - left - 30);
  const height = sim.servers.length * row + 30;
  const ticks = niceTicks(from, to, 7 * zoom);
  const waiting = now === null ? [] : sim.customers.filter((c) => c.arrival <= now && c.start > now);
  const serving = now === null ? [] : sim.customers.filter((c) => c.start <= now && c.end > now);
  const done = now === null ? 0 : sim.customers.filter((c) => c.end <= now).length;
  return (
    <>
      <Key items={[["var(--s1)", "Busy (customer number)"], ["var(--track)", "Idle"]]} />
      <div className="row">
        <button className="play" onClick={() => { setNow(null); setPlaying(!playing); }}>{playing ? "■ Stop" : "▶ Play simulation"}</button>
        <label className="field">Zoom: {zoom}x<input type="range" min={1} max={10} value={zoom} onChange={(e) => setZoom(Number(e.target.value))} /></label>
      </div>
      {now !== null && <div className="live">
        <p><b>{format(now)}</b><span>Served: {done}</span></p>
        <p>In service: {serving.map((c) => <i key={c.id} className="dot serve">{c.id}</i>)}</p>
        <p>Waiting ({waiting.length}): {waiting.slice(0, 25).map((c) => <i key={c.id} className="dot wait">{c.id}</i>)}</p>
      </div>}
      <div className="scroll full">
        <svg viewBox={`0 0 ${width} ${height}`} style={{ width: `${100 * zoom}%`, minWidth: 700 * zoom }} role="img" aria-label="Gantt chart of server activity">
          {sim.servers.map((s, i) => (
            <g key={s.server}>
              <text x={4} y={i * row + 25} fill="var(--text)" fontSize={13}>S{s.server}</text>
              <rect x={left} y={i * row + 6} width={width - left - 30} height={30} rx={4} fill="var(--track)" />
            </g>
          ))}
          {sim.customers.map((c, i) => {
            if (now !== null && c.start > now) return null;
            const end = now === null ? c.end : Math.min(c.end, now);
            const w = Math.max(px(end) - px(c.start) - 2, 1);
            const y = (c.server - 1) * row + 6;
            return (
              <g key={c.id} className="bar-g" onMouseEnter={() => setPicked(c)} onClick={() => setPicked(c)}>
                <rect className={now === null ? "grow" : ""} style={{ animationDelay: `${Math.min(i * 45, 2500)}ms` }} x={px(c.start) + 1} y={y} width={w} height={30} rx={4} fill="var(--s1)"><title>{`Customer ${c.id}${c.priority ? ` (priority ${c.priority})` : ""}: ${format(c.start)} to ${format(c.end)}`}</title></rect>
                {w > 20 && <text className={now === null ? "appear" : ""} style={{ animationDelay: `${Math.min(i * 45, 2500) + 350}ms` }} x={px(c.start) + 1 + w / 2} y={y + 20} textAnchor="middle" fontSize={11} fill="#fff" pointerEvents="none">{c.id}</text>}
              </g>
            );
          })}
          {now !== null && <line x1={px(now)} x2={px(now)} y1={0} y2={height - 22} stroke="var(--s2)" strokeWidth={2} />}
          {ticks.map((t) => <text key={t} x={px(t)} y={height - 6} fontSize={11} textAnchor="middle" fill="var(--muted)">{format(t)}</text>)}
        </svg>
      </div>
      <p className="note">{picked
        ? `Customer ${picked.id}: arrival ${format(picked.arrival)}, service ${format(picked.start)} to ${format(picked.end)}, waited ${num(picked.wait, 2)}, server ${picked.server}${picked.priority ? `, priority ${picked.priority}` : ""}`
        : "Hover or tap a bar for details."}</p>
    </>
  );
}
