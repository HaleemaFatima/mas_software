# Single-Server Queuing Models - M/M/1, M/G/1 and G/G/1

This is a **C# Console Application** that takes 20 patient records from a government
clinic OPD **token system** and runs all **three single-server queuing models** on the
same dataset, step by step, with every formula shown.

**Subject:** Modeling and Simulation (MAS)
**Language:** C# (.NET Framework)
**File:** `Program.cs`

---

## 1. The Three Models

A queuing model is written as **A/B/c**. The first letter is the ARRIVAL pattern, the
second is the SERVICE pattern, and the number is how many servers there are. All three
models here have one server (one doctor).

| Model | Arrival Pattern | Service Pattern | Formula Used |
|-------|-----------------|-----------------|--------------|
| **M/M/1** | Markovian (exponential) | Markovian (exponential) | Standard M/M/1 |
| **M/G/1** | Markovian (exponential) | General (any distribution) | Pollaczek-Khinchine |
| **G/G/1** | General (any distribution) | General (any distribution) | Kingman approximation |

**Markovian** means completely random, following an exponential distribution.
**General** means the data can have any shape, so the model uses the REAL variance
measured from the data instead of assuming it.

**Why three models?**
- M/M/1 is the simplest, but it assumes everything is perfectly random
- M/G/1 is more realistic because real service times are usually more predictable
- G/G/1 is the most realistic because it assumes nothing at all

All three use the **same** Lambda, Mu and Rho. Only the assumptions change.

---

## 2. The Clinic Scenario

This is exactly the pattern you see at a real government clinic:

| Event | Time |
|-------|------|
| Token counter **opens** | 07:00 AM |
| Doctor **starts** seeing patients | 08:00 AM |
| Token counter **closes** | 11:00 AM (no new patient after this) |
| Last token issued | 10:25 AM (Token 20) |
| Clinic **finished** | 11:01 AM |
| **Already in queue at 08:00** | **7 patients** |

**Key point:** People arrive before 7 in the morning and stand in line so they can get a
token. By the time the doctor arrives at 08:00, **7 patients are already waiting**.
Token 1 reached the clinic at **07:10** but still had to wait **50 minutes**, because
there was no doctor before 08:00.

---

## 3. What Research Is This Dataset Based On?

This dataset was not made up randomly. The numbers come from published research studies
on government hospitals in Pakistan:

| Research Finding | Source |
|------------------|--------|
| Doctors in Pakistan spend an average of **1.79 minutes** per patient | BMJ survey (Express Tribune) |
| Family Medicine OPD consultations average about **8 minutes** | Time-Motion Study, Lahore |
| A government OPD department sees **300 or more patients** daily | Time-Motion Study, Lahore |
| Total average waiting time is **45.18 +/- 39.37 minutes** | Tertiary care hospital study |
| Waiting from vitals check to doctor takes **26.83 minutes** | Time-Motion Study, Lahore |
| Waiting from doctor to pharmacy takes **42.5 minutes** | Time-Motion Study, Lahore |
| Waiting from doctor to ultrasound takes **152.5 minutes** (2.5 hours) | Time-Motion Study, Lahore |

---

## 4. The Dataset (20 Tokens)

| Token | Arrival | Inter-Arrival | Service Start | Service Time | Service End | Wait | Note |
|:-----:|:-------:|:-------------:|:-------------:|:------------:|:-----------:|:----:|:----:|
| 1  | 07:10 | -      | 08:00 | 10 min | 08:10 | 50 min | early |
| 2  | 07:18 | 8 min  | 08:10 | 6 min  | 08:16 | 52 min | early |
| 3  | 07:21 | 3 min  | 08:16 | 13 min | 08:29 | 55 min | early |
| 4  | 07:32 | 11 min | 08:29 | 5 min  | 08:34 | 57 min | early |
| 5  | 07:35 | 3 min  | 08:34 | 9 min  | 08:43 | 59 min | early |
| 6  | 07:50 | 15 min | 08:43 | 7 min  | 08:50 | 53 min | early |
| 7  | 07:58 | 8 min  | 08:50 | 12 min | 09:02 | 52 min | early |
| 8  | 08:00 | 2 min  | 09:02 | 6 min  | 09:08 | 62 min |  |
| 9  | 08:06 | 6 min  | 09:08 | 10 min | 09:18 | 62 min |  |
| 10 | 08:21 | 15 min | 09:18 | 8 min  | 09:26 | 57 min |  |
| 11 | 08:24 | 3 min  | 09:26 | 14 min | 09:40 | 62 min |  |
| 12 | 08:32 | 8 min  | 09:40 | 5 min  | 09:45 | 68 min |  |
| 13 | 08:47 | 15 min | 09:45 | 9 min  | 09:54 | 58 min |  |
| 14 | 08:51 | 4 min  | 09:54 | 11 min | 10:05 | 63 min |  |
| 15 | 09:06 | 15 min | 10:05 | 7 min  | 10:12 | 59 min |  |
| 16 | 09:23 | 17 min | 10:12 | 13 min | 10:25 | 49 min |  |
| 17 | 09:26 | 3 min  | 10:25 | 6 min  | 10:31 | 59 min |  |
| 18 | 09:49 | 23 min | 10:31 | 10 min | 10:41 | 42 min |  |
| 19 | 09:57 | 8 min  | 10:41 | 8 min  | 10:49 | 44 min |  |
| 20 | 10:25 | 28 min | 10:49 | 12 min | 11:01 | 24 min |  |

