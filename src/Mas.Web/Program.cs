// The C# web program. It does two jobs:
//   1. serves the screens (files in wwwroot)
//   2. answers /api/... requests by calling the calculations in Mas.Core
using Mas.Core;
using System.Numerics;
using System.Security.Cryptography;

// ===== Setup =====
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 2_000_000);
// Invalid JSON values reach the error message below instead of an empty reply
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
// Allows the development client (npm run dev, port 3000) to call this program
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins("http://localhost:3000").AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();

// ===== Error handling: wrong input becomes a clear message instead of a crash
app.Use(async (context, next) =>
{
    try { await next(); }
    catch (Exception ex) when (ex is ArgumentException or BadHttpRequestException or NullReferenceException)
    {
        context.Response.StatusCode = 400;
        string message = ex is ArgumentException and not ArgumentNullException ? ex.Message : "Some values are missing or are not valid numbers.";
        await context.Response.WriteAsJsonAsync(new { error = message });
    }
});
// ===== Screens =====
app.UseCors();
app.UseDefaultFiles();
// Always check for a newer page, so an update is never hidden by the browser cache
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = f => f.Context.Response.Headers.CacheControl = "no-cache" });

// ===== Data =====
app.MapGet("/api/sample", () => CsvData.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Hospital_Dataset.csv"))));
app.MapPost("/api/csv", (TextInput q) => CsvData.Parse(q.Text ?? ""));
app.MapPost("/api/analyse", (DataInput q) => Dataset.Analyse(q.Arrivals, q.Service));
app.MapPost("/api/distribution", (DistributionInput q) => DurationDistribution.From(q.Setting).View(q.Intervals, q.Width, q.Precision));
app.MapPost("/api/poisson-cdf", (PoissonInput q) => CountDistribution.Poisson(q.Rate));

// ===== Queuing models =====
// Each model answers on its own, so one unstable model does not hide the others
app.MapPost("/api/models", (ModelInput q) =>
{
    var (ca, cs) = Variations(q);
    return new[]
    {
        Try("M/M/1", () => QueuingModels.MM1(q.Lambda, q.Mu)),
        Try("M/G/1", () => WithVariationSteps(QueuingModels.MG1(q.Lambda, q.Mu, cs), q, false, ca, cs)),
        Try("G/G/1", () => WithVariationSteps(QueuingModels.GG1(q.Lambda, q.Mu, ca, cs), q, true, ca, cs)),
        Try("M/M/c", () => QueuingModels.MMc(q.Lambda, q.Mu, q.C)),
        Try("M/G/c", () => WithVariationSteps(QueuingModels.MGc(q.Lambda, q.Mu, q.C, cs), q, false, ca, cs)),
        Try("G/G/c", () => WithVariationSteps(QueuingModels.GGc(q.Lambda, q.Mu, q.C, ca, cs), q, true, ca, cs)),
    };
});

// ===== Graphs =====
app.MapPost("/api/histogram", (HistInput q) => ChartData.Histogram(q.Data, q.Classes));
app.MapPost("/api/curve", (ModelInput q) =>
{
    var (ca, cs) = Variations(q);
    return ChartData.WaitCurve(q.Mu, ca, cs, q.C);
});

// ===== Chi-square =====
app.MapPost("/api/chi", (ChiInput q) => q.Kind switch
{
    "uniform" => ChiSquare.Uniform(q.Data, q.A, q.B, q.Classes, q.Alpha),
    "exponential" => ChiSquare.Exponential(q.Data, q.Upper ?? [], q.Alpha),
    "normal" => ChiSquare.Normal(q.Data, q.Classes, q.Alpha),
    "poisson" => ChiSquare.Poisson(Dataset.CountsPerInterval(q.Data, q.Interval), q.Classes - 1, q.Alpha),
    _ => throw new ArgumentException("Unknown distribution."),
});

// ===== Simulation =====
// Replay: the dataset's own arrival and service times
app.MapPost("/api/replay", (ReplayInput q) =>
    q.Arrivals.Length <= Generator.MaxCustomers
        ? Simulation.Run(q.Arrivals, q.Service, q.C, q.Opening, PriorityList(q.Arrivals.Length, q.Priority, q.PriorityLevels))
        : throw new ArgumentException("Too many customers."));

// Simulate: times from LCG random numbers
app.MapPost("/api/simulate", (SimInput q) =>
{
    var draws = Generator.Generate(q.N, q.Arrival, q.Service, New(q.ArrivalLcg), New(q.ServiceLcg));
    var priority = q.Priority ?? (q.PriorityLevels is int levels ? new PrioritySetting(levels, DerivedPriorityLcg(q.ArrivalLcg, q.ServiceLcg)) : null);
    var priorities = priority == null ? null : Generator.Priorities(q.N, priority);
    var result = Simulation.Run(draws.Select(d => d.Arrival).ToArray(), draws.Select(d => d.Service).ToArray(), q.C, null, priorities?.Select(p => p.Priority).ToArray());
    bool repeats = Generator.Repeats(draws);
    int zeroTimes = Generator.ZeroTimes(draws, q.Arrival.Kind, q.Service.Kind);
    return new { draws, result, repeats, zeroTimes, priorities };
});

// Built-in PRNG: separate auto-seeded streams for arrivals, service and priorities.
app.MapPost("/api/simulate-random", (RandomSimInput q) =>
{
    int arrivalSeed = RandomNumberGenerator.GetInt32(1, int.MaxValue);
    int serviceSeed = RandomNumberGenerator.GetInt32(1, int.MaxValue);
    int prioritySeed = RandomNumberGenerator.GetInt32(1, int.MaxValue);
    var draws = Generator.GenerateRandom(q.N, q.Arrival, q.Service, new Random(arrivalSeed), new Random(serviceSeed));
    var priorities = q.PriorityLevels is int levels ? Generator.RandomPriorities(q.N, levels, new Random(prioritySeed)) : null;
    var result = Simulation.Run(draws.Select(d => d.Arrival).ToArray(), draws.Select(d => d.Service).ToArray(), q.C, null, priorities?.Select(p => p.Priority).ToArray());
    return new { draws, result, repeats = false, zeroTimes = 0, priorities,
        effectiveSeeds = new { arrival = arrivalSeed, service = serviceSeed, priority = q.PriorityLevels.HasValue ? prioritySeed : (int?)null } };
});

// Compare: several simulation runs against the matching formula
app.MapPost("/api/compare", (SimInput q) =>
{
    var arrival = DurationDistribution.From(q.Arrival);
    var service = DurationDistribution.From(q.Service);
    double lambda = arrival.Statistics.Rate, mu = service.Statistics.Rate;
    bool ma = arrival.Kind == "exponential", ms = service.Kind == "exponential";
    double ca = arrival.Statistics.Cv, cs = service.Statistics.Cv;
    string name = $"{Kendall(arrival.Kind)}/{Kendall(service.Kind)}/{q.C}";
    double rho = Formulas.Rho(lambda, mu, q.C);
    if (rho >= 1) return new { model = name, warning = $"Rho = {rho:0.####}. No stable steady-state formula applies.", rows = Array.Empty<Comparison>() };
    QueuingResult f = (ma, ms, q.C) switch
    {
        (true, true, 1) => QueuingModels.MM1(lambda, mu),
        (true, false, 1) => QueuingModels.MG1(lambda, mu, cs),
        (false, _, 1) => QueuingModels.GG1(lambda, mu, ca, cs),
        (true, true, _) => QueuingModels.MMc(lambda, mu, q.C),
        (true, false, _) => QueuingModels.MGc(lambda, mu, q.C, cs),
        _ => QueuingModels.GGc(lambda, mu, q.C, ca, cs),
    };
    return new { model = name, warning = "", rows = Generator.Compare(f, q.Runs, q.N, q.Arrival, q.Service, q.ArrivalLcg, q.ServiceLcg) };
});

app.MapPost("/api/classify", (ClassifyInput q) =>
{
    var arrival = DurationDistribution.From(q.Arrival);
    var service = DurationDistribution.From(q.Service);
    if (q.C < 1 || q.C > 500) throw new ArgumentException("Servers must be between 1 and 500.");
    double rho = Formulas.Rho(arrival.Statistics.Rate, service.Statistics.Rate, q.C);
    return new { model = $"{Kendall(arrival.Kind)}/{Kendall(service.Kind)}/{q.C}", rho,
        formula = rho >= 1 ? "No steady-state formula" : arrival.Kind == "exponential" && (service.Kind == "exponential" || q.C == 1) ? "Exact" : "Approximate",
        warning = rho >= 1 ? "Unstable: arrivals exceed service capacity. Finite simulations can still run." : "" };
});

app.Run();

// ===== Helpers and request formats =====

// Priorities for the replay, or null when priority is off
// Replay without recorded priorities keeps the documented fixed LCG assignment.
static int[]? PriorityList(int n, PrioritySetting? p, int? levels) =>
    p == null && levels == null ? null : Generator.Priorities(n, p ?? new PrioritySetting(levels!.Value, new LcgSetting(2468))).Select(x => x.Priority).ToArray();

static LcgSetting DerivedPriorityLcg(LcgSetting arrival, LcgSetting service)
{
    long seed = (long)(((BigInteger)arrival.Seed + service.Seed + 1) % arrival.M);
    if (seed == 0 && arrival.C == 0) seed = 1;
    return arrival with { Seed = seed };
}

// Builds an LCG from the settings sent by the screens
static Lcg New(LcgSetting s) => new(s.Seed, s.A, s.C, s.M);
static string Kendall(string kind) => kind switch
{
    "exponential" => "M", "deterministic" => "D", _ => "G"
};

// Runs one model; an error becomes a message instead of stopping the others
static ModelAnswer Try(string name, Func<QueuingResult> run)
{
    try { return new(name, run(), null); }
    catch (ArgumentException ex) { return new(name, null, ex.Message); }
}

// Sigma squared is a variance. Ca = sigma_a / E(A) = Lambda sqrt(varianceA),
// and Cs = sigma_s / E(S) = Mu sqrt(varianceS).
static (double Ca, double Cs) Variations(ModelInput q)
{
    if (!double.IsFinite(q.VarianceA) || !double.IsFinite(q.VarianceS) || q.VarianceA < 0 || q.VarianceS < 0)
        throw new ArgumentException("Arrival and service variances must be non-negative finite numbers.");
    return (q.Lambda * Math.Sqrt(q.VarianceA), q.Mu * Math.Sqrt(q.VarianceS));
}

static QueuingResult WithVariationSteps(QueuingResult result, ModelInput q, bool arrival, double ca, double cs)
{
    var steps = new List<string>();
    if (arrival)
    {
        steps.Add($"E(A) = 1 / Lambda = 1 / {q.Lambda:0.######} = {1 / q.Lambda:0.######}");
        steps.Add($"Ca = sqrt(sigma_a^2) / E(A) = sqrt({q.VarianceA:0.######}) / {1 / q.Lambda:0.######} = {ca:0.######}");
    }
    else steps.Add("Ca = 1 (M assumes exponential arrivals)");
    steps.Add($"E(S) = 1 / Mu = 1 / {q.Mu:0.######} = {1 / q.Mu:0.######}");
    steps.Add($"Cs = sqrt(sigma_s^2) / E(S) = sqrt({q.VarianceS:0.######}) / {1 / q.Mu:0.######} = {cs:0.######}");
    steps.AddRange(result.Steps);
    return result with { Steps = steps.ToArray() };
}

record ModelAnswer(string Name, QueuingResult? Result, string? Error);
record TextInput(string? Text);
record HistInput(double[] Data, int Classes);
record DataInput(double[] Arrivals, double[] Service);
record DistributionInput(TimeSetting Setting, int Intervals = 10, double? Width = null, int Precision = 4);
record PoissonInput(double Rate);
record ClassifyInput(TimeSetting Arrival, TimeSetting Service, int C);
record ModelInput(double Lambda, double Mu, double VarianceA, double VarianceS, int C);
record ChiInput(string Kind, double[] Data, double A, double B, int Classes, double[]? Upper, double Interval, double Alpha);
record ReplayInput(double[] Arrivals, double[] Service, int C, double? Opening, PrioritySetting? Priority, int? PriorityLevels = null);
record SimInput(int N, int C, int Runs, TimeSetting Arrival, TimeSetting Service, LcgSetting ArrivalLcg, LcgSetting ServiceLcg, PrioritySetting? Priority, int? PriorityLevels = null);
record RandomSimInput(int N, int C, TimeSetting Arrival, TimeSetting Service, int? PriorityLevels = null);
