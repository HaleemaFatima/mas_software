"use client";
import { Card } from "@/components/ui";

// Group members. PLACEHOLDER NAMES: replace with the real names and roll numbers.
const MEMBERS: { name: string; roll: string }[] = [
  { name: "Sami Ullah", roll: "B23110006146" },
  { name: "Muneeb Roshan", roll: "B23110006125" },
  { name: "Arhum Roshan", roll: "B23110006017" },
  { name: "Abdul Rehman", roll: "B23110006005" },
  { name: "Muhammad Ali", roll: "B23110006087" },
  { name: "Aaisha Iqbal", roll: "B23110006001" },
  { name: "Haleema Fatima", roll: "B23110006036" },
  { name: "Javeria Amir", roll: "B23110006049" },
  { name: "Layan Hassan", roll: "B23110006056" },
];

const initials = (name: string) => name.split(" ").map((w) => w[0]).join("").slice(0, 2);

export function AboutTab() {
  return (
    <>
      <Card title="About this project">
        <p className="lead">
          MAS Simulator is a university course project for <b>Modeling and Simulation</b>, Department of
          Computer Science (UBIT), University of Karachi. It was built under the supervision of <b>Dr. Shaista Rais</b>.
        </p>
        <p className="note">
          It tests real customer data with the chi-square goodness-of-fit test, calculates six queuing models,
          runs a discrete event simulation with LCG random numbers, and compares the simulation with the formulas.
        </p>
        <div className="facts">
          <div><span>Course</span><b>Modeling and Simulation</b></div>
          <div><span>Supervisor</span><b>Dr. Shaista Rais</b></div>
          <div><span>Department</span><b>Computer Science, UBIT</b></div>
          <div><span>University</span><b>University of Karachi</b></div>
        </div>
      </Card>

      <Card title={`Group members (${MEMBERS.length})`}>
        <ul className="members">
          {MEMBERS.map((m, i) => (
            <li key={m.name} style={{ animationDelay: `${i * 60}ms` }}>
              <span className="avatar" aria-hidden="true">{initials(m.name)}</span>
              <div><b>{m.name}</b><small>{m.roll}</small></div>
            </li>
          ))}
        </ul>
      </Card>

      <div className="grid2">
        <Card title="What it does">
          <ul className="ticks">
            <li>Edit data or upload a CSV file</li>
            <li>Chi-square test: Poisson, Uniform, Normal</li>
            <li>M/M/1, M/G/1, G/G/1, M/M/c, M/G/c, G/G/c</li>
            <li>LCG random numbers and discrete event simulation</li>
            <li>Gantt charts, graphs and an animated replay</li>
            <li>Simulation against formula, with 95% intervals</li>
          </ul>
        </Card>
        <Card title="How it is built">
          <ul className="ticks">
            <li><b>C#</b> (.NET 10): every calculation</li>
            <li><b>ASP.NET Core</b>: connects the screens to C#</li>
            <li><b>Math.NET Numerics</b>: chi-square and normal tables</li>
            <li><b>Next.js</b> and <b>Recharts</b>: screens and graphs</li>
            <li><b>xUnit</b>: automated tests</li>
          </ul>
        </Card>
      </div>
    </>
  );
}
