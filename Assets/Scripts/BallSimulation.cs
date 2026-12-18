using System;

// Board-local pixels, positive Y down. The array index is the peg's stable ID.
[Serializable]
public struct PegData
{
    public float x, y, radius;
    public PegData(float x, float y, float radius)
    {
        this.x = x; this.y = y; this.radius = radius;
    }
}

[Serializable]
public sealed class Playfield
{
    public PegData[] pegs;
    public float[] wells;
    public float pitch, entry, startX, startY, spread, gravity, elasticity, radius;
    public double Left => wells[0] - pitch * .5 + radius;
    public double Right => wells[wells.Length - 1] + pitch * .5 - radius;
    public float Sample(double u) => (float)(startX + (u - .5) * spread * Math.Min(pitch, Right - Left));

    public int WellAt(double x)
    {
        for (int i = 0; i < wells.Length; i++)
            if (Math.Abs(x - wells[i]) <= pitch * .5 + .0001) return i + 1;
        return 0;
    }
}

public enum Outcome { Flying, Landed, Stuck, Escaped, Timeout }

public sealed class BallSimulation
{
    public const double Limit = 12;
    readonly Playfield field;
    double x, y, vx, vy, epoch, next, nx, ny;
    int hits;
    bool entry;
    public double X { get; private set; }
    public double Y { get; private set; }
    public double Time { get; private set; }
    public int Well { get; private set; }
    public Outcome Result { get; private set; }

    public BallSimulation(Playfield field, float start)
    {
        this.field = field;
        X = x = start;
        Y = y = field.startY;
        if (x < field.Left || x > field.Right || y >= field.entry)
            Result = Outcome.Escaped;
        else FindNext();
    }

    double Height(double t) => y + (vy + .5 * field.gravity * t) * t;

    // Absolute age avoids accumulating rounded frame positions.
    public void AdvanceTo(double age)
    {
        if (age < Time || Result != Outcome.Flying) return;
        age = Math.Min(age, Limit);
        while (epoch + next <= age)
        {
            Time = epoch += next;
            X = x += vx * next;
            Y = y = Height(next);
            vy += field.gravity * next;
            if (entry)
            {
                Well = field.WellAt(x);
                Result = Well == 0 ? Outcome.Escaped : Outcome.Landed;
                return;
            }
            if (++hits > 200 || next < 1e-8)
            {
                Result = Outcome.Stuck;
                return;
            }
            double impulse = (1 + field.elasticity) * (vx * nx + vy * ny);
            vx -= impulse * nx;
            vy -= impulse * ny;
            FindNext();
        }
        Time = age;
        X = x + vx * (age - epoch);
        Y = Height(age - epoch);
        if (age >= Limit) Result = Outcome.Timeout;
    }

    void FindNext()
    {
        double g = field.gravity;
        next = (Math.Sqrt(vy * vy + 2 * g * (field.entry - y)) - vy) / g;
        entry = true;
        // Strict comparison gives ties to entry, then wall, then lowest peg ID.
        if (vx != 0)
        {
            double wall = ((vx < 0 ? field.Left : field.Right) - x) / vx;
            if (wall < next)
            {
                next = Math.Max(0, wall);
                nx = vx < 0 ? 1 : -1;
                ny = 0;
                entry = false;
            }
        }
        double top = vy < 0 ? y - vy * vy / (2 * g) : y;
        foreach (var peg in field.pegs)
        {
            double r = field.radius + peg.radius;
            double dx = x - peg.x, dy = y - peg.y;
            if (peg.y + r < top || peg.y - r > Math.Max(y, Height(next)) ||
                (dx > r && dx + vx * next > r) || (dx < -r && dx + vx * next < -r)) continue;
            double t = Contact(dx, dy, r, g);
            if (t >= next) continue;
            next = t;
            nx = (dx + vx * t) / r;
            ny = (Height(t) - peg.y) / r;
            entry = false;
        }
    }

    // Isolate the quartic's decreasing intervals. Its cubic derivative is
    // monotone between the (at most two) roots of the second derivative.
    double Contact(double dx, double dy, double r, double g)
    {
        double a = .25 * g * g, b = vy * g, c = vx * vx + vy * vy + dy * g;
        double d = 2 * (dx * vx + dy * vy), e = dx * dx + dy * dy - r * r;
        double disc = 9 * b * b - 24 * a * c;
        double root = Math.Sqrt(Math.Max(0, disc));
        double lo = 0, last = 0;
        for (int i = 0; i < 3; i++)
        {
            double hi = i == 2 ? next : (-3 * b + (i == 0 ? -root : root)) / (12 * a);
            if (hi <= lo || hi > next) continue;
            double l = lo, h = hi;
            double dl = Derivative(l, a, b, c, d), dh = Derivative(h, a, b, c, d);
            if (dl * dh < 0)
            {
                for (int j = 0; j < 42; j++)
                {
                    double m = (l + h) * .5;
                    if ((Derivative(m, a, b, c, d) < 0) == (dl < 0)) l = m;
                    else h = m;
                }
                double critical = (l + h) * .5;
                if (dl < 0 && Value(critical, a, b, c, d, e) < 0)
                    return Bisect(last, critical, a, b, c, d, e);
                last = critical;
            }
            lo = hi;
        }
        if (Value(next, a, b, c, d, e) < 0 && Derivative(next, a, b, c, d) <= 0)
            return Bisect(last, next, a, b, c, d, e);
        return next;
    }

    static double Derivative(double t, double a, double b, double c, double d)
        => ((4 * a * t + 3 * b) * t + 2 * c) * t + d;

    static double Value(double t, double a, double b, double c, double d, double e)
        => (((a * t + b) * t + c) * t + d) * t + e;

    static double Bisect(double l, double h, double a, double b, double c, double d, double e)
    {
        for (int j = 0; j < 48; j++)
        {
            double m = (l + h) * .5;
            if (Value(m, a, b, c, d, e) > 0) l = m;
            else h = m;
        }
        return (l + h) * .5;
    }
}