**Totals:** Inter-Arrival = **195 min** (19 gaps) | Service = **181 min** (20 patients)

**Observed:** ALL **20 out of 20** patients had to wait | Longest wait = **68 min**
(1.13 hours) | Average actual wait = **54.35 min** | Total waiting = **1087 min**

> **What "early" means:** A patient who was already standing in the queue before the
> doctor arrived at 08:00. There are 7 such patients.

---

## 5. Common Calculations (used by all three models)

### Step 1 - Inter-Arrival Time and Waiting Time
```
Inter-Arrival Time = Current Arrival - Previous Arrival
Waiting Time       = Service Start - Arrival Time
```

### Step 2 - Mean Inter-Arrival Time
```
Mean Inter-Arrival = Total / (n - 1) = 195 / 19 = 10.2632 minutes
```
> **Why (n - 1)?** Because 20 patients only have **19 gaps** between them.

### Step 3 - Mean Service Time
```
Mean Service Time = Total / n = 181 / 20 = 9.05 minutes
```

### Step 4 - Arrival Rate (Lambda)
```
Lambda = 1 / 10.2632 = 0.097436 patients/min = 5.85 per hour
```

### Step 5 - Service Rate (Mu)
```
Mu = 1 / 9.05 = 0.110497 patients/min = 6.63 per hour
```

### Step 6 - Server Utilization (Rho)
```
Rho = 0.097436 / 0.110497 = 0.881795  (88.18%)
```
> **Important rule:** Rho must always be **less than 1**.
> - `Rho < 1` -> the system is **STABLE**
> - `Rho >= 1` -> the system is **UNSTABLE** (queue never clears)

### Step 7 - Variance and Coefficient of Variation
M/M/1 does not need these, but M/G/1 and G/G/1 do.
```
Variance = Sum of (value - mean)^2 / (count - 1)
C        = Standard Deviation / Mean
```

| Measure | Inter-Arrival Times | Service Times |
|---------|---------------------|---------------|
| Mean | 10.2632 min | 9.05 min |
| Variance | 53.8713 | 7.9447 |
| Standard Deviation | 7.3397 | 2.8186 |
| **Coefficient of Variation** | **Ca = 0.7152** | **Cs = 0.3115** |

**How to read C:**
- `C = 1` means the data is exactly as random as an exponential distribution
- `C < 1` means the data is **more regular** than exponential
- `C > 1` means the data is **more irregular (bursty)** than exponential

> Our Cs is only **0.3115**, which means the doctor takes a fairly steady amount of time
> per patient. M/M/1 wrongly assumes Cs = 1. This single fact is the reason the three
> models give different answers.

---

## 6. Model 1 - M/M/1

**M** = random arrivals | **M** = random (exponential) service | **1** = one server

```
Lq = Rho^2 / (1 - Rho)
   = 0.777562 / 0.118205 = 6.5781 patients

Wq = Lq / Lambda
   = 6.5781 / 0.097436 = 67.5118 minutes  (1.13 hours)

W  = Wq + (1 / Mu)
   = 67.5118 + 9.05 = 76.5618 minutes  (1.28 hours)

L  = Lambda * W
   = 0.097436 * 76.5618 = 7.4599 patients

Idle Time = 1 - Rho = 0.118205  (11.82%)
```

---

## 7. Model 2 - M/G/1

**M** = random arrivals | **G** = general service time | **1** = one server

This model keeps random arrivals but uses the **REAL variance** of the service times.
The formula is called the **Pollaczek-Khinchine** formula.

