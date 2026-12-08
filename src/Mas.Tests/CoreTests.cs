using Mas.Core;

namespace Mas.Tests;

public class CoreTests
{
    static readonly double[] Arr = { 430, 438, 441, 452, 455, 470, 478, 480, 486, 501, 504, 512, 527, 531, 546, 563, 566, 589, 597, 625 };
    static readonly double[] Svc = { 10, 6, 13, 5, 9, 7, 12, 6, 10, 8, 14, 5, 9, 11, 7, 13, 6, 10, 8, 12 };

    [Fact]
    public void UniformDistributionUsesNativeBounds()
    {
        var d = DurationDistribution.From(new TimeSetting("uniform", Min: 2, Max: 8));
        Assert.Equal(5, d.Statistics.Mean, 10);
        Assert.Equal(3, d.Statistics.Variance, 10);
        Assert.Equal(0, d.Cdf(2), 10);
        Assert.Equal(.5, d.Cdf(5), 10);
        Assert.Equal(1, d.Cdf(8), 10);
        Assert.Equal(5, d.Sample(.5), 10);
        var lcg = new Lcg(31415);
        Assert.InRange(Enumerable.Range(0, 30000).Average(_ => d.Sample(lcg.Next().R)), 4.94, 5.06);
    }

    [Fact]
    public void ExponentialDistributionUsesRate()
    {
        var d = DurationDistribution.From(new TimeSetting("exponential", Rate: .2));
        Assert.Equal(5, d.Statistics.Mean, 10);
        Assert.Equal(25, d.Statistics.Variance, 10);
        Assert.Equal(5, d.Statistics.StandardDeviation, 10);
        Assert.Equal(.63212056, d.Cdf(5), 8);
        Assert.Equal(5, d.Sample(1 - Math.Exp(-1)), 10);
        var lcg = new Lcg(27182);
        Assert.InRange(Enumerable.Range(0, 30000).Average(_ => d.Sample(lcg.Next().R)), 4.88, 5.12);
    }

    [Fact]
    public void PoissonCountsStaySeparateFromDurations()
    {
        var view = CountDistribution.Poisson(3);
        Assert.Equal(.04978707, view.Rows[0].Probability, 8);
        Assert.Equal(.19914827, view.Rows[1].Cumulative, 8);
        Assert.Equal(.42319008, view.Rows[2].Cumulative, 8);
        Assert.Equal(1, view.Rows.Sum(x => x.Probability), 9);
        Assert.Equal(1, view.Rows[^1].RandomUpper, 9);
    }

    [Fact]
    public void OrdinaryNormalCdfAndNegativeDurationValidation()
    {
        var d = DurationDistribution.From(new TimeSetting("normal", Mean: 10, Sd: 2));
        Assert.Equal(.5, d.Cdf(10), 10);
        Assert.Equal(.000000286651571879193, d.Cdf(0), 10);
        Assert.Equal(4, d.Statistics.Variance, 10);
        Assert.Equal(10, d.Sample(.5), 7);
        var lcg = new Lcg(12345);
        double[] samples = Enumerable.Range(0, 30000).Select(_ => d.Sample(lcg.Next().R)).ToArray();
        Assert.InRange(samples.Average(), d.Statistics.Mean - .08, d.Statistics.Mean + .08);
        var nearZero = DurationDistribution.From(new TimeSetting("normal", Mean: 1, Sd: 2));
        Assert.Equal(1, nearZero.Statistics.Mean, 10);
        Assert.Equal(4, nearZero.Statistics.Variance, 10);
        Assert.True(nearZero.Cdf(0) > 0);
        Assert.Contains("negative duration", Assert.Throws<ArgumentException>(() => nearZero.Sample(.1)).Message);
        Assert.Equal(1, nearZero.Sample(.5), 9);
    }

