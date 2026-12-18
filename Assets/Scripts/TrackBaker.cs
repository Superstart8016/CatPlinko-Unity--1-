using System;
using System.Collections.Generic;

[Serializable]
public struct Track
{
    public float x, duration;
    public Track(float x, double time) { this.x = x; duration = (float)time; }
}

[Serializable]
public sealed class TrackGroup
{
    public List<Track> tracks = new List<Track>();
}

[Serializable]
public sealed class TrackBank
{
    public string key;
    public TrackGroup[] groups;
    public int attempts, stuck, escaped, timeout;
    public string Report => $"Бросков {attempts}, застряли {stuck}, вылетели {escaped}, превышено время {timeout}. " +
        "Сохранено по лункам " + string.Join(", ", Array.ConvertAll(groups, g => g.tracks.Count));

    public bool Has(int well) => well > 0 && well <= groups.Length && groups[well - 1].tracks.Count > 0;
}

public static class TrackBaker
{
    public static TrackBank Bake(Playfield field, string key, int count = 10, int budget = 20000)
    {
        var bank = new TrackBank { key = key, groups = new TrackGroup[field.wells.Length] };
        for (int i = 0; i < bank.groups.Length; i++) bank.groups[i] = new TrackGroup();
        int remaining = count * bank.groups.Length;
        var random = new Random(2026);
        while (remaining > 0 && bank.attempts < budget)
        {
            float x = field.Sample(random.NextDouble());
            var sim = new BallSimulation(field, x);
            sim.AdvanceTo(BallSimulation.Limit);
            bank.attempts++;
            switch (sim.Result)
            {
                case Outcome.Stuck: bank.stuck++; break;
                case Outcome.Escaped: bank.escaped++; break;
                case Outcome.Timeout: bank.timeout++; break;
                case Outcome.Landed:
                    var list = bank.groups[sim.Well - 1].tracks;
                    if (list.Count == count || list.Exists(t => t.x == x)) break;
                    list.Add(new Track(x, sim.Time));
                    remaining--;
                    break;
            }
            if (field.spread == 0) break;
        }
        return bank;
    }
}

[Serializable]
public struct RailPoint
{
    public float x, y;
    public RailPoint(float x, float y) { this.x = x; this.y = y; }
}

public struct BoardLayout
{
    public readonly int bottom;
    public BoardLayout(int size) { bottom = size; }
    public float Pitch => Math.Min(90, 548f / (bottom - 1));
    public float Rise => Math.Min(63, 292f / (bottom - 2));
    public float Radius => Math.Min(5, Pitch * .069f);
    float Slope => Pitch * .5f / Rise;
    float NormalScale => (float)Math.Sqrt(1 + Slope * Slope);
    float Margin => X(bottom-2, 0);
    public float CatRadius => .5f * Math.Min((Margin-4)/NormalScale - Radius - 3,
        Math.Min(33, Math.Min(Pitch * .42f, Rise * .65f)));

    public RailPoint[] Guide()
    {
        float last = Y(bottom-2);
        float outer = Margin - (Radius + 2*CatRadius + 3)*NormalScale;
        float neck = 304 - Pitch*.5f - CatRadius - 4;
        float start = Math.Max(0, last - (neck-outer)/Slope);
        var points = new List<RailPoint>();
        if (start > 0) points.Add(new RailPoint(neck, 0));
        float bend = last - 8;
        int steps = (int)Math.Ceiling((bend-start)/28);
        for (int i=0; i<=steps; i++)
        {
            float y = start + (bend-start)*i/steps;
            points.Add(new RailPoint(outer + (last-y)*Slope, y));
        }
        // Cubic tangent to the side, curling under the outer peg.
        float end = Margin + Pitch*.5f;
        for (int i=1; i<=16; i++)
        {
            float t = i/16f, u = 1-t;
            float x = u*u*u*(outer+8*Slope) + 3*u*u*t*(outer-2*Slope)
                + 3*u*t*t*outer + t*t*t*end;
            float y = last + (-8*u*u*u + 6*u*u*t + 135*u*t*t + 76*t*t*t);
            points.Add(new RailPoint(x, y));
        }
        return points.ToArray();
    }
    public float X(int row, int column) => 304 + (column - (row + 1) * .5f) * Pitch;
    public float Y(int row) => (340 - Rise * (bottom - 2)) * .5f + 32 + row * Rise;
    public float Entry => Y(bottom - 2) + 22;
}
