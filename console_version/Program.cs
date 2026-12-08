using System;

// =====================================================================
//  Single Server Queuing Models: M/M/1, M/G/1 and G/G/1
//  Pakistani Government Clinic - OPD Patient Dataset (20 Patients)
//  Simple Console Application (Easy Mode)
// =====================================================================

namespace HospitalQueuingModel
{
    class Program
    {
        static void Main(string[] args)
        {
            // -------------------------------------------------------------
            // STEP 0: Store all the data in arrays
            // -------------------------------------------------------------

            // Patient ID numbers
            int[] patientId = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
                                11, 12, 13, 14, 15, 16, 17, 18, 19, 20 };

            // Arrival time (when the patient reached the clinic and got a token)
            // IMPORTANT: The token counter opens at 07:00 AM but the doctor starts
            // seeing patients only at 08:00 AM. This is why the first 7 patients
            // arrive BEFORE 08:00 - they are already standing in the queue when
            // the OPD officially opens. This is very common in Pakistani govt clinics.
            // The token counter closes at 11:00 AM, so no new patient joins after that.
            string[] arrivalTime = { "07:10", "07:18", "07:21", "07:32", "07:35",
                                     "07:50", "07:58", "08:00", "08:06", "08:21",
                                     "08:24", "08:32", "08:47", "08:51", "09:06",
                                     "09:23", "09:26", "09:49", "09:57", "10:25" };

            // Arrival time converted into minutes (07:10 = 430 minutes)
            // This makes it easy to calculate the inter-arrival time
            int[] arrivalMinutes = { 430, 438, 441, 452, 455,
                                     470, 478, 480, 486, 501,
                                     504, 512, 527, 531, 546,
                                     563, 566, 589, 597, 625 };

            // Service start time (when the doctor actually called the token)
            // Token 1 arrived at 07:10 but was seen at 08:00, because the doctor
            // was not available before that. After that every patient waits until
            // the doctor finishes with the previous token.
            string[] serviceStartTime = { "08:00", "08:10", "08:16", "08:29", "08:34",
                                          "08:43", "08:50", "09:02", "09:08", "09:18",
                                          "09:26", "09:40", "09:45", "09:54", "10:05",
                                          "10:12", "10:25", "10:31", "10:41", "10:49" };

            // Service time (how many minutes the doctor took for each token)
            int[] serviceTime = { 10, 6, 13, 5, 9,
                                  7, 12, 6, 10, 8,
                                  14, 5, 9, 11, 7,
                                  13, 6, 10, 8, 12 };

            // Service end time (when the patient's checkup finished)
            string[] serviceEndTime = { "08:10", "08:16", "08:29", "08:34", "08:43",
                                        "08:50", "09:02", "09:08", "09:18", "09:26",
                                        "09:40", "09:45", "09:54", "10:05", "10:12",
                                        "10:25", "10:31", "10:41", "10:49", "11:01" };

            // Actual waiting time of each patient in the queue
            // Formula: Service Start - Arrival Time
            // The early birds wait the longest because they arrive before the
            // doctor even starts, and then the queue in front of them is served first.
            int[] waitTime = { 50, 52, 55, 57, 59,
                               53, 52, 62, 62, 57,
                               62, 68, 58, 63, 59,
                               49, 59, 42, 44, 24 };

            // Clinic timings (used only for the report text)
            string opdOpenTime = "08:00";      // doctor starts seeing patients
            string tokenCloseTime = "11:00";   // token counter shuts, no new patients

            // Total number of patients
            int n = patientId.Length;

            // Array to store the inter-arrival times
            // The first patient has no inter-arrival time, so it stays 0
            int[] interArrival = new int[n];
            interArrival[0] = 0;

            // Run a loop to find the inter-arrival time of every patient
            // Formula: current arrival - previous arrival
            for (int i = 1; i < n; i++)
            {
                interArrival[i] = arrivalMinutes[i] - arrivalMinutes[i - 1];
            }

            // =============================================================
            // STEP 1: Display the complete dataset (with inter-arrival times)
            // =============================================================
            Console.WriteLine("=====================================================================");
            Console.WriteLine("   SINGLE SERVER QUEUING MODELS - M/M/1, M/G/1, G/G/1 - CLINIC OPD   ");
            Console.WriteLine("=====================================================================");
            Console.WriteLine();

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("CLINIC TIMINGS");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Token counter opens   : 07:00 AM");
            Console.WriteLine("Doctor starts OPD     : " + opdOpenTime + " AM");
            Console.WriteLine("Token counter closes  : " + tokenCloseTime + " AM  (no new patients after this)");
            Console.WriteLine("Doctor works until all issued tokens are finished.");
            Console.WriteLine();

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 1: COMPLETE DATASET WITH INTER-ARRIVAL AND WAITING TIMES");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine();

