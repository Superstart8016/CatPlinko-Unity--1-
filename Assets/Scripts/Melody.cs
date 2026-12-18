using System;
using System.Collections.Generic;

public enum Pitch { C4=1,D4,E4,F4,G4,A4,B4,C5,D5,E5,F5,G5,A5,B5,C6,D6,E6,F6 }

[Serializable]
public struct Beat
{
    public Pitch note;
    public float seconds;
    public Beat(Pitch p,float t) { note=p; seconds=t; }
}

public sealed class Cue
{
    public int well;
    public double launch, hit;
    public Track track;
    public string Report(BallSimulation s, double now) =>
        $"{(Pitch)well} start={launch:F4} expected={well} actual={s.Well} delta={(launch+s.Time-hit)*1000:F6} ms frame={(now-hit)*1000:F2} ms";
}

public static class Melody
{
    public static Beat[] Demo() => new [] {
        new Beat(Pitch.C4,0), new Beat(Pitch.E4,.25f), new Beat(Pitch.G4,.5f),
        new Beat(Pitch.F4,1), new Beat(Pitch.E4,1.25f), new Beat(Pitch.D4,1.5f), new Beat(Pitch.C4,2) };

    public static string Error(Beat[] beats, TrackBank bank)
    {
        if (beats == null || beats.Length == 0) return "Фраза пуста";
        foreach (var b in beats)
        {
            int w = (int)b.note;
            if (w < 1 || w > bank.groups.Length) return $"Нет ноты {b.note} на этом поле";
            if (!bank.Has(w)) return $"Нет треков для лунки {w}";
            if (!(b.seconds >= 0) || float.IsInfinity(b.seconds)) return "Проверьте время нот";
        }
        return null;
    }

    public static List<Cue> Plan(Beat[] beats, TrackBank bank)
    {
        var list = new List<Cue>();
        double delay = 0;
        foreach (var b in beats)
        {
            int w = (int)b.note;
            var options = bank.groups[w-1].tracks;
            var chosen = options[0];
            // Alternate short and long flights to demonstrate overtaking.
            foreach (var t in options)
                if (list.Count % 2 == 0 ? t.duration < chosen.duration : t.duration > chosen.duration)
                    chosen = t;
            double start = (double)b.seconds - chosen.duration;
            delay = Math.Max(delay, -start);
            list.Add(new Cue { well=w, track=chosen, launch=start, hit=b.seconds });
        }
        foreach (var c in list) { c.launch += delay; c.hit += delay; }
        list.Sort((a,b) => a.launch.CompareTo(b.launch));
        return list;
    }
}

public interface ISpawnFunction { int Pick(int index, int count); }
public class RoundRobin : ISpawnFunction
{
    public int Pick(int index,int count) => index % count + 1;
}
public class CustomQueue : ISpawnFunction
{
    public readonly List<Beat> steps = new List<Beat>();
    public int Pick(int index,int count) => (int)steps[index % steps.Count].note;

    // Each step stores its delay from the previous note in seconds.
    public Beat[] Phrase()
    {
        var result = steps.ToArray();
        float time = 0;
        for (int i = 0; i < result.Length; i++)
        {
            if (i > 0) time += result[i].seconds;
            result[i].seconds = time;
        }
        return result;
    }
}
public class RandomWell : ISpawnFunction
{
    readonly Random rng = new Random();
    public int Pick(int index,int count) => rng.Next(1,count+1);
}
