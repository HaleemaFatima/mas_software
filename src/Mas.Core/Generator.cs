// Makes random arrival and service times from LCG numbers, and runs simulation replications for Compare.
namespace Mas.Core;

// Mean/Cv remain for older saved requests; new requests use native distribution parameters.
public record TimeSetting(string Kind, double Mean = 0, double Cv = 0,
    double? Rate = null, double? Min = null, double? Max = null, double? Sd = null, double? Constant = null);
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
        var arrivalDistribution = DurationDistribution.From(arrival);
        var serviceDistribution = DurationDistribution.From(service);
        var rows = new DrawRow[n];
        double clock = 0;
        for (int i = 0; i < n; i++)
        {
            var (_, xa, ra) = arrivalLcg.Next();
            var (_, xs, rs) = serviceLcg.Next();
            double gap = arrivalDistribution.Sample(ra);
            clock += gap;
            rows[i] = new(i + 1, xa, ra, gap, clock, xs, rs, serviceDistribution.Sample(rs));
        }
        return rows;
    }

    // Built-in RNG streams remain independent of LCG and of priority assignment.
    public static DrawRow[] GenerateRandom(int n, TimeSetting arrival, TimeSetting service, Random arrivalRng, Random serviceRng)
    {
        if (n < 1 || n > MaxCustomers) throw new ArgumentException($"Customers must be between 1 and {MaxCustomers}.");
        var arrivalDistribution = DurationDistribution.From(arrival);
        var serviceDistribution = DurationDistribution.From(service);
        var rows = new DrawRow[n];
        double clock = 0;
        for (int i = 0; i < n; i++)
        {
            double ra = arrivalRng.NextDouble(), rs = serviceRng.NextDouble();
            double gap = arrivalDistribution.Sample(ra);
            clock += gap;
            rows[i] = new(i + 1, -1, ra, gap, clock, -1, rs, serviceDistribution.Sample(rs));
        }
        return rows;
    }

    public static PriorityDraw[] RandomPriorities(int n, int levels, Random rng)
    {
        if (levels < 2 || levels > 10) throw new ArgumentException("Priority levels must be between 2 and 10.");
        if (n < 1 || n > MaxCustomers) throw new ArgumentException($"Customers must be between 1 and {MaxCustomers}.");
        return Enumerable.Range(1, n).Select(i =>
        {
            double r = rng.NextDouble();
            return new PriorityDraw(i, -1, r, Formulas.PriorityFromR(r, levels));
        }).ToArray();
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

    // Retained for the response contract; invalid negative Normal durations raise an error.
    public static int ZeroTimes(DrawRow[] d, string arrivalKind, string serviceKind) => 0;

    // True when the LCG returned to a number it already gave (cycle shorter than the run)
    public static bool Repeats(DrawRow[] d) =>
        d.Select(x => x.XArrival).Distinct().Count() < d.Length || d.Select(x => x.XService).Distinct().Count() < d.Length;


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
