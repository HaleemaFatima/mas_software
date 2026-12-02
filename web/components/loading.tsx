"use client";
// The loading screen shown while a calculation runs.
import { useRef, useState } from "react";
import { createPortal } from "react-dom";

const MIN_TIME = 1600; // the loading screen stays at least this long (ms)

// Shows a loading screen with the request while 'work' runs.
// 'work' returns a function that puts the results on the screen.
// lines = null runs without a loading screen (used when a tab first opens).
export function useLoading() {
  const [lines, setLines] = useState<string[] | null>(null);
  const [id, setId] = useState(0); // changes on every run, so results animate again
  const busy = useRef(false);

  async function go(request: string[] | null, work: () => Promise<() => void>) {
    if (busy.current) return;
    busy.current = true;
    const started = Date.now();
    setLines(request);
    try {
      const show = await work(); // an error skips the wait and appears at once
      if (request) await new Promise((r) => setTimeout(r, Math.max(0, MIN_TIME - (Date.now() - started))));
      show();
      setId((n) => n + 1);
    } finally {
      busy.current = false;
      setLines(null);
    }
  }

  const loader = lines && createPortal(
    <div className="overlay" role="status" aria-live="polite">
      <div className="loadbox">
        <div className="servers" aria-hidden="true"><i /><i /><i /><b /></div>
        <h2>{lines[0]}</h2>
        <ul>{lines.slice(1).map((l, i) => <li key={l} style={{ animationDelay: `${0.15 + i * 0.25}s` }}>{l}</li>)}</ul>
        <div className="bar"><span style={{ animationDuration: `${MIN_TIME}ms` }} /></div>
      </div>
    </div>, document.body);

  return { go, loader, id };
}