```
Lq = (Lambda^2 * Var(S) + Rho^2) / (2 * (1 - Rho))
   = ((0.097436^2 * 7.9447) + 0.777562) / (2 * 0.118205)
   = (0.075434 + 0.777562) / 0.236410
   = 3.6081 patients

Wq = Lq / Lambda       = 3.6081 / 0.097436 = 37.0303 minutes  (0.62 hours)
W  = Wq + (1 / Mu)     = 37.0303 + 9.05    = 46.0803 minutes  (0.77 hours)
L  = Lambda * W        = 0.097436 * 46.0803 = 4.4899 patients
```

> Wq dropped from **67.51** (M/M/1) to **37.03** minutes, because the real service times
> are far more regular than M/M/1 assumed.

---

## 8. Model 3 - G/G/1

**G** = general arrivals | **G** = general service | **1** = one server

This model assumes nothing at all. It uses the real variation of **both** arrivals and
service. There is no exact formula for G/G/1, so we use the **Kingman approximation**.

```
Wq = (Rho / (1 - Rho)) * ((Ca^2 + Cs^2) / 2) * (1 / Mu)
   = (0.8818 / 0.1182) * ((0.5115 + 0.0970) / 2) * 9.05
   = 7.4598 * 0.3042 * 9.05
   = 20.5386 minutes  (0.34 hours)

Lq = Lambda * Wq       = 0.097436 * 20.5386 = 2.0012 patients
W  = Wq + (1 / Mu)     = 20.5386 + 9.05     = 29.5886 minutes  (0.49 hours)
L  = Lambda * W        = 0.097436 * 29.5886 = 2.8830 patients
```

> Wq dropped again to **20.54** minutes, because the arrivals are also more regular than
> the earlier models assumed (Ca = 0.7152, not 1).

---

## 9. Comparison of All Three Models

| Model | Lq (patients) | Wq (min) | W (min) | L (patients) |
|-------|:-------------:|:--------:|:-------:|:------------:|
| **M/M/1** | 6.5781 | 67.5118 | 76.5618 | 7.4599 |
| **M/G/1** | 3.6081 | 37.0303 | 46.0803 | 4.4899 |
| **G/G/1** | 2.0012 | 20.5386 | 29.5886 | 2.8830 |

### What each model assumes

| Model | Arrival Assumption | Service Assumption |
|-------|--------------------|--------------------|
| **M/M/1** | Exponential (Ca forced to 1) | Exponential (Cs forced to 1) |
| **M/G/1** | Exponential (Ca forced to 1) | Real data (Cs = 0.3115) |
| **G/G/1** | Real data (Ca = 0.7152) | Real data (Cs = 0.3115) |

### Why does the estimate keep dropping?

1. **M/M/1 forces both Ca and Cs to 1.** Our real data has Cs = 0.3115, far lower, so
   M/M/1 assumes much more randomness than actually exists.

2. **M/G/1 corrects the service side** by using the real variance. The estimate
   immediately drops from 67.51 to 37.03 minutes.

3. **G/G/1 corrects the arrival side as well.** The estimate drops again to 20.54 minutes.

4. **The rule of queuing theory:** THE MORE VARIATION A QUEUE HAS, THE LONGER THE WAIT.
   Our clinic has fairly steady service times, so the realistic models predict a shorter
   queue.

---

## 10. Actual Results vs the Three Models

| Measure | Actual (data) | M/M/1 | M/G/1 | G/G/1 |
|---------|:-------------:|:-----:|:-----:|:-----:|
| Average wait in queue (min) | **54.35** | 67.51 | 37.03 | 20.54 |
| Average patients in queue | - | 6.58 | 3.61 | 2.00 |
| Average time in system (min) | - | 76.56 | 46.08 | 29.59 |
| Average patients in system | - | 7.46 | 4.49 | 2.88 |

**Observed facts:**
- All **20 out of 20** patients had to wait
- Longest single wait was **68 minutes** (1.13 hours)
- **7 patients** were already queued before the doctor arrived at 08:00

### Which model is closest to reality?

The actual average wait was **54.35 minutes**. On the surface M/M/1 (67.51) looks
closest, but that is **misleading**, and it is important to explain why.

All three formulas assume the clinic starts **EMPTY**. Our clinic did not. Seven patients
were already standing in line before the doctor even arrived, and Token 1 had waited 50
minutes before being seen. That starting backlog pushes the real average wait up by a
large amount, and M/M/1 happens to overestimate by a similar amount, so the two numbers
land close together **by coincidence**.

