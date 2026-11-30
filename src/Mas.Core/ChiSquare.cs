using MathNet.Numerics.Statistics;

namespace Mas.Core;

public record ChiRow(string Class, int Observed, double Expected, double Contribution);
public record ChiResult(ChiRow[] Rows, double Statistic, int Df, double Critical, double PValue,
    bool AcceptH0, bool LowExpected);

// Chi-square goodness of fit: chi2 = sum (O - E)^2 / E,  df = k - p - 1
public static class ChiSquare
{
    // U(a,b) with GIVEN parameters, so p = 0. Equal-width classes [from, to); the last is closed.
    public static ChiResult Uniform(double[] data, double a, double b, int classes, double alpha = 0.05)
    {
        if (data.Length == 0 || classes < 2 || classes > 100 || !(b > a)) throw new ArgumentException("Need data, 2 or more classes, and b above a.");
        if (data.Any(x => !(x >= a && x <= b))) throw new ArgumentException("Some values are outside the uniform range.");
        double width = Formulas.ClassWidth(a, b, classes);
        var rows = new List<(string, int, double)>();
        for (int i = 0; i < classes; i++)
        {
            double from = a + i * width, to = a + (i + 1) * width;
            bool last = i == classes - 1;
            int o = data.Count(x => x >= from && (x < to || last));
            rows.Add(($"{from:0.##} - {to:0.##}", o, Formulas.UniformExpected(data.Length, classes)));
        }
        return Finish(rows, 0, alpha);
    }

    // Exponential with the mean ESTIMATED from the data, so p = 1.
    // upper = class upper limits, e.g. 4, 9, 15. Classes are (from, to]; the last is open.
    public static ChiResult Exponential(double[] data, double[] upper, double alpha = 0.05)
    {
        if (data.Length == 0 || data.Any(x => !(x >= 0))) throw new ArgumentException("Data must be non-negative.");
        double mean = data.Average();
        if (!(mean > 0)) throw new ArgumentException("The mean must be above 0.");
        var rows = new List<(string, int, double)>();
        double from = 0;
        foreach (double to in upper.Append(double.PositiveInfinity))
        {
            if (!(to > from)) throw new ArgumentException("Class limits must increase.");
            bool last = double.IsInfinity(to), first = from == 0;
            int o = data.Count(x => (x > from || first) && x <= to);
            double p = (last ? 1 : Formulas.ExponentialCdf(mean, to)) - Formulas.ExponentialCdf(mean, from);
            rows.Add((last ? $"> {from:0.##}" : $"{from:0.##} - {to:0.##}", o, Formulas.Expected(p, data.Length)));
            from = to;
        }
        return Finish(rows, 1, alpha);
    }

    // Normal with mean and sd ESTIMATED from the data, so p = 2.
    // Equal-width classes from min to max; the first and last are open.
    public static ChiResult Normal(double[] data, int classes, double alpha = 0.05)
    {
        if (data.Length < 2 || classes < 4 || classes > 100) throw new ArgumentException("Normal needs data and 4 to 100 classes.");
        if (data.Any(x => !(Math.Abs(x) <= 1e9))) throw new ArgumentException("Some values are not valid numbers.");
        double mean = data.Mean(), sd = data.StandardDeviation(), min = data.Min();
        double width = Formulas.ClassWidth(min, data.Max(), classes);
        if (!(width > 1e-9) || !(sd > 1e-9)) throw new ArgumentException("All values are the same, so there is no distribution to test.");
        var rows = new List<(string, int, double)>();
        for (int i = 0; i < classes; i++)
        {
            double from = min + i * width, to = min + (i + 1) * width;
            bool first = i == 0, last = i == classes - 1;
            int o = data.Count(x => (first || x >= from) && (last || x < to));
            double p = (last ? 1 : Formulas.NormalCdf(mean, sd, to)) - (first ? 0 : Formulas.NormalCdf(mean, sd, from));
            rows.Add((first ? $"< {to:0.##}" : last ? $">= {from:0.##}" : $"{from:0.##} - {to:0.##}", o, Formulas.Expected(p, data.Length)));
        }
        return Finish(rows, 2, alpha);
    }

    // Poisson counts 0, 1, 2 ... with the last class open. Mean ESTIMATED, so p = 1.
    public static ChiResult Poisson(int[] counts, int lastClass, double alpha = 0.05)
    {
        if (counts.Length == 0 || lastClass > 100 || counts.Any(x => x < 0)) throw new ArgumentException("Counts must be non-negative.");
        double mean = counts.Average(), used = 0;
        if (!(mean > 0)) throw new ArgumentException("The mean count must be above 0.");
        var rows = new List<(string, int, double)>();
        for (int k = 0; k <= lastClass; k++)
        {
            bool last = k == lastClass;
            double p = last ? 1 - used : Formulas.PoissonPmf(mean, k);
            used += p;
            rows.Add((last ? $"{k}+" : $"{k}", counts.Count(x => last ? x >= k : x == k), Formulas.Expected(p, counts.Length)));
        }
        return Finish(rows, 1, alpha);
    }

    static ChiResult Finish(List<(string Name, int O, double E)> classes, int p, double alpha)
    {
        if (!(alpha > 0 && alpha < 1)) throw new ArgumentException("Alpha must be between 0 and 1.");
        int df = Formulas.DegreesOfFreedom(classes.Count, p);
        if (df < 1) throw new ArgumentException("Not enough classes: degrees of freedom must be at least 1.");
        var rows = classes.Select(x => new ChiRow(x.Name, x.O, x.E, Formulas.ChiContribution(x.O, x.E))).ToArray();
        double stat = rows.Sum(r => r.Contribution);
        double critical = Formulas.ChiCritical(df, alpha);
        return new(rows, stat, df, critical, Formulas.ChiPValue(df, stat), stat < critical, rows.Any(r => r.Expected < 5));
    }
}
