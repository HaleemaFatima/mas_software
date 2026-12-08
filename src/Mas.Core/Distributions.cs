using MathNet.Numerics.Distributions;

namespace Mas.Core;

public record DistributionStats(double Mean, double Variance, double StandardDeviation,
    double Cv, double CvSquared, double Rate);
public record CdfRow(string Interval, double Probability, double Cumulative,
    double RandomLower, double RandomUpper);
public record DistributionPoint(double X, double Density, double Cumulative);
public record DistributionView(string Kind, bool Discrete, DistributionStats Statistics,
    CdfRow[] Rows, DistributionPoint[] Points);

// One authoritative definition for sampling, moments, PDF and CDF.
public sealed class DurationDistribution
{
    readonly string kind;
    readonly double a, b;
    public DistributionStats Statistics { get; }
    public string Kind => kind;

    DurationDistribution(string kind, double a, double b)
    {
        this.kind = kind;
        this.a = a;
        this.b = b;
        if (kind == "normal") Statistics = BuildStats(a, b * b);
        else
        {
            (double mean, double variance) = kind switch
            {
                "uniform" => ((a + b) / 2, (b - a) * (b - a) / 12),
                "exponential" => (1 / a, 1 / (a * a)),
                "deterministic" => (a, 0),
                _ => throw new ArgumentException("Unknown distribution."),
            };
            Statistics = BuildStats(mean, variance);
        }
    }

    static DistributionStats BuildStats(double mean, double variance)
    {
        double sd = Math.Sqrt(variance), cv = sd / mean;
        return new(mean, variance, sd, cv, cv * cv, 1 / mean);
    }

    public static DurationDistribution From(TimeSetting setting)
    {
        string kind = setting.Kind == "poisson" ? "exponential" : setting.Kind;
        double a, b = 0;
        switch (kind)
        {
            case "uniform":
                a = setting.Min ?? (setting.Mean - Formulas.UniformHalfWidth(setting.Mean, setting.Cv));
                b = setting.Max ?? (setting.Mean + Formulas.UniformHalfWidth(setting.Mean, setting.Cv));
                if (!double.IsFinite(a) || !double.IsFinite(b) || a < 0 || b <= a || b > 1e6)
                    throw new ArgumentException("Uniform needs 0 <= minimum < maximum <= 1,000,000.");
                break;
            case "normal":
                a = setting.Mean;
                b = setting.Sd ?? setting.Cv * setting.Mean;
                if (!double.IsFinite(a) || !double.IsFinite(b) || a <= 0 || b <= 0 || a > 1e6 || b > 1e6)
                    throw new ArgumentException("Normal needs a positive mean and standard deviation.");
                break;
            case "exponential":
                a = setting.Rate ?? (1 / setting.Mean);
                if (!double.IsFinite(a) || a <= 0 || a > 1e6 || 1 / a > 1e6)
                    throw new ArgumentException("Exponential rate must be positive and give a mean <= 1,000,000.");
                break;
            case "deterministic":
                a = setting.Constant ?? setting.Mean;
                if (!double.IsFinite(a) || a <= 0 || a > 1e6)
                    throw new ArgumentException("Constant duration must be between 0 and 1,000,000.");
                break;
            default: throw new ArgumentException($"Unknown time type: {setting.Kind}");
        }
        return new(kind, a, b);
    }

    public double Sample(double u)
    {
        if (!double.IsFinite(u) || u < 0 || u >= 1) throw new ArgumentException("Random number must be in [0, 1).");
        return kind switch
        {
            "uniform" => a + (b - a) * u,
            "exponential" => -Math.Log(1 - u) / a,
            "normal" => ValidNormalSample(Normal.InvCDF(a, b, Math.Clamp(u, double.Epsilon, 1 - 1e-15))),
            "deterministic" => a,
            _ => throw new InvalidOperationException(),
        };
    }

    static double ValidNormalSample(double duration) => duration < 0
        ? throw new ArgumentException("The selected Normal distribution parameters produced a negative duration. Adjust the mean or standard deviation.")
        : duration;

    public double Cdf(double x)
    {
        if (x < 0 && kind != "normal") return 0;
        return kind switch
        {
            "uniform" => Math.Clamp((x - a) / (b - a), 0, 1),
            "exponential" => 1 - Math.Exp(-a * x),
            "normal" => Normal.CDF(a, b, x),
            "deterministic" => x < a ? 0 : 1,
            _ => throw new InvalidOperationException(),
        };
    }

