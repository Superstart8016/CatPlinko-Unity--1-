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

public struct BoardLayout
{
    public readonly int bottom;
    public BoardLayout(int size) { bottom = size; }
    public float Pitch => Math.Min(90, 548f / (bottom - 1));
    public float Rise => Math.Min(63, 292f / (bottom - 2));
    public float Radius => Math.Min(5, Pitch * .069f);
    public float CatRadius => Math.Min(33, Math.Min(Pitch * .42f, Rise * .65f)) * .5f;
    public float X(int row, int column) => 304 + (column - (row + 1) * .5f) * Pitch;
    public float Y(int row) => (340 - Rise * (bottom - 2)) * .5f + 32 + row * Rise;
    public float Entry => Y(bottom - 2) + 22;
}
