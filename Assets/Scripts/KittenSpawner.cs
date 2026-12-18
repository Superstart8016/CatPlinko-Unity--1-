using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class KittenSpawner : MonoBehaviour
{
    public enum DropMode { Queue, FreeFall, Random, Circle, Music }
    [SerializeField] PlinkoBoard board;
    [SerializeField] RectTransform kittens;
    [SerializeField] KittenRoute kittenPrefab;
    [SerializeField] DropMode mode;
    [SerializeField] PlinkoPhysicsBoard physicsBoard;
    [SerializeField] Beat[] phrase = Melody.Demo();
    readonly CustomQueue queue = new CustomQueue();
    readonly RoundRobin circle = new RoundRobin();
    readonly RandomWell random = new RandomWell();
    readonly List<KittenFall> flying = new List<KittenFall>();
    List<Cue> plan;
    int cursor, coat, pending;
    double origin, nextAuto;
    DropMode active;
    public event Action<int> Landed, Tone, Meow;
    public event Action QueueChanged;
    public bool Auto { get; private set; }
    public DropMode Mode => mode;
    public bool Music => mode == DropMode.Music;
    public bool Playing => plan != null;
    public bool CanUndoSelection => mode == DropMode.Queue && queue.numbers.Count > 0;
    public int SequenceLength => CanUndoSelection ? queue.numbers.Count :
        mode == DropMode.Queue || mode == DropMode.Circle ? board.WellCount : 0;
    public string Message { get; private set; }
    ISpawnFunction Strategy => mode == DropMode.Queue ? (ISpawnFunction)queue :
        mode == DropMode.Random ? (ISpawnFunction)random : circle;
    public int Upcoming(int offset) => Strategy.Pick(cursor + offset, board.WellCount);

    void Awake()
    {
        active = mode;
        physicsBoard.Prepare();
        Check();
    }

    void Check()
    {
        Message = Music ? Melody.Error(phrase, physicsBoard.Bank) : null;
        if (SequenceLength > 0 && !physicsBoard.Bank.Has(Upcoming(0)))
            Message = $"Нет треков для лунки {Upcoming(0)}";
    }

    void Clear()
    {
        foreach (var cat in flying) cat.Remove();
        flying.Clear();
        plan = null;
        Auto = false;
        cursor = 0;
    }

    public void SetMode(DropMode value)
    {
        if (active == DropMode.Music || value == DropMode.Music) Clear();
        mode = active = value;
        cursor = 0;
        physicsBoard.Prepare();
        Check();
        QueueChanged?.Invoke();
    }

    public void SelectWell(int number)
    {
        if (mode != DropMode.Queue) return;
        if (!CanUndoSelection) cursor = 0;
        queue.numbers.Add(number);
        Check();
        QueueChanged?.Invoke();
    }

    public void UndoWellSelection()
    {
        if (!CanUndoSelection) return;
        queue.numbers.RemoveAt(queue.numbers.Count - 1);
        cursor %= SequenceLength;
        Check();
        QueueChanged?.Invoke();
    }

    internal void ResizeBoard(int size)
    {
        Clear();
        board.SetSize(size);
        queue.numbers.RemoveAll(w => w > board.WellCount);
        physicsBoard.Prepare();
        Check();
    }

    public void Spawn() => Drop(Time.timeAsDouble);

    void Drop(double now)
    {
        physicsBoard.Prepare();
        Check();
        if (Music)
        {
            if (!Playing && Message == null)
            {
                plan = Melody.Plan(phrase, physicsBoard.Bank);
                pending = 0;
                origin = now;
            }
        }
        else if (mode == DropMode.FreeFall)
            Launch(physicsBoard.Field.Sample(UnityEngine.Random.value), now, null);
        else
        {
            int well = Upcoming(0);
            if (!physicsBoard.Bank.Has(well))
            {
                Message = $"Нет треков для лунки {well}";
                Auto = false;
            }
            else
            {
                var tracks = physicsBoard.Bank.groups[well-1].tracks;
                Launch(tracks[UnityEngine.Random.Range(0, tracks.Count)].x, now, null);
                if (SequenceLength > 0) cursor = (cursor+1) % SequenceLength;
                Check();
            }
        }
        QueueChanged?.Invoke();
    }

    void Launch(float x, double time, Cue cue)
    {
        var view = Instantiate(kittenPrefab, kittens, false);
        var rect = view.PreparePortrait(coat, physicsBoard.Field.radius * 2);
        coat = (coat+1) % kittenPrefab.CoatCount;
        flying.Add(physicsBoard.Launch(rect, x, time, cue));
    }

    public void ToggleAuto()
    {
        Auto = !Music && !Auto;
        nextAuto = Time.timeAsDouble + .2;
    }

    void Update()
    {
        if (active != mode) SetMode(mode);
        double now = Time.timeAsDouble;
        while (Auto && nextAuto <= now) { Drop(nextAuto); nextAuto += .2; }
        while (Playing && pending < plan.Count && origin + plan[pending].launch <= now)
        {
            var c = plan[pending++];
            Launch(c.track.x, origin + c.launch, c);
        }
        for (int i = flying.Count-1; i >= 0; i--)
        {
            var cat = flying[i];
            if (!cat.Advance(now)) continue;
            var s = cat.Simulation;
            if (cat.Note != null) Debug.Log(cat.Note.Report(s, now-origin));
            if (s.Result == Outcome.Landed)
            {
                Landed?.Invoke(s.Well);
                if (cat.Note != null) Tone?.Invoke(s.Well);
                else Meow?.Invoke(s.Well);
            }
            else Debug.LogWarning("Бросок завершён без попадания " + s.Result);
            cat.Remove();
            flying.RemoveAt(i);
        }
        if (Playing && pending == plan.Count && flying.Count == 0)
        {
            plan = null;
            QueueChanged?.Invoke();
        }
    }
}