            // Print the table header (format alignment keeps the columns straight)
            Console.WriteLine("{0,-8}{1,-10}{2,-15}{3,-15}{4,-13}{5,-12}{6,-10}{7,-8}",
                              "Token", "Arrival", "InterArrival", "ServiceStart", "ServiceTime",
                              "ServiceEnd", "Wait", "Note");
            Console.WriteLine("------------------------------------------------------------------------------------------");

            // Print one row for every patient
            for (int i = 0; i < n; i++)
            {
                // For the first patient we show "-" as the inter-arrival time
                string iat;
                if (i == 0)
                    iat = "-";
                else
                    iat = interArrival[i] + " min";

                // Mark the patients who were already standing in the queue
                // before the doctor even started the OPD at 08:00
                string note = "";
                if (String.Compare(arrivalTime[i], opdOpenTime) < 0)
                {
                    note = "early";
                }

                Console.WriteLine("{0,-8}{1,-10}{2,-15}{3,-15}{4,-13}{5,-12}{6,-10}{7,-8}",
                                  patientId[i],
                                  arrivalTime[i],
                                  iat,
                                  serviceStartTime[i],
                                  serviceTime[i] + " min",
                                  serviceEndTime[i],
                                  waitTime[i] + " min",
                                  note);
            }
            Console.WriteLine("------------------------------------------------------------------------------------------");
            Console.WriteLine();
            Console.WriteLine("Note: 'early' means the patient was ALREADY waiting in the queue");
            Console.WriteLine("      before the doctor started the OPD at " + opdOpenTime + ".");
            Console.WriteLine();

            // Count how many patients actually had to wait, and find the total
            // and the longest wait. This is the REAL observed data, not a formula.
            int totalWait = 0;
            int waitedCount = 0;
            int maxWait = 0;
            int earlyCount = 0;
            for (int i = 0; i < n; i++)
            {
                totalWait = totalWait + waitTime[i];
                if (waitTime[i] > 0)
                {
                    waitedCount = waitedCount + 1;
                }
                if (waitTime[i] > maxWait)
                {
                    maxWait = waitTime[i];
                }
                // Count how many were already in the queue before the OPD opened
                if (String.Compare(arrivalTime[i], opdOpenTime) < 0)
                {
                    earlyCount = earlyCount + 1;
                }
            }
            double avgActualWait = (double)totalWait / n;

            Console.WriteLine("Already in queue at " + opdOpenTime + " : " + earlyCount + " patients");
            Console.WriteLine("Patients who had to wait : " + waitedCount + " out of " + n);
            Console.WriteLine("Longest wait observed    : " + maxWait + " minutes ("
                              + Math.Round(maxWait / 60.0, 2) + " hours)");
            Console.WriteLine("Average actual wait      : " + Math.Round(avgActualWait, 2) + " minutes ("
                              + Math.Round(avgActualWait / 60.0, 2) + " hours)");
            Console.WriteLine("Total waiting time       : " + totalWait + " minutes for all patients");
            Console.WriteLine("Clinic finished at       : " + serviceEndTime[n - 1]);
            Console.WriteLine();

            // =============================================================
            // STEP 2: Calculate the Mean Inter-Arrival Time
            // =============================================================

            // Add up all the inter-arrival times
            int totalInterArrival = 0;
            for (int i = 1; i < n; i++)
            {
                totalInterArrival = totalInterArrival + interArrival[i];
            }

            // Note: we divide by (n - 1) because 20 patients only have 19 gaps
            // between them (there was nobody before the first patient)
            double meanInterArrival = (double)totalInterArrival / (n - 1);

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 2: MEAN INTER-ARRIVAL TIME");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : Mean Inter-Arrival = Total Inter-Arrival Time / (n - 1)");
            Console.WriteLine("Total Inter-Arrival Time = " + totalInterArrival + " minutes");
            Console.WriteLine("Number of Intervals      = " + (n - 1));
            Console.WriteLine("Calculation              = " + totalInterArrival + " / " + (n - 1));
            Console.WriteLine("Mean Inter-Arrival Time  = " + Math.Round(meanInterArrival, 4) + " minutes");
            Console.WriteLine();

            // =============================================================
            // STEP 3: Calculate the Mean Service Time
            // =============================================================

            // Add up all the service times
            int totalServiceTime = 0;
            for (int i = 0; i < n; i++)
            {
                totalServiceTime = totalServiceTime + serviceTime[i];
            }