**G/G/1 is still the most statistically correct model** of the three, because it is the
only one that uses the real variation of both the arrivals and the service times. If the
clinic had started empty, G/G/1 would be the closest match.

### Why does a real hospital visit take even longer?

Research shows the full patient journey has several more stages, each with its own queue:
- Registration and welfare counter: **about 17 minutes**
- Vitals check to doctor: **about 27 minutes**
- Doctor to pharmacy: **about 43 minutes**
- Doctor to laboratory: **about 34 minutes**
- Doctor to ultrasound: **about 153 minutes (2.5 hours)**

All three of our models cover only **one stage** - the doctor consultation queue.
Modelling the whole journey would need a **network of queues** or an **M/M/c** model.

---

## 11. Chi-Square Goodness-of-Fit Test

M/M/1 and M/G/1 both assume **Markovian arrivals**, which means the inter-arrival times
must follow an **exponential distribution**. The chi-square test checks this.

**H0:** The inter-arrival times DO follow an exponential distribution
**H1:** The inter-arrival times DO NOT follow an exponential distribution
**Alpha:** 0.05

| Class | Interval (min) | Observed (O) | Expected (E) | (O-E)^2/E |
|:-----:|:--------------:|:------------:|:------------:|:---------:|
| 1 | 0 < x <= 4 | 6 | 6.1326 | 0.0029 |
| 2 | 4 < x <= 9 | 5 | 4.9622 | 0.0003 |
| 3 | 9 < x <= 15 | 5 | 3.4995 | 0.6434 |
| 4 | x > 15 | 3 | 4.4057 | 0.4485 |
| | **Total** | **19** | **19.00** | **1.0951** |

```
Chi-square calculated = 1.0951
Degrees of freedom    = k - 1 - 1 = 4 - 1 - 1 = 2
Chi-square critical   = 5.9915   (alpha = 0.05, df = 2)
p-value               = 0.5784

1.0951 < 5.9915  ->  ACCEPT H0
```

**Result:** The arrivals DO follow an exponential distribution, so the Markovian arrival
assumption used by **M/M/1 and M/G/1 is statistically justified**.

Full calculation is in **Sheet 3** of `Queuing_Models_Analysis.xlsx` with live Excel
formulas.

---

## 12. How to Run the Program

### Requirement
A Windows PC with **.NET Framework 4.x**, which is already built into Windows 8, 10 and 11.
The .NET **SDK** is NOT needed - Windows already ships with the compiler (`csc.exe`).

### Method 1 - RUN.bat (recommended - works on any PC)
**Double-click `RUN.bat`.**

This is the safest option for a group submission. The script:
1. Tries to run the ready-made `QueuingModel.exe`
2. If that fails for any reason, it automatically **rebuilds the EXE** from `Program.cs`
   using the C# compiler that is already inside Windows
3. If no .NET is found at all, it prints clear instructions on how to fix it

### Method 2 - Ready EXE directly
Double-click `QueuingModel.exe`. It calculates all three models and prints the comparison.

