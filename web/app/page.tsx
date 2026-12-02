"use client";
// The main page: the sidebar menu and whichever tab is open.
// Each tab is in its own file in the "tabs" folder.
import { useEffect, useState } from "react";
import { api, type Data, type Params } from "@/lib/api";
import { ErrorBox } from "@/components/ui";
import { DataTab } from "@/tabs/DataTab";
import { ChiSquareTab } from "@/tabs/ChiSquareTab";
import { ModelsTab } from "@/tabs/ModelsTab";
import { SimulationTab } from "@/tabs/SimulationTab";
import { CompareTab } from "@/tabs/CompareTab";
import { AboutTab } from "@/tabs/AboutTab";

// Menu items and the line shown under each page title
const TABS: Record<string, string> = {
  Data: "View, edit or replace the customer data",
  "Chi-square": "Test which distribution the data follows",
  Models: "Single and multi server formulas with steps",
  Simulation: "Discrete event simulation, Gantt charts and graphs",
  Compare: "Simulation results against the formulas",
  About: "The course, the team and how the software is built",
};

// The data is kept in the browser, so edits survive a page reload
const SAVED_DATA = "mas-data";

function loadSavedData(): Data | null {
  try {
    const d = JSON.parse(localStorage.getItem(SAVED_DATA) ?? "null");
    const valid = Array.isArray(d?.arrivals) && Array.isArray(d?.service) && d.arrivals.length === d.service.length;
    return valid ? d : null;
  } catch {
    return null;
  }
}

export default function Home() {
  const [tab, setTab] = useState("Data");
  const [data, setData] = useState<Data | null>(null);       // arrival and service times
  const [params, setParams] = useState<Params | null>(null); // Lambda, Mu, Ca, Cs from the data
  const [error, setError] = useState("");

  // Called whenever the data changes: save it and recalculate the parameters
  async function changeData(next: Data) {
    setData(next);
    try { localStorage.setItem(SAVED_DATA, JSON.stringify(next)); } catch { /* storage may be blocked */ }
    try {
      setParams(await api<Params>("analyse", next));
      setError("");
    } catch (e) {
      setParams(null);
      setError((e as Error).message);
    }
  }

  // On start: use the saved data, or the sample dataset
  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const start = loadSavedData() ?? await api<Data>("sample");
        if (active) await changeData(start);
      } catch (e) {
        if (active) setError((e as Error).message);
      }
    })();
    return () => { active = false; };
  }, []);

  // When the parameters change, these tabs start again with the new values
  const resetKey = JSON.stringify(params);

  return (
    <div className="shell">
      <aside>
        <header>
          <div className="logo" aria-hidden="true"><i /><i /><i /></div>
          <h1>MAS Simulator</h1>
          <p>Queuing models and simulation</p>
        </header>
        <nav>
          {Object.keys(TABS).map((name) => (
            <button key={name} className={name === tab ? "on" : ""} aria-current={name === tab ? "page" : undefined} onClick={() => setTab(name)}>
              {name}
            </button>
          ))}
        </nav>
      </aside>

      <main>
        <div className="title" key={tab}><h1>{tab}</h1><p>{TABS[tab]}</p></div>
        <ErrorBox text={error} />
        {data && tab === "Data" && <DataTab data={data} params={params} changeData={changeData} />}
        {data && tab === "Chi-square" && <ChiSquareTab data={data} />}
        {tab === "Models" && <ModelsTab key={resetKey} params={params} />}
        {data && tab === "Simulation" && <SimulationTab key={resetKey} data={data} params={params} />}
        {tab === "Compare" && <CompareTab key={resetKey} params={params} />}
        {tab === "About" && <AboutTab />}
      </main>
    </div>
  );
}