    [Fact]
    public void DistributionTablesIncludeTailsWithoutNormalizing()
    {
        foreach (var d in new[] {
            DurationDistribution.From(new TimeSetting("uniform", Min: 2, Max: 8)),
            DurationDistribution.From(new TimeSetting("normal", Mean: 10, Sd: 2)),
            DurationDistribution.From(new TimeSetting("exponential", Rate: .2)),
            DurationDistribution.From(new TimeSetting("deterministic", Constant: 4)) })
        {
            var rows = d.View().Rows;
            Assert.Equal(1, rows.Sum(x => x.Probability), 9);
            Assert.Equal(1, rows[^1].Cumulative, 9);
            Assert.Equal(0, rows[0].RandomLower, 9);
            for (int i = 1; i < rows.Length; i++)
            {
                Assert.True(rows[i].Cumulative >= rows[i - 1].Cumulative);
                Assert.Equal(rows[i - 1].RandomUpper, rows[i].RandomLower, 10);
            }
        }
    }

    [Fact]
    public void NativeSettingsValidateAndSeedsRepeat()
    {
        Assert.Throws<ArgumentException>(() => DurationDistribution.From(new TimeSetting("uniform", Min: 8, Max: 2)));
        Assert.Throws<ArgumentException>(() => DurationDistribution.From(new TimeSetting("normal", Mean: 10, Sd: 0)));
        Assert.Throws<ArgumentException>(() => DurationDistribution.From(new TimeSetting("exponential", Rate: 0)));
        Assert.Throws<ArgumentException>(() => DurationDistribution.From(new TimeSetting("deterministic", Constant: 0)));
        var a = new TimeSetting("uniform", Min: 2, Max: 8);
        var s = new TimeSetting("normal", Mean: 10, Sd: 2);
        var first = Generator.Generate(20, a, s, new Lcg(12345), new Lcg(98765));
        var second = Generator.Generate(20, a, s, new Lcg(12345), new Lcg(98765));
        Assert.Equal(first, second);
    }

    // ----- Worked examples from the course notes -----
    [Fact]
    public void Notes1_MM1()
    {
        var r = QueuingModels.MM1(.1, .125);
        Assert.Equal(3.2, r.Lq, 6); Assert.Equal(32, r.Wq, 6); Assert.Equal(40, r.W, 6);
    }

    [Fact]
    public void Notes2_MG1()
    {
        var r = QueuingModels.MG1(.1, .125, Math.Sqrt(1.0 / 3) / 8);
        Assert.Equal(1.608, r.Lq, 3); Assert.Equal(2.408, r.L, 3);
    }

    [Fact]
    public void Notes3_GG1()
    {
        var r = QueuingModels.GG1(.1, .125, Math.Sqrt(.2), Math.Sqrt(25.0 / 64));
        Assert.Equal(.8010, r.Lq, 4); Assert.Equal(16.01, r.W, 2);
    }

    [Fact]
    public void Notes4_MG2()
    {
        // The notes round Cs^2 to 0.03 and P0 to 0.1453 (exact P0 is 1/7)
        Assert.Equal(1.929, QueuingModels.MMc(.1, 1.0 / 15, 2).Lq, 3);
        Assert.Equal(1.0 / 7, Formulas.P0(.75, 2), 10);
        Assert.InRange(QueuingModels.MGc(.1, 1.0 / 15, 2, Math.Sqrt(.03)).Wq, 9.92, 9.94);
    }

    // ----- Models -----
    [Fact]
    public void ModelsReduceToEachOther()
    {
        double m = QueuingModels.MM1(.08, .1).Lq;
        Assert.Equal(m, QueuingModels.MMc(.08, .1, 1).Lq, 9);
        Assert.Equal(m, QueuingModels.MG1(.08, .1, 1).Lq, 9);
        Assert.Equal(m, QueuingModels.GG1(.08, .1, 1, 1).Lq, 9);
        Assert.Equal(QueuingModels.MG1(.08, .1, .4).Lq, QueuingModels.MGc(.08, .1, 1, .4).Lq, 9);
        Assert.Equal(QueuingModels.MG1(.08, .1, .4).Lq, QueuingModels.GG1(.08, .1, 1, .4).Lq, 9);
        Assert.Equal(QueuingModels.MMc(.15, .1, 3).Lq, QueuingModels.GGc(.15, .1, 3, 1, 1).Lq, 9);
    }

    [Fact]
    public void LittlesLaw()
    {
        var r = QueuingModels.GGc(.15, .1, 2, .7, .3);
        Assert.Equal(r.Lq + r.Lambda / r.Mu, r.L, 9);
    }

