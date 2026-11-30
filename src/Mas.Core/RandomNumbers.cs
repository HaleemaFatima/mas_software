namespace Mas.Core;

// Linear congruential generator: X(n+1) = (a X + c) mod m,  R = X / m
public class Lcg
{
    readonly long a, c, m;
    long x;

    public Lcg(long seed, long a = 16807, long c = 0, long m = 2147483647)
    {
        if (m < 2 || a < 1 || a >= m || c < 0 || c >= m || seed < 0 || seed >= m)
            throw new ArgumentException("Need m >= 2, 1 <= a < m, 0 <= c < m and 0 <= seed < m.");
        if (c == 0 && seed == 0) throw new ArgumentException("The seed cannot be 0 when c is 0.");
        this.a = a; this.c = c; this.m = m; x = seed;
    }

    public (long Previous, long X, double R) Next()
    {
        long previous = x;
        x = Formulas.LcgNext(a, x, c, m);
        return (previous, x, Formulas.LcgR(x, m));
    }
}