    public double Density(double x)
    {
        if (x < 0 && kind != "normal") return 0;
        return kind switch
        {
            "uniform" => x >= a && x <= b ? 1 / (b - a) : 0,
            "exponential" => a * Math.Exp(-a * x),
            "normal" => Normal.PDF(a, b, x),
            "deterministic" => 0,
            _ => throw new InvalidOperationException(),
        };
    }

    public double Quantile(double u)
    {
        if (!(u >= 0 && u < 1)) throw new ArgumentException("Quantile probability must be in [0, 1).");
        return kind switch
        {
            "uniform" => a + (b - a) * u,
            "exponential" => -Math.Log(1 - u) / a,
            "normal" => Normal.InvCDF(a, b, Math.Clamp(u, double.Epsilon, 1 - 1e-15)),
            "deterministic" => a,
            _ => throw new InvalidOperationException(),
        };
    }

    public DistributionView View(int intervals = 10, double? width = null, int precision = 4)
    {
        if (intervals < 1 || intervals > 100 || precision < 0 || precision > 10 ||
            (width.HasValue && (!double.IsFinite(width.Value) || width <= 0)))
            throw new ArgumentException("Use 1 to 100 intervals, positive width, and 0 to 10 decimal places.");
        if (kind == "deterministic")
            return new(kind, true, Statistics, [new(a.ToString("G17"), 1, 1, 0, 1)],
                [new(Math.Max(0, a * 0.9), 0, 0), new(a, 1, 1), new(a * 1.1, 0, 1)]);

        double lower = kind == "uniform" ? a : kind == "normal" ? Quantile(0.001) : 0;
        double upper = kind == "uniform" ? b : Quantile(0.999);
        if (width.HasValue) upper = lower + intervals * width.Value;
        if (!(upper > lower) || !double.IsFinite(upper)) throw new ArgumentException("CDF range is invalid.");
        double step = (upper - lower) / intervals;
        var rows = new List<CdfRow>();
        double previous = Cdf(lower);
        if (previous > 0) rows.Add(new($"(-infinity, {lower:G6})", previous, previous, 0, previous));
        for (int i = 0; i < intervals; i++)
        {
            double end = i == intervals - 1 ? upper : lower + (i + 1) * step;
            double cumulative = Cdf(end);
            rows.Add(new($"[{lower + i * step:G6}, {end:G6})", Math.Max(0, cumulative - previous), cumulative, previous, cumulative));
            previous = cumulative;
        }
        if (previous < 1 - 1e-12)
            rows.Add(new($"[{upper:G6}, +infinity)", 1 - previous, 1, previous, 1));
        else if (kind == "uniform")
            rows[^1] = rows[^1] with { Interval = $"[{lower + (intervals - 1) * step:G6}, {upper:G6}]" };
        var points = Enumerable.Range(0, 101).Select(i =>
        {
            double x = lower + (upper - lower) * i / 100;
            return new DistributionPoint(x, Density(x), Cdf(x));
        }).ToArray();
        return new(kind, false, Statistics, rows.ToArray(), points);
    }
}

// Poisson describes event counts over an interval, never inter-arrival durations.
public static class CountDistribution
{
    public static DistributionView Poisson(double rate)
    {
        if (!double.IsFinite(rate) || rate <= 0 || rate > 100)
            throw new ArgumentException("Poisson expected count must be between 0 and 100.");
        double pmf = Math.Exp(-rate), cumulative = 0;
        var rows = new List<CdfRow>();
        var points = new List<DistributionPoint>();
        for (int k = 0; k < 1000; k++)
        {
            if (k > 0) pmf *= rate / k;
            double lower = cumulative;
            cumulative = Math.Min(1, cumulative + pmf);
            rows.Add(new(k.ToString(), pmf, cumulative, lower, cumulative));
            points.Add(new(k, pmf, cumulative));
            if (1 - cumulative < 1e-8 && k >= rate) break;
        }
        if (cumulative < 1)
            rows.Add(new($">= {rows.Count}", 1 - cumulative, 1, cumulative, 1));
        else rows[^1] = rows[^1] with { Cumulative = 1, RandomUpper = 1 };
        double cv = 1 / Math.Sqrt(rate);
        return new("poisson-count", true,
            new(rate, rate, Math.Sqrt(rate), cv, cv * cv, rate), rows.ToArray(), points.ToArray());
    }
}