    [Fact]
    public void BadInputRejected()
    {
        Assert.Throws<ArgumentException>(() => QueuingModels.MM1(.1, .1));
        Assert.Throws<ArgumentException>(() => QueuingModels.MM1(double.NaN, .1));
        Assert.Throws<ArgumentException>(() => QueuingModels.MMc(.1, .2, 0));
        Assert.Throws<ArgumentException>(() => QueuingModels.GG1(.1, .2, -1, 1));
    }

    [Fact]
    public void SampleDataset_MatchesOldApp()
    {
        var p = Dataset.Analyse(Arr, Svc);
        Assert.Equal(.7152, p.Ca, 4); Assert.Equal(.3115, p.Cs, 4);
        Assert.Equal(67.5118, QueuingModels.MM1(p.Lambda, p.Mu).Wq, 4);
        Assert.Equal(37.0303, QueuingModels.MG1(p.Lambda, p.Mu, p.Cs).Wq, 4);
    }

    // ----- Chi-square -----
    [Fact]
    public void Exponential_MatchesExcel()
    {
        var r = ChiSquare.Exponential(Dataset.InterArrivals(Arr), new double[] { 4, 9, 15 });
        Assert.Equal(new[] { 6, 5, 5, 3 }, r.Rows.Select(x => x.Observed));
        Assert.Equal(1.0951, r.Statistic, 3); Assert.Equal(2, r.Df); Assert.Equal(5.9915, r.Critical, 4);
        Assert.Equal(.5784, r.PValue, 3); Assert.True(r.AcceptH0); Assert.True(r.LowExpected);
    }

    [Fact]
    public void Uniform_HandWorked()
    {
        var r = ChiSquare.Uniform(new double[] { 0, 1, 2, 3, 4, 5, 6, 10 }, 0, 10, 2);   // O = 5, 3  E = 4, 4
        Assert.Equal(.5, r.Statistic, 9); Assert.Equal(1, r.Df); Assert.Equal(3.8415, r.Critical, 4);
    }

    [Fact]
    public void Normal_TotalsDfAndBadInput()
    {
        var r = ChiSquare.Normal(Svc, 5);
        Assert.Equal(20, r.Rows.Sum(x => x.Expected), 9); Assert.Equal(20, r.Rows.Sum(x => x.Observed));
        Assert.Equal(2, r.Df); Assert.Equal(5.9915, r.Critical, 4);
        Assert.Throws<ArgumentException>(() => ChiSquare.Normal(Svc, 3));
        Assert.Throws<ArgumentException>(() => ChiSquare.Normal(new double[] { 5, 5, 5, 5 }, 5));
    }

    [Fact]
    public void Poisson_TotalsAndDf()
    {
        var r = ChiSquare.Poisson(new[] { 0, 1, 1, 2, 2, 3, 1, 0, 4, 2 }, 3);
        Assert.Equal(10, r.Rows.Sum(x => x.Expected), 9); Assert.Equal(10, r.Rows.Sum(x => x.Observed)); Assert.Equal(2, r.Df);
        Assert.Throws<ArgumentException>(() => ChiSquare.Poisson(new[] { 1, 2 }, 1));
    }

    // ----- Random numbers -----
    [Fact]
    public void Lcg_HandWorked()
    {
        var g = new Lcg(27, 17, 43, 100);
        Assert.Equal(new long[] { 2, 77, 52, 27 }, Enumerable.Range(0, 4).Select(_ => g.Next().X));
        Assert.Throws<ArgumentException>(() => new Lcg(0));
    }

    [Fact]
    public void Normal_UsesOrdinaryMoments()
    {
        var distribution = DurationDistribution.From(new TimeSetting("normal", Mean: 9, Sd: 1.8));
        Assert.Equal(distribution.Quantile(.5), Formulas.NormalTime(9, .2, .5), 9);
        Assert.Contains("negative duration", Assert.Throws<ArgumentException>(() => Formulas.NormalTime(9, 1, .01)).Message);
        var g = new Lcg(12345);
        var x = Enumerable.Range(0, 200000).Select(_ => Formulas.NormalTime(9, .2, g.Next().R)).ToArray();
        double mean = x.Average(), sd = Math.Sqrt(x.Average(v => (v - mean) * (v - mean)));
        Assert.InRange(mean, distribution.Statistics.Mean - .02, distribution.Statistics.Mean + .02);
        Assert.InRange(sd, distribution.Statistics.StandardDeviation - .02, distribution.Statistics.StandardDeviation + .02);
    }

