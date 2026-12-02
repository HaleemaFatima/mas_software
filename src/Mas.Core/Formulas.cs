using MathNet.Numerics.Distributions;
using MathNet.Numerics.Statistics;
using System.Numerics;

namespace Mas.Core;

// ALL formulas of the project are in this file. Other files only call them.
// To change a queuing formula, change the code AND its Text... and Work... lines (shown in the app).
// Symbols: lambda = arrival rate, mu = service rate of one server, c = servers,
//          ca, cs = standard deviation / mean of inter-arrival and service times.
public static class Formulas
{
    // Shows a number with 6 decimals in the working
    static string N(double x) => x.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);

    // ===== 1. Common to all queuing models =====

    // Lambda = 1 / mean inter-arrival time,  Mu = 1 / mean service time
    public static double Rate(double mean) => 1 / mean;

    // Rho = Lambda / (c Mu)
    public const string TextRho = "Rho = Lambda / (c Mu)";
    public static double Rho(double lambda, double mu, int c) => lambda / (c * mu);

    // Lambda = Rho c Mu   (used for the load graph)
    public static double LambdaFromRho(double rho, double mu, int c) => rho * c * mu;

    // Wq = Lq / Lambda
    public const string TextWq = "Wq = Lq / Lambda";
    public static double Wq(double lq, double lambda) => lq / lambda;

    // W = Wq + 1 / Mu
    public const string TextW = "W = Wq + 1 / Mu";
    public static double W(double wq, double mu) => wq + 1 / mu;

    // L = Lambda W   (Little's Law)
    public const string TextL = "L = Lambda W";
    public static double L(double lambda, double w) => lambda * w;

    // Idle = 1 - Rho
    public const string TextIdle = "Idle = 1 - Rho";
    public static double Idle(double rho) => 1 - rho;

    // C = standard deviation / mean
    public static double CoefficientOfVariation(double sd, double mean) => sd / mean;

    // ===== 2. Single server =====

    // M/M/1:  Lq = Rho^2 / (1 - Rho)
    public const string TextMM1 = "Lq = Rho^2 / (1 - Rho)";
    public static string WorkMM1(double rho) => $"{N(rho)}^2 / (1 - {N(rho)})";
    public static double LqMM1(double rho) => rho * rho / (1 - rho);

    // Var(S) = (Cs / Mu)^2
    public static double ServiceVariance(double cs, double mu) => Math.Pow(cs / mu, 2);

    // M/G/1 (Pollaczek-Khinchine):  Lq = (Lambda^2 Var(S) + Rho^2) / (2 (1 - Rho))
    public const string TextMG1 = "Lq = (Lambda^2 Var(S) + Rho^2) / (2 (1 - Rho))";
    public static string WorkMG1(double lambda, double varS, double rho) =>
        $"({N(lambda)}^2 x {N(varS)} + {N(rho)}^2) / (2 (1 - {N(rho)}))";
    public static double LqMG1(double lambda, double varS, double rho) =>
        (lambda * lambda * varS + rho * rho) / (2 * (1 - rho));

    // G/G/1 (Marchal):  Lq = Rho^2 (1 + Cs^2)(Ca^2 + Rho^2 Cs^2) / (2 (1 - Rho)(1 + Rho^2 Cs^2))
    public const string TextGG1 = "Lq = Rho^2 (1+Cs^2)(Ca^2+Rho^2 Cs^2) / (2 (1-Rho)(1+Rho^2 Cs^2))   [Marchal]";
    public static string WorkGG1(double rho, double ca, double cs) =>
        $"{N(rho)}^2 (1 + {N(cs)}^2)({N(ca)}^2 + {N(rho)}^2 x {N(cs)}^2) / (2 (1 - {N(rho)})(1 + {N(rho)}^2 x {N(cs)}^2))";
    public static double LqGG1(double rho, double ca, double cs)
    {
        double r2 = rho * rho, ca2 = ca * ca, cs2 = cs * cs;
        return r2 * (1 + cs2) * (ca2 + r2 * cs2) / (2 * (1 - rho) * (1 + r2 * cs2));
    }

    // ===== 3. Multi server =====

    // a^n / n!   (built term by term so large n does not overflow)
    public static double PowerOverFactorial(double a, int n)
    {
        double t = 1;
        for (int k = 1; k <= n; k++) t *= a / k;
        return t;
    }

    // P0 = 1 / [ sum (c Rho)^m / m! for m = 0..c-1  +  (c Rho)^c / (c! (1 - Rho)) ]
    public static double P0(double rho, int c)
    {
        double a = c * rho, sum = 0;
        for (int m = 0; m < c; m++) sum += PowerOverFactorial(a, m);
        return 1 / (sum + PowerOverFactorial(a, c) / (1 - rho));
    }

    // M/M/c:  Lq = P0 (Lambda/Mu)^c Rho / (c! (1 - Rho)^2)
    public const string TextMMc = "Lq = P0 (Lambda/Mu)^c Rho / (c! (1 - Rho)^2)";
    public static string WorkMMc(double rho, int c) => $"{N(P0(rho, c))} x {N(c * rho)}^{c} x {N(rho)} / ({c}! (1 - {N(rho)})^2)";
    public static double LqMMc(double rho, int c) =>
        P0(rho, c) * PowerOverFactorial(c * rho, c) * rho / Math.Pow(1 - rho, 2);

    // M/G/c and G/G/c:  Lq = Lq(M/M/c) (Ca^2 + Cs^2) / 2     (M/G/c uses Ca = 1)
    public const string TextGGc = "Lq = Lq(M/M/c) (Ca^2 + Cs^2) / 2";
    public static string WorkGGc(double lqMMc, double ca, double cs) => $"{N(lqMMc)} x ({N(ca)}^2 + {N(cs)}^2) / 2";
    public static double LqGGc(double lqMMc, double ca, double cs) => lqMMc * (ca * ca + cs * cs) / 2;

    // ===== 4. Chi-square goodness of fit =====

    // Uniform: class width = (b - a) / k,  expected = n / k
    public static double ClassWidth(double a, double b, int k) => (b - a) / k;
    public static double UniformExpected(int n, int k) => (double)n / k;

    // Expected = probability x n
    public static double Expected(double probability, int n) => probability * n;

    // One class:  (O - E)^2 / E
    public static double ChiContribution(double o, double e) => Math.Pow(o - e, 2) / e;

    // df = k - p - 1   (k classes, p estimated parameters)
    public static int DegreesOfFreedom(int k, int p) => k - p - 1;

    // Table value and p-value (Math.NET library)
    public static double ChiCritical(int df, double alpha) => ChiSquared.InvCDF(df, 1 - alpha);
    public static double ChiPValue(int df, double statistic) => 1 - ChiSquared.CDF(df, statistic);

    // Exponential:  F(x) = 1 - e^(-x / mean)
    public static double ExponentialCdf(double mean, double x) => 1 - Math.Exp(-x / mean);

    // Normal:  F(x) = area below x (Math.NET library)
    public static double NormalCdf(double mean, double sd, double x) => Normal.CDF(mean, sd, x);

    // Poisson:  P(k) = e^(-mean) mean^k / k!
    public static double PoissonPmf(double mean, int k) => Math.Exp(-mean) * PowerOverFactorial(mean, k);

    // ===== 5. Random numbers =====

    // LCG:  X(n+1) = (a X + c) mod m
    public static long LcgNext(long a, long x, long c, long m) => (long)((new BigInteger(a) * x + c) % m);

    // R = X / m
    public static double LcgR(long x, long m) => (double)x / m;

    // Poisson process (M): the time between events is exponential
    // Exponential time:  -mean ln(1 - R)
    public static double ExponentialTime(double mean, double r) => -mean * Math.Log(Math.Max(1 - r, 1e-12));

    // Uniform time:  a + (b - a) R
    public static double UniformTime(double a, double b, double r) => a + (b - a) * r;

    // Uniform with this mean and CV:  half width = sqrt(3) CV mean
    public static double UniformHalfWidth(double mean, double cv) => Math.Sqrt(3) * cv * mean;

    // Normal time:  mean + sd Z,  sd = CV mean.  Z comes from R (Math.NET library).
    // A time cannot be negative, so values below 0 become 0.
    public static double NormalTime(double mean, double cv, double r)
    {
        double z = Normal.InvCDF(0, 1, Math.Clamp(r, 1e-12, 1 - 1e-12));
        return Math.Max(0, mean + cv * mean * z);
    }

    // Priority from R:  1 + floor(R x levels)   (1 = highest priority)
    public static int PriorityFromR(double r, int levels) => Math.Min(levels, 1 + (int)(r * levels));

    // ===== 6. Simulation =====

    // Wait = service start - arrival
    public static double Wait(double start, double arrival) => start - arrival;

    // Time in system = service end - arrival
    public static double InSystem(double end, double arrival) => end - arrival;

    // Server utilisation = busy time / available time
    public static double Utilisation(double busy, double available) => available > 0 ? busy / available : 0;

    // 95% confidence half width = t(0.975, n-1) s / sqrt(n)
    public static double ConfidenceHalfWidth(double[] x) =>
        StudentT.InvCDF(0, 1, x.Length - 1, 0.975) * x.StandardDeviation() / Math.Sqrt(x.Length);

    // Difference % = (simulation - formula) / formula x 100
    public static double PercentDifference(double simulation, double formula) =>
        formula == 0 ? 0 : (simulation - formula) / formula * 100;

    // Average number (Lq or L) = total customer time / observed time
    public static double TimeAverage(double total, double duration) => duration > 0 ? total / duration : 0;
}
