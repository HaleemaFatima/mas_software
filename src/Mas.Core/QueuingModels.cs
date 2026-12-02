// The six queuing models (M/M/1, M/G/1, G/G/1, M/M/c, M/G/c, G/G/c), each with step-by-step working.
namespace Mas.Core;

// Results of a queuing model. Names match the course notes.
public record QueuingResult(string Model, int Servers, double Lambda, double Mu, double Rho,
    double Lq, double Wq, double W, double L, double Idle, bool IsApproximation, string[] Steps);

// The six queuing models. Ca and Cs = standard deviation / mean.
public static class QueuingModels
{
    // M/M/1
    public static QueuingResult MM1(double lambda, double mu)
    {
        double rho = Check(lambda, mu, 1);
        double lq = Formulas.LqMM1(rho);
        return Finish("M/M/1", lambda, mu, 1, rho, lq, false, Formulas.TextMM1, Formulas.WorkMM1(rho));
    }

    // M/G/1 (Pollaczek-Khinchine)
    public static QueuingResult MG1(double lambda, double mu, double cs)
    {
        double rho = Check(lambda, mu, 1, 1, cs);
        double varS = Formulas.ServiceVariance(cs, mu);
        double lq = Formulas.LqMG1(lambda, varS, rho);
        return Finish("M/G/1", lambda, mu, 1, rho, lq, false,
            Formulas.TextMG1, Formulas.WorkMG1(lambda, varS, rho), $"Var(S) = (Cs / Mu)^2 = {varS:0.######}");
    }

    // G/G/1 (Marchal, course notes Example 3):
    public static QueuingResult GG1(double lambda, double mu, double ca, double cs)
    {
        double rho = Check(lambda, mu, 1, ca, cs);
        double ca2 = ca * ca, cs2 = cs * cs;
        double lq = Formulas.LqGG1(rho, ca, cs);
        return Finish("G/G/1", lambda, mu, 1, rho, lq, true,
            Formulas.TextGG1, Formulas.WorkGG1(rho, ca, cs),
            $"Ca^2 = {ca2:0.######}, Cs^2 = {cs2:0.######}");
    }

    // M/M/c (course notes eq. 6)
    public static QueuingResult MMc(double lambda, double mu, int c)
    {
        double rho = Check(lambda, mu, c);
        return Finish($"M/M/{c}", lambda, mu, c, rho, Formulas.LqMMc(rho, c), false,
            Formulas.TextMMc, Formulas.WorkMMc(rho, c), $"P0 = {Formulas.P0(rho, c):0.######}");
    }

    // M/G/c is G/G/c with Ca = 1
    public static QueuingResult MGc(double lambda, double mu, int c, double cs) =>
        GeneralC($"M/G/{c}", lambda, mu, c, 1, cs);

    // G/G/c (course notes eq. 8)
    public static QueuingResult GGc(double lambda, double mu, int c, double ca, double cs) =>
        GeneralC($"G/G/{c}", lambda, mu, c, ca, cs);

    static QueuingResult GeneralC(string name, double lambda, double mu, int c, double ca, double cs)
    {
        double rho = Check(lambda, mu, c, ca, cs);
        double lqMMc = Formulas.LqMMc(rho, c);
        return Finish(name, lambda, mu, c, rho, Formulas.LqGGc(lqMMc, ca, cs), true,
            Formulas.TextGGc, Formulas.WorkGGc(lqMMc, ca, cs), $"Lq(M/M/{c}) = {lqMMc:0.######}");
    }

    static double Check(double lambda, double mu, int c, double ca = 1, double cs = 1)
    {
        if (!(lambda >= 1e-6 && lambda <= 1e6) || !(mu >= 1e-6 && mu <= 1e6))
            throw new ArgumentException("Lambda and Mu must be between 0.000001 and 1,000,000.");
        if (c < 1 || c > 500) throw new ArgumentException("Servers must be between 1 and 500.");
        if (!(ca >= 0 && ca <= 100) || !(cs >= 0 && cs <= 100))
            throw new ArgumentException("Ca and Cs must be between 0 and 100.");
        double rho = Formulas.Rho(lambda, mu, c);
        if (rho >= 1) throw new ArgumentException($"System is unstable: Rho = {rho:0.####} (must be below 1).");
        return rho;
    }

    static QueuingResult Finish(string name, double lambda, double mu, int c, double rho,
        double lq, bool approx, string formula, string work, string? extra = null)
    {
        double wq = Formulas.Wq(lq, lambda), w = Formulas.W(wq, mu), l = Formulas.L(lambda, w), idle = Formulas.Idle(rho);
        var steps = new List<string> { $"{Formulas.TextRho} = {lambda:0.######} / ({c} x {mu:0.######}) = {rho:0.######}" };
        if (extra != null) steps.Add(extra);
        steps.Add(formula);
        steps.Add($"Lq = {work} = {lq:0.######}");
        steps.Add($"{Formulas.TextWq} = {lq:0.######} / {lambda:0.######} = {wq:0.######}");
        steps.Add($"{Formulas.TextW} = {wq:0.######} + 1 / {mu:0.######} = {w:0.######}");
        steps.Add($"{Formulas.TextL} = {lambda:0.######} x {w:0.######} = {l:0.######}");
        steps.Add($"{Formulas.TextIdle} = 1 - {rho:0.######} = {idle:0.######}");
        return new(name, c, lambda, mu, rho, lq, wq, w, l, idle, approx, steps.ToArray());
    }
}