    // ----- Simulation -----
    [Fact]
    public void Des_ReplaysSampleDataset()
    {
        var r = Simulation.Run(Arr, Svc, 1, 480);
        double[] start = { 480, 490, 496, 509, 514, 523, 530, 542, 548, 558, 566, 580, 585, 594, 605, 612, 625, 631, 641, 649 };
        Assert.Equal(start, r.Customers.Select(x => x.Start));
        Assert.Equal(661, r.Customers[^1].End); Assert.Equal(54.35, r.Wq, 6); Assert.Equal(1, r.Rho, 9);
    }

    [Fact]
    public void Des_TwoServers_HandWorked()
    {
        var r = Simulation.Run(new double[] { 0, 1, 2, 5 }, new double[] { 5, 3, 4, 1 }, 2);
        Assert.Equal(new double[] { 0, 1, 4, 5 }, r.Customers.Select(x => x.Start));
        Assert.Equal(new[] { 1, 2, 2, 1 }, r.Customers.Select(x => x.Server));
    }

    [Fact]
    public void Priority_HandWorked()
    {
        // one server; customer 3 arrives last but has priority 1, so it goes before customer 2
        var r = Simulation.Run(new double[] { 0, 1, 2 }, new double[] { 5, 1, 1 }, 1, null, new[] { 3, 3, 1 });
        Assert.Equal(new double[] { 0, 6, 5 }, r.Customers.Select(x => x.Start));
        Assert.Equal(new[] { 1, 3 }, r.Priorities.Select(p => p.Priority));
        Assert.Equal(4, r.Priorities.Single(p => p.Priority == 1).Wq + 1, 9);  // customer 3 waited 3
    }

    [Fact]
    public void Priority_EqualOrOff_IsFcfs()
    {
        var fcfs = Simulation.Run(Arr, Svc, 2, 480);
        var same = Simulation.Run(Arr, Svc, 2, 480, Enumerable.Repeat(2, Arr.Length).ToArray());
        Assert.Equal(fcfs.Customers.Select(x => x.Start), same.Customers.Select(x => x.Start));
        Assert.Empty(fcfs.Priorities);
        Assert.Throws<ArgumentException>(() => Simulation.Run(Arr, Svc, 1, null, new int[3]));
    }

    [Fact]
    public void Priority_FromR()
    {
        Assert.Equal(1, Formulas.PriorityFromR(0, 3)); Assert.Equal(2, Formulas.PriorityFromR(.5, 3));
        Assert.Equal(3, Formulas.PriorityFromR(.9999, 3));
        var p = Generator.Priorities(4500, new(3, new(12345)));
        foreach (int level in new[] { 1, 2, 3 }) Assert.InRange(p.Count(x => x.Priority == level), 1400, 1600);
        Assert.Throws<ArgumentException>(() => Generator.Priorities(10, new(1, new(1))));
    }

    [Fact]
    public void BuiltInStreamsAreRepeatableAndPriorityIndependent()
    {
        var arrival = new TimeSetting("exponential", Rate: .2);
        var service = new TimeSetting("uniform", Min: 2, Max: 8);
        var first = Generator.GenerateRandom(100, arrival, service, new Random(11), new Random(22));
        var priorities = Generator.RandomPriorities(100, 3, new Random(33));
        var second = Generator.GenerateRandom(100, arrival, service, new Random(11), new Random(22));
        Assert.Equal(first, second);
        Assert.All(first, x => Assert.Equal(-1, x.XArrival));
        Assert.All(priorities, x => Assert.InRange(x.Priority, 1, 3));
        Assert.Equal(first.Select(x => x.Arrival), second.Select(x => x.Arrival));
        Assert.Equal(first.Select(x => x.Service), second.Select(x => x.Service));
    }

    [Fact]
    public void LcgStreamsRemainReproducible()
    {
        var a = new TimeSetting("exponential", Rate: .2);
        var s = new TimeSetting("uniform", Min: 2, Max: 8);
        var first = Generator.Generate(100, a, s, new Lcg(12345), new Lcg(987654321));
        var second = Generator.Generate(100, a, s, new Lcg(12345), new Lcg(987654321));
        Assert.Equal(first, second);
        Assert.All(first, x => Assert.True(x.XArrival >= 0));
    }