### Method 3 - Compile and run from PowerShell
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /out:QueuingModel.exe Program.cs
.\QueuingModel.exe
```

### Method 4 - Visual Studio
1. Open Visual Studio
2. **Create a new project** -> **Console App**
3. Give the project a name and click **Create**
4. Delete all the code in the `Program.cs` file that opens
5. Copy and paste the full code from this folder's `Program.cs`
6. Press **Ctrl + F5** to run without debugging

### Method 5 - If the .NET SDK is installed
```powershell
dotnet new console -o . --force
dotnet run
```

---

## 13. Troubleshooting - "The EXE does not run on my PC"

This is the most common problem when a project is shared between group members.
Here is what causes it and how to fix it.

### Fastest fix: use RUN.bat

**Double-click `RUN.bat` instead of the EXE.** It detects the problem and rebuilds the
program automatically. This solves almost every case below.

### Common causes

| Symptom | Cause | Fix |
|---------|-------|-----|
| Window flashes and closes instantly | You double-clicked the EXE and it finished | The program waits for a key press at the end, so this usually means it crashed on startup - use `RUN.bat` |
| "This app can't run on your PC" | Missing .NET Framework | Run `RUN.bat`, or install .NET Framework 4.8 |
| "You must install .NET Framework" popup | .NET not enabled on that PC | See the steps below |
| Windows SmartScreen blocks it | Unsigned EXE downloaded from the internet | Click "More info" then "Run anyway" |
| Antivirus deletes the EXE | A freshly compiled EXE with no signature can look suspicious | Run `RUN.bat` to rebuild it locally, or add a folder exception |
| EXE missing from the folder | Antivirus removed it, or it was not extracted | Run `RUN.bat` - it rebuilds from `Program.cs` |

### How to install / enable .NET Framework

**Option 1 - Turn on the Windows feature (no download needed)**
1. Press the Windows key and type: `Windows Features`
2. Open **Turn Windows features on or off**
3. Tick **.NET Framework 3.5** and **.NET Framework 4.x**
4. Click OK and restart the PC

**Option 2 - Download from Microsoft**
Search for **".NET Framework 4.8 runtime download"**, install it, and try again.

**Option 3 - Skip the EXE completely**
Open Visual Studio, create a **Console App**, paste the code from `Program.cs`, and
press **Ctrl + F5**. This always works and needs no EXE at all.

### Technical details (if the teacher asks)

| Property | Value |
|----------|-------|
| EXE architecture | **x86 (32-bit)** - runs on both 32-bit and 64-bit Windows |
| Target runtime | .NET Framework 4.0 (`v4.0.30319`) |
| External libraries | **None** - only `mscorlib` and `System`, both built into Windows |
| Compiler used | `csc.exe`, which ships with Windows |

The program uses no third-party libraries at all, so there is nothing extra to install
beyond the .NET Framework that Windows already includes.

---

## 14. Files in This Folder

| File | What it is |
|------|------------|
| `RUN.bat` | **Double-click this to run** - rebuilds the EXE automatically if needed |
| `Program.cs` | Main C# source code - all three models, with comments |
| `QueuingModel.exe` | Compiled program - runs directly |
| `Hospital_Dataset.csv` | The token dataset (opens in Excel) |
| `Model_Results.csv` | All three models + chi-square results (opens in Excel) |
| `Queuing_Models_Analysis.xlsx` | 4-sheet Excel workbook with LIVE formulas |
| `Queuing_Models_Report.docx` | Word report (for submission) |
| `README.md` | This documentation file |

---

## 15. Formula Sheet (Quick Revision)

### Common to all three models

| # | Quantity | Symbol | Formula |
|---|----------|--------|---------|
| 1 | Inter-Arrival Time | - | Current Arrival - Previous Arrival |
| 2 | Waiting Time | - | Service Start - Arrival Time |
| 3 | Mean Inter-Arrival | 1/Lambda | Total Inter-Arrival / (n - 1) |
| 4 | Mean Service Time | 1/Mu | Total Service Time / n |
| 5 | Arrival Rate | Lambda | 1 / Mean Inter-Arrival Time |
| 6 | Service Rate | Mu | 1 / Mean Service Time |
| 7 | Server Utilization | Rho | Lambda / Mu |
| 8 | Idle Time | - | 1 - Rho |
| 9 | Variance | Var | Sum of (x - mean)^2 / (count - 1) |
| 10 | Coefficient of Variation | C | Standard Deviation / Mean |

### Model-specific formulas

| Model | Quantity | Formula |
|-------|----------|---------|
| **M/M/1** | Lq | Rho^2 / (1 - Rho) |
| **M/G/1** | Lq | (Lambda^2 * Var(S) + Rho^2) / (2 * (1 - Rho))   *[Pollaczek-Khinchine]* |
| **G/G/1** | Wq | (Rho / (1 - Rho)) * ((Ca^2 + Cs^2) / 2) * (1/Mu)   *[Kingman]* |
| All | Wq | Lq / Lambda   (or Lq = Lambda * Wq) |
| All | W | Wq + (1 / Mu) |
| All | L | Lambda * W   *(Little's Law)* |

**Stability Condition:** Rho < 1 (otherwise the system becomes unstable)

---

## 16. References

1. Time-Motion Analysis of Patient Flow in a Family Medicine Department of a Tertiary
   Care Hospital in Lahore - PMC (PMC13188623)
2. A Comprehensive Analysis of Wait Times in Ambulatory Obstetrics and Gynecology
   Clinic at a Tertiary Care Hospital in Pakistan - PMC (PMC11479429)
3. Measuring OPD Patient Satisfaction with Different Service Delivery Aspects at
   Public Hospitals in Pakistan - IJERPH (PMC6651288)
4. "Doctors in Pakistan give less time to patients" - The Express Tribune
   (BMJ survey: 1.79 minutes per patient)
