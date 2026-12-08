"use client";
// About tab: the course, why the software is useful, a user manual, the group members and how it is built.
import { Card } from "@/components/ui";

// Group members in ascending roll-number order.
const MEMBERS: { name: string; roll: string }[] = [
  { name: "Aaisha Iqbal", roll: "B23110006001" },
  { name: "Abdul Rehman", roll: "B23110006005" },
  { name: "Arham Farooq", roll: "B23110006017" },
  { name: "Haleema Fatima", roll: "B23110006036" },
  { name: "Javeria Amir", roll: "B23110006049" },
  { name: "Layan Hassan", roll: "B23110006056" },
  { name: "Muhammad Ali", roll: "B23110006087" },
  { name: "Muneeb Roshan", roll: "B23110006125" },
  { name: "Sami Ullah", roll: "B23110006146" },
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
          runs a discrete event simulation with built-in random numbers, LCG, or recorded data, and compares the simulation with the formulas.
        </p>
        <div className="facts">
          <div><span>Course</span><b>Modeling and Simulation</b></div>
          <div><span>Supervisor</span><b>Dr. Shaista Rais</b></div>
          <div><span>Department</span><b>Computer Science, UBIT</b></div>
          <div><span>University</span><b>University of Karachi</b></div>
        </div>
      </Card>

      <Card title="Why it is useful">
        <p className="lead">
          Long queues waste time for customers and money for organisations such as hospitals, banks and offices.
          MAS Simulator shows how long people will wait, how busy each server is, and what changes if a server is added
          or customers are given priority, without changing anything in the real system.
        </p>
        <p className="note">
          It works from real recorded data: the chi-square test shows which model fits the data, the formulas give
          long-run averages, and the simulation shows every customer and event. Students see each step of the working,
          and decision makers get clear numbers and graphs.
        </p>
      </Card>

      <Card title="User manual">
        <ol className="manual">
          <li><b>Data:</b> use the sample data, edit the table, or upload a CSV with ArrivalTime (HH:MM) and ServiceTime_Min. Click <b>Apply changes</b>. Lambda, Mu, Ca and Cs are calculated for you.</li>
          <li><b>Chi-square:</b> choose a distribution and the data to test, then click <b>Run test</b>. If the chi-square value is below the critical value, the data fits.</li>
          <li><b>Models:</b> enter Lambda, Mu, arrival variance, service variance and the number of servers, then click <b>Calculate</b>. Choose a model under <b>Show steps for</b> to see the working.</li>
          <li><b>Simulation:</b> replay the dataset, use built-in random numbers, or use the seeded LCG. For generated times, choose each distribution and enter its parameters; statistics and CDF tables update automatically. Choose servers and priority, then click <b>Run simulation</b>.</li>
          <li><b>Compare:</b> choose the same settings and click <b>Compare</b> to check the simulation against the formula.</li>
        </ol>
        <p className="note">Tips: Rho must be below 1, or the queue grows forever. Use the same time unit, such as minutes, everywhere. More data gives a more reliable chi-square test.</p>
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
