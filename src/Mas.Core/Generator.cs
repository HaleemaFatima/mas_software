// Makes random arrival and service times from LCG numbers, and runs simulation replications for Compare.
namespace Mas.Core;

// Kind is "poisson" (exponential times), "uniform" or "normal". Cv is not used by poisson.
public record TimeSetting(string Kind, double Mean, double Cv);
public record LcgSetting(long Seed, long A = 16807, long C = 0, long M = 2147483647);
// Priority is optional: Levels = number of priority levels, Lcg = its own random stream
public record PrioritySetting(int Levels, LcgSetting Lcg);
public record PriorityDraw(int Customer, long X, double R, int Priority);
public record DrawRow(int Customer, long XArrival, double RArrival, double Gap, double Arrival, long XService, double RService, double Service);

// Replications uses the same streams continued, so each run gets fresh numbers
public record Comparison(string Measure, double Formula, double Simulation, double HalfWidth, double DifferencePercent);

// Turns LCG random numbers into arrival and service times
public static class Generator
{
    public const int MaxCustomers = 5000;

    public static DrawRow[] Generate(int n, TimeSetting arrival, TimeSetting service, Lcg arrivalLcg, Lcg serviceLcg)
    {
        if (n < 1 || n > MaxCustomers) throw new ArgumentException($"Customers must be between 1 and {MaxCustomers}.");
        var rows = new DrawRow[n];
        double clock = 0;
        for (int i = 0; i < n; i++)
        {
            var (_, xa, ra) = arrivalLcg.Next();
            var (_, xs, rs) = serviceLcg.Next();
            double gap = Time(arrival, ra);
            clock += gap;
            rows[i] = new(i + 1, xa, ra, gap, clock, xs, rs, Time(service, rs));
        }
        return rows;
    }

    // One priority per customer: R from its own LCG, then 1 + floor(R x levels)
    public static PriorityDraw[] Priorities(int n, PrioritySetting p)
    {
        if (p.Levels < 2 || p.Levels > 10) throw new ArgumentException("Priority levels must be between 2 and 10.");
        if (n < 1 || n > MaxCustomers) throw new ArgumentException($"Customers must be between 1 and {MaxCustomers}.");
        var lcg = new Lcg(p.Lcg.Seed, p.Lcg.A, p.Lcg.C, p.Lcg.M);
        var draws = new PriorityDraw[n];
        for (int i = 0; i < n; i++)
        {
            var (_, x, r) = lcg.Next();
            draws[i] = new(i + 1, x, r, Formulas.PriorityFromR(r, p.Levels));
        }
        return draws;
    }

    // How many normal times were below 0 and became 0
    public static int ZeroTimes(DrawRow[] d, string arrivalKind, string serviceKind) =>
        (arrivalKind == "normal" ? d.Count(x => x.Gap == 0) : 0) + (serviceKind == "normal" ? d.Count(x => x.Service == 0) : 0);

    // True when the LCG returned to a number it already gave (cycle shorter than the run)
    public static bool Repeats(DrawRow[] d) =>
        d.Select(x => x.XArrival).Distinct().Count() < d.Length || d.Select(x => x.XService).Distinct().Count() < d.Length;

    static double Time(TimeSetting t, double r)
    {
        if (!(t.Mean >= 1e-6 && t.Mean <= 1e6)) throw new ArgumentException("Mean times must be between 0.000001 and 1,000,000.");
        if (!(t.Cv >= 0 && t.Cv <= 100)) throw new ArgumentException("Ca and Cs must be between 0 and 100.");
        switch (t.Kind)
        {
            case "poisson": return Formulas.ExponentialTime(t.Mean, r);
            case "normal": return Formulas.NormalTime(t.Mean, t.Cv, r);
            case "uniform":
                double half = Formulas.UniformHalfWidth(t.Mean, t.Cv);
                if (half > t.Mean) throw new ArgumentException("Uniform needs C of 0.577 or less, otherwise times would be negative.");
                return Formulas.UniformTime(t.Mean - half, t.Mean + half, r);
            default: throw new ArgumentException($"Unknown time type: {t.Kind}");
        }
    }

    // Runs the simulation several times and compares the averages with the formula
    public static Comparison[] Compare(QueuingResult formula, int runs, int n, TimeSetting arrival, TimeSetting service, LcgSetting la, LcgSetting ls)
    {
        if (runs < 2 || runs > 30) throw new ArgumentException("Replications must be between 2 and 30.");
        var a = new Lcg(la.Seed, la.A, la.C, la.M);
        var s = new Lcg(ls.Seed, ls.A, ls.C, ls.M);
        var results = new List<SimulationResult>();
        for (int i = 0; i < runs; i++)
        {
            var d = Generate(n, arrival, service, a, s);
            results.Add(Simulation.Run(d.Select(x => x.Arrival).ToArray(), d.Select(x => x.Service).ToArray(), formula.Servers));
        }
        Comparison Row(string name, double f, Func<SimulationResult, double> pick)
        {
            double[] x = results.Select(pick).ToArray();
            double mean = x.Average();
            return new(name, f, mean, Formulas.ConfidenceHalfWidth(x), Formulas.PercentDifference(mean, f));
        }
        return new[]
        {
            Row("Rho", formula.Rho, r => r.Rho), Row("Lq", formula.Lq, r => r.Lq), Row("Wq", formula.Wq, r => r.Wq),
            Row("W", formula.W, r => r.W), Row("L", formula.L, r => r.L),
        };
    }
}
