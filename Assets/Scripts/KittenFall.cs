using UnityEngine;

public sealed class KittenFall : MonoBehaviour
{
    RectTransform portrait;
    public BallSimulation Simulation { get; private set; }
    public double StartTime { get; private set; }
    public Cue Note { get; private set; }

    internal void Launch(RectTransform view, BallSimulation simulation, double time, Cue cue)
    {
        portrait = view;
        Simulation = simulation;
        StartTime = time;
        Note = cue;
        Advance(time);
    }

    internal bool Advance(double now)
    {
        Simulation.AdvanceTo(now - StartTime);
        portrait.anchoredPosition = new Vector2((float)Simulation.X, -(float)Simulation.Y);
        return Simulation.Result != Outcome.Flying;
    }

    internal void Remove()
    {
        Destroy(portrait.gameObject);
        Destroy(gameObject);
    }
}
