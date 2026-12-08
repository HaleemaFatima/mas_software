# MAS Simulator

Queuing models and discrete event simulation (DES), built for the **Modeling and
Simulation** course, Department of Computer Science, University of Karachi.
Course supervisor: Dr. Shaista Rais.

- [What it does](#what-it-does)
- [Quick start](#quick-start)
- [User guide](#user-guide)
- [Developer guide](#developer-guide)
- [Status](#status)

## What it does

```
data -> chi-square test -> six queuing models -> simulation -> comparison
```

| Screen | What you can do |
|---|---|
| **Data** | Edit the table, upload or download CSV, see Lambda, Mu, Ca, Cs and histograms |
| **Chi-square** | Test Poisson (times or counts), Uniform or Normal, with the full table |
| **Models** | M/M/1, M/G/1, G/G/1, M/M/c, M/G/c, G/G/c with step-by-step working |
| **Simulation** | With or without priority; built-in random numbers, LCG, or dataset replay; customer table, event log, Gantt chart, graphs (wait, inter-arrival vs time, turnaround, queue length), animated replay |
| **Compare** | Simulation against the formula, with 95% confidence intervals |

| Part | Technology |
|---|---|
| Calculations | C# (.NET 10), Math.NET Numerics |
| API | ASP.NET Core (C#) |
| Screens | Next.js, TypeScript, Tailwind CSS, Recharts |
| Tests | xUnit (C#) |

## Quick start

Install these first:

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22](https://nodejs.org)

```
git clone https://github.com/SamiiiU/mas_software.git
cd mas_software
```

**Windows:** double-click `RUN_APP.bat`. The first run takes a minute or more because
it downloads packages. Then open **http://localhost:5199** (refresh if it opened too
early). Close the black window to stop the app.

**Any system:**

```
cd web
npm ci
npm run build
```

Copy everything inside `web/out` into `src/Mas.Web/wwwroot` (create that folder), then:

```
cd ../src/Mas.Web
dotnet run --no-launch-profile --urls http://localhost:5199
```

| Problem | Fix |
|---|---|
| `dotnet` or `npm` not found | Install the tools above, then open a new terminal |
| Port 5199 already in use | Stop the other copy of the app |
| Page shows an old version | Press Ctrl + F5 |
| "Cannot reach the C# program" | The server is not running |
| No animations | Your system asks for reduced motion |

## User guide

1. **Data:** use the sample or your own. A CSV needs these columns, with arrivals in
   order. Click **Apply changes** after editing.

   ```
   ArrivalTime,ServiceTime_Min
   07:10,10
   07:18,6
   ```

2. **Chi-square:** choose a distribution and data, then **Run test**. The test uses
   up to the first 20 dataset rows (giving 19 inter-arrival times when 20 rows are
   present) or the first 20 pasted values. If the statistic is below the critical
   value, H0 is accepted (statistically, "not rejected").
   A warning appears when expected counts are below 5.
3. **Models:** M means Poisson arrivals or exponential service; G means any
   distribution. Enter arrival variance (sigma a squared), service variance
   (sigma s squared), and `c`, the number of servers. Click **Calculate**.
4. **Simulation:** choose **Random numbers**, **LCG**, or **Replay dataset**, then **Run
   simulation**. Press **Play simulation** above the Gantt chart to watch it.
5. **Compare:** choose Exponential, Uniform, or Normal durations independently for arrivals and service. Enter native
   parameters; the app calculates moments, CDF tables, charts, and the model label.
   Poisson event counts remain separate in the Chi-square screen.

| Symbol | Meaning |
|---|---|
| Lambda, Mu | Arrival rate; service rate of one server |
| Ca, Cs | Standard deviation / mean of inter-arrival and service times |
| Rho | Server utilisation (the formulas need Rho below 1) |
| Lq, L | Average number waiting; in the system |
| Wq, W | Average wait; total time in the system |

## Developer guide

### Folders

```
RUN_APP.bat              Build and run
data/                    Sample dataset and older Excel results
docs/                    Older report
src/
  Mas.Core/              All calculations
    Formulas.cs            EVERY formula, with comments
    QueuingModels.cs       Six models and their steps
    Dataset.cs, CsvData.cs Data and CSV
    ChiSquare.cs           Chi-square tests
    RandomNumbers.cs       LCG
    Generator.cs           Random times, replications
    Simulation.cs          DES
    ChartData.cs           Numbers for graphs
  Mas.Web/Program.cs     API; also serves the screens
  Mas.Tests/             Tests
web/                     Next.js screens (display only)
  app/page.tsx             Sidebar and tab switching only
  app/globals.css          Colours, layout, animations
  tabs/                    One file per screen: DataTab, ChiSquareTab, ModelsTab,
                           SimulationTab, CompareTab, AboutTab (group members)
  components/              Shared pieces: ui (boxes, tables), charts, gantt,
                           loading screen, shared (settings, histogram)
  lib/api.ts               Calls to the C# program
gui/, console_version/   OLDER versions, kept for reference
```

### How to change things

| Change | Where |
|---|---|
| A formula | `Formulas.cs`. For queuing formulas, also its `Text...` and `Work...` lines, which the app shows |
| A new model | Formula in `Formulas.cs`, model in `QueuingModels.cs`, `/api/models` in `Program.cs`, then a test |
| A new random distribution | `Formulas.cs`, `Generator.cs`, `TIME_TYPES` in `components/shared.tsx` |
| Group members | `MEMBERS` in `web/tabs/AboutTab.tsx` |
| Default dataset | `data/Hospital_Dataset.csv` |
| Loading screen time | `MIN_TIME` in `web/components/loading.tsx` |

Rules: calculations stay in C#, each formula exists once, and every change gets a test.
After changing anything, run `RUN_APP.bat` again.

### Test

```
cd src
dotnet test
cd ../web
npm run lint
npm run build
```

### API

| Method and path | Purpose |
|---|---|
| GET `/api/sample` | Sample dataset |
| POST `/api/csv`, `/api/analyse` | Read a CSV; calculate Lambda, Mu, Ca, Cs |
| POST `/api/chi` | Chi-square test |
| POST `/api/models`, `/api/curve` | Six models; wait against utilisation |
| POST `/api/distribution`, `/api/classify` | Distribution moments, PDF/CDF tables and queueing classification |
| POST `/api/poisson-cdf` | Poisson event-count PMF and CDF (separate from durations) |
| POST `/api/simulate-random`, `/api/simulate`, `/api/replay` | Built-in RNG, LCG, and dataset replay |
| POST `/api/compare` | Simulation against formula |
| POST `/api/histogram` | Histogram counts |

Wrong input returns status 400 with `{ "error": "message" }`. Request formats are the
records at the end of `Program.cs`.

Simulation requests now accept native time parameters: `rate` for exponential,
`min` and `max` for uniform, `mean` and `sd` for ordinary normal, or
`constant` for deterministic durations. The older `poisson` kind remains an alias
for exponential duration sampling, and older `mean`/`cv` requests are translated
where possible. Poisson event counts use `/api/poisson-cdf` and the Chi-square tab.

### Methods

| Part | Method |
|---|---|
| M/M/1, M/M/c | Exact |
| M/G/1 | Pollaczek-Khinchine, exact |
| G/G/1 | Marchal approximation (course notes) |
| M/G/c, G/G/c | Wq(M/M/c) x (Ca^2 + Cs^2) / 2, approximation (course notes) |
| Random numbers | Built-in PRNG with separate auto-seeded streams |
| LCG | X(n+1) = (aX + c) mod m |
| Times | Exponential, Uniform, ordinary Normal |
| DES | Event list, one queue, c servers; FCFS or non-preemptive priority (1 = highest) |

### Deployment

The app is one .NET program that also serves the screens, so it needs a host that runs
.NET or Docker. Static hosting alone is not enough.

```
dotnet publish src/Mas.Web -c Release -o publish
cd publish
dotnet Mas.Web.dll --urls http://0.0.0.0:8080
```

Build the screens into `src/Mas.Web/wwwroot` first (see Quick start). The
program must start from inside `publish`. It stores no uploaded data.

## Status

**Done:** the five screens, all six models, chi-square, LCG, DES, Gantt, graphs,
animations, 23 automated tests.

**Left:** desktop window, hosting, final report.

**Known limits**

- The sample has only 20 customers, so chi-square expected counts fall below 5.
- The origin of the sample data is not confirmed. Do not describe it as observed data
  until it is.
- Normal uses its ordinary moments and CDF; a sampled negative duration gives a validation error.
- The formulas assume a steady state; seven sample customers arrive before opening time.
- Paths in the README files of the older versions may be out of date.