    [Fact]
    public void Priority_HighWaitsLess_LongRun()
    {
        const int n = 5000; double t = 0;
        Lcg ga = new(12345), gs = new(987654321);
        double[] a = new double[n], s = new double[n];
        for (int i = 0; i < n; i++) { a[i] = t += Formulas.ExponentialTime(10, ga.Next().R); s[i] = Formulas.ExponentialTime(8, gs.Next().R); }
        var p = Generator.Priorities(n, new(3, new(555)));
        var r = Simulation.Run(a, s, 1, null, p.Select(x => x.Priority).ToArray());
        Assert.True(r.Priorities[0].Wq < r.Priorities[1].Wq && r.Priorities[1].Wq < r.Priorities[2].Wq);
        Assert.Equal(Simulation.Run(a, s, 1).Customers.Sum(x => x.Service), r.Customers.Sum(x => x.Service), 6);
    }

    [Theory, InlineData(1), InlineData(3)]
    public void Des_LongRun_AgreesWithFormula(int c)
    {
        const int n = 200000;
        double mu = .1, lambda = .7 * c * mu, t = 0;
        Lcg ga = new(12345), gs = new(987654321);
        double[] a = new double[n], s = new double[n];
        for (int i = 0; i < n; i++)
        {
            a[i] = t += Formulas.ExponentialTime(1 / lambda, ga.Next().R);
            s[i] = Formulas.ExponentialTime(1 / mu, gs.Next().R);
        }
        var sim = Simulation.Run(a, s, c);
        double theory = QueuingModels.MMc(lambda, mu, c).Wq;
        Assert.InRange(sim.Wq, theory * .95, theory * 1.05);
        foreach (var server in sim.Customers.GroupBy(x => x.Server))
        {
            double previousEnd = 0;
            foreach (var row in server.OrderBy(x => x.Start)) { Assert.True(row.Start >= previousEnd); previousEnd = row.End; }
        }
    }

    // ----- Data and comparison -----
    [Fact]
    public void Csv_ReadsTimes_AndReportsBadLine()
    {
        var r = CsvData.Parse("ArrivalTime,ServiceTime_Min\n07:10,10\n07:18,6\n");
        Assert.Equal(new double[] { 430, 438 }, r.Arrivals); Assert.Equal(new double[] { 10, 6 }, r.Service);
        Assert.Contains("Line 3", Assert.Throws<ArgumentException>(() => CsvData.Parse("ArrivalTime,ServiceTime_Min\n07:10,10\n25:00,6")).Message);
        Assert.Throws<ArgumentException>(() => CsvData.Parse("ArrivalTime,ServiceTime_Min\n08:10,10\n07:18,6"));
    }

    [Fact]
    public void ChartNumbers()
    {
        Assert.Equal(new[] { 2, 1, 2 }, ChartData.Histogram(new double[] { 0, 1, 3, 6, 9 }, 3).Select(x => x.Count));
        Assert.Equal(5, ChartData.Histogram(new double[] { 2, 2, 2, 2, 2 }, 4).Single().Count);
        var p = ChartData.WaitCurve(.125, 1, 1, 1).Single(x => Math.Abs(x.Rho - .8) < 1e-9);
        Assert.Equal(32, p.M, 6); Assert.Equal(32, p.Gg, 6);
    }

    [Fact]
    public void Counts_UseFullIntervalsOnly() =>
        Assert.Equal(new[] { 2, 1 }, Dataset.CountsPerInterval(new double[] { 0, 5, 12, 25 }, 10));

    [Fact]
    public void Compare_MatchesFormulaForMG1()
    {
        var f = QueuingModels.MG1(.06, .1, .2);
        var rows = Generator.Compare(f, 20, 5000, new("poisson", 1 / .06, 1), new("normal", 10, .2), new(12345), new(987654321));
        Assert.InRange(rows.Single(x => x.Measure == "Wq").DifferencePercent, -6, 6);
    }

    [Fact]
    public void Formulas_ConfidenceHalfWidth() =>
        Assert.Equal(4.303 * 1 / Math.Sqrt(3), Formulas.ConfidenceHalfWidth(new double[] { 1, 2, 3 }), 3);
}
