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
    public RailPoint[] left, right;
    public float Sample(double u) => (float)(startX + (u - .5) * spread * pitch);

    public void BuildGuides(BoardLayout layout)
    {
        left = layout.Guide();
        right = new RailPoint[left.Length];
        for (int i = 0; i < left.Length; i++)
            right[i] = new RailPoint(608 - left[i].x, left[i].y);
    }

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
    public const double Limit = 18;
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
        if (x < field.left[0].x || x > field.right[0].x || y >= field.entry)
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
            double normal = vx*nx + vy*ny;
            // For a settling contact keep the tiny normal component from
            // collapsing geometrically. Never add velocity or lift the cat.
            double restitution = field.elasticity;
            if (ny < 0 && nx*vx < 0 && normal > -4 && normal < 0)
                restitution = Math.Max(restitution, .995);
            double impulse = (1 + restitution) * normal;
            vx -= impulse * nx;
            vy -= impulse * ny;
            // Separate horizontally on the downhill side only. A vertical
            // correction adds potential energy, an uphill one opposes motion.
            const double skin = .02;
            bool balanced = Math.Abs(nx) < 1e-7 && Math.Abs(vx) < 1e-7;
            if (ny < 0 && balanced)
                x += skin;
            else if (ny < 0 && nx*vx >= 0 && vx*nx + vy*ny < 2)
                x += nx < 0 ? -skin : skin;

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
        // A cat outside the mouths at the top can still enter from the side.
        double bottom = field.left[field.left.Length - 1].y;
        next = (Math.Sqrt(vy * vy + 2 * g * (bottom - y)) - vy) / g;
        entry = true;
        double disc = vy * vy + 2 * g * (field.entry - y);
        if (disc >= 0)
        {
            double t = (Math.Sqrt(disc) - vy) / g;
            if (t >= 0 && field.WellAt(x + vx*t) != 0) next = t;
        }
        if (vx != 0)
        {
            double edge = vx > 0 ? field.wells[0] - field.pitch*.5 :
                field.wells[field.wells.Length - 1] + field.pitch*.5;
            double t = (edge - x) / vx;
            if (t >= 0 && t < next && Height(t) >= field.entry) next = t;
        }
        // Equal times retain entry, then left rail, right rail, then peg ID.
        double top = vy < 0 ? y - vy * vy / (2 * g) : y;
        Rail(field.left, 1, top);
        Rail(field.right, -1, top);
        foreach (var peg in field.pegs)
            Circle(peg.x, peg.y, field.radius + peg.radius, top);
    }

    void Rail(RailPoint[] points, int side, double top)
    {
        double r = field.radius;
        for (int i = 0; i < points.Length; i++)
        {
            var a = points[i];
            Circle(a.x, a.y, r, top);
            if (i == 0) continue;
            var b = points[i-1];
            if (a.y + r < top || b.y - r > Math.Max(y, Height(next))) continue;
            double dx = (double)a.x - b.x, dy = (double)a.y - b.y;
            double length = Math.Sqrt(dx*dx + dy*dy);
            double ux = side * dy / length, uy = -side * dx / length;
            // Signed distance to the inward offset line is quadratic.
            double c = (x-b.x)*ux + (y-b.y)*uy - r;
            double v = vx*ux + vy*uy, acc = field.gravity*uy;
            double d = v*v - 2*acc*c;
            if (d <= 0) continue;
            double root = Math.Sqrt(d);
            double t = v < 0 ? 2*c/(root-v) : acc == 0 ? -1 : (-v-root)/acc;
            if (t <= 1e-10 || t >= next) continue;
            double along = (x+vx*t-b.x)*dx + (Height(t)-b.y)*dy;
            if (along < 0 || along > length*length) continue;
            next = t;
            nx = ux;
            ny = uy;
            entry = false;
        }
    }

    void Circle(double px, double py, double r, double top)
    {
        double dx = x - px, dy = y - py;
        if (py + r < top || py - r > Math.Max(y, Height(next)) ||
            (dx > r && dx + vx * next > r) || (dx < -r && dx + vx * next < -r)) return;
        double t = Contact(dx, dy, r, field.gravity);
        if (t >= next) return;
        next = t;
        nx = (dx + vx*t)/r;
        ny = (Height(t)-py)/r;
        entry = false;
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