            double meanServiceTime = (double)totalServiceTime / n;

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 3: MEAN SERVICE TIME");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : Mean Service Time = Total Service Time / n");
            Console.WriteLine("Total Service Time = " + totalServiceTime + " minutes");
            Console.WriteLine("Number of Patients = " + n);
            Console.WriteLine("Calculation        = " + totalServiceTime + " / " + n);
            Console.WriteLine("Mean Service Time  = " + Math.Round(meanServiceTime, 4) + " minutes");
            Console.WriteLine();

            // =============================================================
            // STEP 4: Calculate Lambda (Arrival Rate)
            // =============================================================

            // Lambda tells how many patients arrive in one minute on average
            double lambda = 1.0 / meanInterArrival;

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 4: ARRIVAL RATE (LAMBDA)");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : Lambda = 1 / Mean Inter-Arrival Time");
            Console.WriteLine("Calculation = 1 / " + Math.Round(meanInterArrival, 4));
            Console.WriteLine("Lambda      = " + Math.Round(lambda, 6) + " patients per minute");
            Console.WriteLine("Lambda      = " + Math.Round(lambda * 60, 4) + " patients per hour");
            Console.WriteLine();

            // =============================================================
            // STEP 5: Calculate Mu (Service Rate)
            // =============================================================

            // Mu tells how many patients the doctor can finish in one minute
            double mu = 1.0 / meanServiceTime;

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 5: SERVICE RATE (MU)");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : Mu = 1 / Mean Service Time");
            Console.WriteLine("Calculation = 1 / " + Math.Round(meanServiceTime, 4));
            Console.WriteLine("Mu          = " + Math.Round(mu, 6) + " patients per minute");
            Console.WriteLine("Mu          = " + Math.Round(mu * 60, 4) + " patients per hour");
            Console.WriteLine();

            // =============================================================
            // STEP 6: Calculate Server Utilization (Rho)
            // =============================================================

            // Rho shows how much of the time the server (doctor) stays busy
            double rho = lambda / mu;

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 6: SERVER UTILIZATION (RHO)");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : Rho = Lambda / Mu");
            Console.WriteLine("Calculation = " + Math.Round(lambda, 6) + " / " + Math.Round(mu, 6));
            Console.WriteLine("Rho         = " + Math.Round(rho, 6));
            Console.WriteLine("Rho in %    = " + Math.Round(rho * 100, 2) + " %");
            Console.WriteLine();

            // If rho is greater than or equal to 1 the system becomes unstable
            // (the queue never clears). In that case the formulas below give
            // wrong negative answers, so we must check it first.
            if (rho >= 1)
            {
                Console.WriteLine("WARNING: Rho >= 1, system is UNSTABLE.");
                Console.WriteLine("Queue length becomes infinite, so Lq/Wq/W/L cannot be calculated.");
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                return;
            }

            // =============================================================
            // STEP 7: Lq - Average number of patients WAITING in queue
            // =============================================================

            double lq = (rho * rho) / (1 - rho);

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 7: AVERAGE NUMBER OF PATIENTS IN QUEUE (Lq)");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : Lq = (Rho * Rho) / (1 - Rho)");
            Console.WriteLine("Calculation = (" + Math.Round(rho, 4) + " * " + Math.Round(rho, 4) + ") / (1 - " + Math.Round(rho, 4) + ")");
            Console.WriteLine("Calculation = " + Math.Round(rho * rho, 6) + " / " + Math.Round(1 - rho, 6));
            Console.WriteLine("Lq          = " + Math.Round(lq, 4) + " patients");
            Console.WriteLine();

            // =============================================================
            // STEP 8: Wq - Average WAITING time in queue
            // =============================================================

            double wq = lq / lambda;

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 8: AVERAGE WAITING TIME IN QUEUE (Wq)");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : Wq = Lq / Lambda");
            Console.WriteLine("Calculation = " + Math.Round(lq, 4) + " / " + Math.Round(lambda, 6));
            Console.WriteLine("Wq          = " + Math.Round(wq, 4) + " minutes");
            Console.WriteLine();

            // =============================================================
            // STEP 9: W - Average time in SYSTEM (waiting + service)
            // =============================================================

            double w = wq + (1 / mu);

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 9: AVERAGE TIME IN SYSTEM (W)");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : W = Wq + (1 / Mu)");
            Console.WriteLine("Calculation = " + Math.Round(wq, 4) + " + " + Math.Round(1 / mu, 4));
            Console.WriteLine("W           = " + Math.Round(w, 4) + " minutes");
            Console.WriteLine();

            // =============================================================
            // STEP 10: L - Average number of patients in SYSTEM
            // =============================================================

            double l = lambda * w;

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 10: AVERAGE NUMBER OF PATIENTS IN SYSTEM (L)");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : L = Lambda * W   (Little's Law)");
            Console.WriteLine("Calculation = " + Math.Round(lambda, 6) + " * " + Math.Round(w, 4));
            Console.WriteLine("L           = " + Math.Round(l, 4) + " patients");
            Console.WriteLine();

            // =============================================================
            // STEP 11: Idle Time - how much time the server stays free
            // =============================================================

            double idleTime = 1 - rho;

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 11: SERVER IDLE TIME");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("Formula : Idle Time = 1 - Rho");
            Console.WriteLine("Calculation = 1 - " + Math.Round(rho, 6));
            Console.WriteLine("Idle Time   = " + Math.Round(idleTime, 6));
            Console.WriteLine("Idle Time % = " + Math.Round(idleTime * 100, 2) + " %");
            Console.WriteLine();

            // =============================================================
            // STEP 12: Variance and Coefficient of Variation
            // =============================================================
            // The M/M/1 model assumes both arrivals and service are completely
            // random (exponential). The M/G/1 and G/G/1 models do NOT make that
            // assumption, so they need the VARIANCE of the real data instead.
            //
            // Coefficient of Variation (C) = Standard Deviation / Mean
            // It tells how "spread out" the data is compared to its average.
            //   C = 1  -> exactly as random as an exponential distribution
            //   C < 1  -> more regular / predictable than exponential
            //   C > 1  -> more irregular / bursty than exponential

            // --- Variance of the inter-arrival times ---
            // Sample variance = sum of (value - mean) squared, divided by (count - 1)
            // There are only (n - 1) inter-arrival values, so the count is (n - 1).
            double sumSqArrival = 0;
            for (int i = 1; i < n; i++)
            {
                double diffA = interArrival[i] - meanInterArrival;
                sumSqArrival = sumSqArrival + (diffA * diffA);
            }
            double varArrival = sumSqArrival / ((n - 1) - 1);
            double sdArrival = Math.Sqrt(varArrival);
            double ca = sdArrival / meanInterArrival;

            // --- Variance of the service times ---
            double sumSqService = 0;
            for (int i = 0; i < n; i++)
            {
                double diffS = serviceTime[i] - meanServiceTime;
                sumSqService = sumSqService + (diffS * diffS);
            }
            double varService = sumSqService / (n - 1);
            double sdService = Math.Sqrt(varService);
            double cs = sdService / meanServiceTime;

            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("STEP 12: VARIANCE AND COEFFICIENT OF VARIATION");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("These values are needed by the M/G/1 and G/G/1 models.");
            Console.WriteLine();
            Console.WriteLine("Formula : Variance = Sum of (value - mean)^2 / (count - 1)");
            Console.WriteLine("Formula : C = Standard Deviation / Mean");
            Console.WriteLine();
            Console.WriteLine("{0,-34}{1}", "Inter-Arrival Variance", Math.Round(varArrival, 4));
            Console.WriteLine("{0,-34}{1}", "Inter-Arrival Std Deviation", Math.Round(sdArrival, 4));
            Console.WriteLine("{0,-34}{1}", "Ca (arrival variation)", Math.Round(ca, 4));
            Console.WriteLine();
            Console.WriteLine("{0,-34}{1}", "Service Time Variance", Math.Round(varService, 4));
            Console.WriteLine("{0,-34}{1}", "Service Time Std Deviation", Math.Round(sdService, 4));
            Console.WriteLine("{0,-34}{1}", "Cs (service variation)", Math.Round(cs, 4));
            Console.WriteLine();
            Console.WriteLine("Note: M/M/1 assumes Ca = 1 and Cs = 1. Our real data gives");
            Console.WriteLine("Ca = " + Math.Round(ca, 4) + " and Cs = " + Math.Round(cs, 4)
                              + ", so the service times are more regular");
            Console.WriteLine("than M/M/1 assumes. This is why the three models give different answers.");
            Console.WriteLine();

            // =============================================================
            // STEP 13: M/G/1 MODEL (Pollaczek-Khinchine formula)
            // =============================================================
            // M/G/1 means:
            //   M = arrivals are still Markovian (random / Poisson)
            //   G = service time follows a GENERAL distribution (any shape)
            //   1 = one server
            // This model keeps the random-arrival assumption but uses the REAL
            // variance of the service times instead of assuming it is exponential.

            double lqMG1 = ((lambda * lambda * varService) + (rho * rho)) / (2 * (1 - rho));
            double wqMG1 = lqMG1 / lambda;
            double wMG1 = wqMG1 + (1 / mu);
            double lMG1 = lambda * wMG1;

            Console.WriteLine("=====================================================================");
            Console.WriteLine("                 STEP 13: M/G/1 MODEL (General Service)              ");
            Console.WriteLine("=====================================================================");
            Console.WriteLine("M = random arrivals  |  G = general service time  |  1 = one server");
            Console.WriteLine("Uses the Pollaczek-Khinchine formula.");
            Console.WriteLine();
            Console.WriteLine("Formula : Lq = (Lambda^2 * Var(S) + Rho^2) / (2 * (1 - Rho))");
            Console.WriteLine("Calculation = ((" + Math.Round(lambda, 6) + "^2 * " + Math.Round(varService, 4)
                              + ") + " + Math.Round(rho * rho, 6) + ") / (2 * " + Math.Round(1 - rho, 6) + ")");
            Console.WriteLine("Lq = " + Math.Round(lqMG1, 4) + " patients");
            Console.WriteLine();
            Console.WriteLine("Formula : Wq = Lq / Lambda");
            Console.WriteLine("Wq = " + Math.Round(lqMG1, 4) + " / " + Math.Round(lambda, 6)
                              + " = " + Math.Round(wqMG1, 4) + " minutes");
            Console.WriteLine();
            Console.WriteLine("Formula : W = Wq + (1 / Mu)");
            Console.WriteLine("W  = " + Math.Round(wqMG1, 4) + " + " + Math.Round(1 / mu, 4)
                              + " = " + Math.Round(wMG1, 4) + " minutes");
            Console.WriteLine();
            Console.WriteLine("Formula : L = Lambda * W");
            Console.WriteLine("L  = " + Math.Round(lambda, 6) + " * " + Math.Round(wMG1, 4)
                              + " = " + Math.Round(lMG1, 4) + " patients");
            Console.WriteLine();

            // =============================================================
            // STEP 14: G/G/1 MODEL (Marchal approximation)
            // =============================================================
            // G/G/1 means:
            //   G = arrivals follow a GENERAL distribution
            //   G = service also follows a GENERAL distribution
            //   1 = one server
            // There is no exact formula for G/G/1, so we use the Marchal
            // approximation from the formula sheet. It uses the
            // variation of BOTH the arrivals (Ca) and the service times (Cs).

            double rho2GG1 = rho * rho;
            double ca2GG1 = ca * ca;
            double cs2GG1 = cs * cs;
            double lqGG1 = rho2GG1 * (1 + cs2GG1) * (ca2GG1 + rho2GG1 * cs2GG1)
                           / (2 * (1 - rho) * (1 + rho2GG1 * cs2GG1));
            double wqGG1 = lqGG1 / lambda;
            double wGG1 = wqGG1 + (1 / mu);
            double lGG1 = lambda * wGG1;

            Console.WriteLine("=====================================================================");
            Console.WriteLine("             STEP 14: G/G/1 MODEL (General Arrival + Service)         ");
            Console.WriteLine("=====================================================================");
            Console.WriteLine("G = general arrivals  |  G = general service  |  1 = one server");
            Console.WriteLine("Uses the Marchal approximation (no exact formula exists for G/G/1).");
            Console.WriteLine();
            Console.WriteLine("Formula : Lq = Rho^2 * (1 + Cs^2) * (Ca^2 + Rho^2 * Cs^2)");
            Console.WriteLine("               / (2 * (1 - Rho) * (1 + Rho^2 * Cs^2))");
            Console.WriteLine("Calculation = " + Math.Round(rho2GG1, 6) + " * (1 + "
                              + Math.Round(cs2GG1, 6) + ") * (" + Math.Round(ca2GG1, 6)
                              + " + " + Math.Round(rho2GG1, 6) + " * " + Math.Round(cs2GG1, 6)
                              + ") / (2 * (1 - " + Math.Round(rho, 6) + ") * (1 + "
                              + Math.Round(rho2GG1, 6) + " * " + Math.Round(cs2GG1, 6) + "))");
            Console.WriteLine("Lq = " + Math.Round(lqGG1, 4) + " patients");
            Console.WriteLine();
            Console.WriteLine("Formula : Wq = Lq / Lambda");
            Console.WriteLine("Wq = " + Math.Round(lqGG1, 4) + " / " + Math.Round(lambda, 6)
                              + " = " + Math.Round(wqGG1, 4) + " minutes");
            Console.WriteLine();
            Console.WriteLine("Formula : W = Wq + (1 / Mu)");
            Console.WriteLine("W  = " + Math.Round(wqGG1, 4) + " + " + Math.Round(1 / mu, 4)
                              + " = " + Math.Round(wGG1, 4) + " minutes");
            Console.WriteLine();
            Console.WriteLine("Formula : L = Lambda * W");
            Console.WriteLine("L  = " + Math.Round(lambda, 6) + " * " + Math.Round(wGG1, 4)
                              + " = " + Math.Round(lGG1, 4) + " patients");
            Console.WriteLine();

            // =============================================================
            // STEP 15: COMPARISON OF ALL THREE MODELS
            // =============================================================

            Console.WriteLine("=====================================================================");
            Console.WriteLine("            STEP 15: COMPARISON OF ALL THREE QUEUING MODELS           ");
            Console.WriteLine("=====================================================================");
            Console.WriteLine("All three models use the SAME dataset, the same Lambda, the same Mu");
            Console.WriteLine("and the same Rho. Only the assumptions about randomness change.");
            Console.WriteLine();
            Console.WriteLine("{0,-10}{1,-14}{2,-14}{3,-14}{4,-12}",
                              "Model", "Lq", "Wq (min)", "W (min)", "L");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("{0,-10}{1,-14}{2,-14}{3,-14}{4,-12}", "M/M/1",
                              Math.Round(lq, 4), Math.Round(wq, 4), Math.Round(w, 4), Math.Round(l, 4));
            Console.WriteLine("{0,-10}{1,-14}{2,-14}{3,-14}{4,-12}", "M/G/1",
                              Math.Round(lqMG1, 4), Math.Round(wqMG1, 4), Math.Round(wMG1, 4), Math.Round(lMG1, 4));
            Console.WriteLine("{0,-10}{1,-14}{2,-14}{3,-14}{4,-12}", "G/G/1",
                              Math.Round(lqGG1, 4), Math.Round(wqGG1, 4), Math.Round(wGG1, 4), Math.Round(lGG1, 4));
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine();
            Console.WriteLine("ASSUMPTIONS USED BY EACH MODEL");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("{0,-10}{1,-24}{2,-24}", "Model", "Arrival", "Service");
            Console.WriteLine("{0,-10}{1,-24}{2,-24}", "M/M/1", "Exponential (Ca=1)", "Exponential (Cs=1)");
            Console.WriteLine("{0,-10}{1,-24}{2,-24}", "M/G/1", "Exponential (Ca=1)",
                              "Real data (Cs=" + Math.Round(cs, 4) + ")");
            Console.WriteLine("{0,-10}{1,-24}{2,-24}", "G/G/1",
                              "Real data (Ca=" + Math.Round(ca, 4) + ")",
                              "Real data (Cs=" + Math.Round(cs, 4) + ")");
            Console.WriteLine();
            Console.WriteLine("WHY ARE THE ANSWERS DIFFERENT?");
            Console.WriteLine("M/M/1 assumes service times are fully random (Cs = 1). In our real");
            Console.WriteLine("data Cs is only " + Math.Round(cs, 4) + ", which means the doctor takes a fairly");
            Console.WriteLine("steady amount of time per patient. Less variation means a shorter");
            Console.WriteLine("queue, so M/M/1 gives the largest estimate and G/G/1 the smallest.");
            Console.WriteLine();
            Console.WriteLine("RULE: The more variation a queue has, the longer the waiting time.");
            Console.WriteLine();

            // =============================================================
            // STEP 16: FINAL SUMMARY - show all the results in one place
            // =============================================================

            Console.WriteLine("=====================================================================");
            Console.WriteLine("                        FINAL SUMMARY REPORT                         ");
            Console.WriteLine("=====================================================================");
            Console.WriteLine("{0,-42}{1}", "Total Patients (n)", n);
            Console.WriteLine("{0,-42}{1}", "Total Inter-Arrival Time", totalInterArrival + " min");
            Console.WriteLine("{0,-42}{1}", "Total Service Time", totalServiceTime + " min");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("{0,-42}{1}", "Mean Inter-Arrival Time", Math.Round(meanInterArrival, 4) + " min");
            Console.WriteLine("{0,-42}{1}", "Mean Service Time", Math.Round(meanServiceTime, 4) + " min");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("{0,-42}{1}", "Arrival Rate (Lambda)", Math.Round(lambda, 6) + " patients/min");
            Console.WriteLine("{0,-42}{1}", "Service Rate (Mu)", Math.Round(mu, 6) + " patients/min");
            Console.WriteLine("{0,-42}{1}", "Server Utilization (Rho)", Math.Round(rho, 4) + "  (" + Math.Round(rho * 100, 2) + " %)");
            Console.WriteLine("{0,-42}{1}", "Server Idle Time (1 - Rho)", Math.Round(idleTime, 4) + "  (" + Math.Round(idleTime * 100, 2) + " %)");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("{0,-42}{1}", "Avg Patients in Queue (Lq)", Math.Round(lq, 4) + " patients");
            Console.WriteLine("{0,-42}{1}", "Avg Patients in System (L)", Math.Round(l, 4) + " patients");
            Console.WriteLine("{0,-42}{1}", "Avg Waiting Time in Queue (Wq)", Math.Round(wq, 4) + " min");
            Console.WriteLine("{0,-42}{1}", "Avg Time in System (W)", Math.Round(w, 4) + " min");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("{0,-42}{1}", "Inter-Arrival Variance", Math.Round(varArrival, 4));
            Console.WriteLine("{0,-42}{1}", "Service Time Variance", Math.Round(varService, 4));
            Console.WriteLine("{0,-42}{1}", "Ca (arrival variation)", Math.Round(ca, 4));
            Console.WriteLine("{0,-42}{1}", "Cs (service variation)", Math.Round(cs, 4));
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("RESULTS OF ALL THREE SINGLE-SERVER MODELS");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("{0,-10}{1,-14}{2,-14}{3,-14}{4,-12}",
                              "Model", "Lq", "Wq (min)", "W (min)", "L");
            Console.WriteLine("{0,-10}{1,-14}{2,-14}{3,-14}{4,-12}", "M/M/1",
                              Math.Round(lq, 4), Math.Round(wq, 4), Math.Round(w, 4), Math.Round(l, 4));
            Console.WriteLine("{0,-10}{1,-14}{2,-14}{3,-14}{4,-12}", "M/G/1",
                              Math.Round(lqMG1, 4), Math.Round(wqMG1, 4), Math.Round(wMG1, 4), Math.Round(lMG1, 4));
            Console.WriteLine("{0,-10}{1,-14}{2,-14}{3,-14}{4,-12}", "G/G/1",
                              Math.Round(lqGG1, 4), Math.Round(wqGG1, 4), Math.Round(wGG1, 4), Math.Round(lGG1, 4));
            Console.WriteLine("=====================================================================");
            Console.WriteLine();

            // =============================================================
            // STEP 17: ACTUAL (observed) vs THEORETICAL (model) comparison
            // =============================================================
            // The dataset gives us the REAL waiting time of each patient.
            // The M/M/1 formula gives us a THEORETICAL long-run average.
            // These two numbers are usually different, and this section
            // explains why that happens.

            Console.WriteLine("=====================================================================");
            Console.WriteLine("           ACTUAL (OBSERVED) vs THEORETICAL (MODEL) RESULTS           ");
            Console.WriteLine("=====================================================================");
            Console.WriteLine("{0,-26}{1,-14}{2,-13}{3,-13}{4,-13}",
                              "Measure", "Actual", "M/M/1", "M/G/1", "G/G/1");
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("{0,-26}{1,-14}{2,-13}{3,-13}{4,-13}", "Avg wait in queue (min)",
                              Math.Round(avgActualWait, 2), Math.Round(wq, 2),
                              Math.Round(wqMG1, 2), Math.Round(wqGG1, 2));
            Console.WriteLine("{0,-26}{1,-14}{2,-13}{3,-13}{4,-13}", "Avg patients in queue",
                              "-", Math.Round(lq, 2), Math.Round(lqMG1, 2), Math.Round(lqGG1, 2));
            Console.WriteLine("{0,-26}{1,-14}{2,-13}{3,-13}{4,-13}", "Avg time in system (min)",
                              "-", Math.Round(w, 2), Math.Round(wMG1, 2), Math.Round(wGG1, 2));
            Console.WriteLine("---------------------------------------------------------------------");
            Console.WriteLine("{0,-26}{1}", "Patients who had to wait", waitedCount + " of " + n);
            Console.WriteLine("{0,-26}{1}", "Longest single wait", maxWait + " min");
            Console.WriteLine("{0,-26}{1}", "Already queued at 08:00", earlyCount + " patients");
            Console.WriteLine("=====================================================================");
            Console.WriteLine();
            Console.WriteLine("WHICH MODEL IS CLOSEST TO REALITY?");
            Console.WriteLine("The actual average wait was " + Math.Round(avgActualWait, 2) + " minutes.");
            Console.WriteLine("M/M/1 predicts " + Math.Round(wq, 2) + ", M/G/1 predicts " + Math.Round(wqMG1, 2)
                              + " and G/G/1 predicts " + Math.Round(wqGG1, 2) + " minutes.");
            Console.WriteLine();
            Console.WriteLine("M/M/1 is closest here, but NOT because it is the best model. All");
            Console.WriteLine("three formulas assume the clinic starts EMPTY, and ours did not -");
            Console.WriteLine(earlyCount + " people were already queued at " + opdOpenTime + ". That backlog pushes the");
            Console.WriteLine("real wait up, and M/M/1 happens to overestimate by a similar amount.");
            Console.WriteLine("G/G/1 is still the most realistic model of the three, because it is");
            Console.WriteLine("the only one that uses the real variation of BOTH arrivals and service.");
            Console.WriteLine();
            Console.WriteLine("WHY ARE BOTH NUMBERS SO CLOSE AND SO HIGH?");
            Console.WriteLine("Actual wait = " + Math.Round(avgActualWait, 2) + " min,  Theoretical Wq = "
                              + Math.Round(wq, 2) + " min.");
            Console.WriteLine("Both are around one hour, which matches real Pakistani govt clinics.");
            Console.WriteLine();
            Console.WriteLine("Two things push the waiting time up:");
            Console.WriteLine();
            Console.WriteLine("1. THE STARTING QUEUE. " + earlyCount + " patients were already standing in line");
            Console.WriteLine("   before the doctor arrived at " + opdOpenTime + ". Token 1 reached the clinic at "
                              + arrivalTime[0]);
            Console.WriteLine("   and still waited " + waitTime[0] + " minutes. The basic M/M/1 formula assumes");
            Console.WriteLine("   the system starts EMPTY, so it does not model that backlog at all.");
            Console.WriteLine();
            Console.WriteLine("2. HIGH UTILIZATION. Rho is " + Math.Round(rho * 100, 2) + "%, so the doctor is almost");
            Console.WriteLine("   always busy. In queuing theory the waiting time rises very fast as");
            Console.WriteLine("   Rho gets close to 1, which is why Wq reaches about one hour here.");
            Console.WriteLine();
            Console.WriteLine("This is exactly why patients at a Pakistani government clinic reach the");
            Console.WriteLine("gate before 7 AM and still get seen only after one to two hours.");
            Console.WriteLine();

            // A short conclusion so the report looks complete
            Console.WriteLine("=====================================================================");
            Console.WriteLine("CONCLUSION:");
            Console.WriteLine("The system is STABLE because Rho < 1.");
            Console.WriteLine("The server stays busy " + Math.Round(rho * 100, 2) + "% of the time and "
                              + "remains idle (free) " + Math.Round(idleTime * 100, 2) + "% of the time.");
            Console.WriteLine(earlyCount + " patients were already in the queue before the OPD opened at "
                              + opdOpenTime + ".");
            Console.WriteLine("All " + waitedCount + " out of " + n + " patients had to wait. The average actual");
            Console.WriteLine("wait was " + Math.Round(avgActualWait, 2) + " minutes and the longest was "
                              + maxWait + " minutes.");
            Console.WriteLine("According to the M/M/1 model the long-run average wait is "
                              + Math.Round(wq, 2) + " minutes");
            Console.WriteLine("and the total time in the system is " + Math.Round(w, 2) + " minutes.");
            Console.WriteLine("Because Rho is very high (" + Math.Round(rho * 100, 2) + "%), the doctor works");
            Console.WriteLine("almost at full capacity and the queue never really clears.");
            Console.WriteLine();
            Console.WriteLine("The token counter closes at " + tokenCloseTime + ", which is the only reason");
            Console.WriteLine("the queue ends at all. Without that cut-off the line would keep growing.");
            Console.WriteLine("To reduce waiting the clinic needs more doctors (M/M/c model) or a");
            Console.WriteLine("proper appointment system instead of a first-come-first-serve token line.");
            Console.WriteLine();
            Console.WriteLine("THREE-MODEL CONCLUSION:");
            Console.WriteLine("M/M/1 gives Wq = " + Math.Round(wq, 2) + " min, M/G/1 gives " + Math.Round(wqMG1, 2)
                              + " min and G/G/1 gives " + Math.Round(wqGG1, 2) + " min.");
            Console.WriteLine("The estimate drops each time because the model uses more of the real");
            Console.WriteLine("data instead of assuming everything is perfectly random. Since our");
            Console.WriteLine("service times are quite steady (Cs = " + Math.Round(cs, 4) + "), M/M/1 clearly");
            Console.WriteLine("overestimates the queue, and G/G/1 gives the most realistic picture.");
            Console.WriteLine("=====================================================================");

            // Keep the console window open so the output stays visible
            Console.WriteLine();
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}
