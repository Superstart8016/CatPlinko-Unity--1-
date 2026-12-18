using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class KittenSpawner : MonoBehaviour
{
    public enum DropMode
    {
        [InspectorName("Моя очередь")] Queue,
        [InspectorName("Свободное падение")] FreeFall,
        [InspectorName("Случайная лунка")] Random,
        [InspectorName("По кругу")] Circle
    }
    [SerializeField] PlinkoBoard board;
    [SerializeField] RectTransform kittens;
    [SerializeField] KittenRoute kittenPrefab;
    [SerializeField] DropMode mode;
    [SerializeField] PlinkoPhysicsBoard physicsBoard;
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
    public bool InQueue => mode == DropMode.Queue;
    public int Cursor => cursor;
    public Beat Step(int index) => queue.steps[index];
    public bool Playing => plan != null;
    public bool CanUndoSelection => InQueue && !Playing && queue.steps.Count > 0;
    public int SequenceLength => InQueue ? queue.steps.Count : mode == DropMode.Circle ? board.WellCount : 0;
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
        Message = InQueue && SequenceLength > 0 ? Melody.Error(queue.Phrase(), physicsBoard.Bank) : null;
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
        if (active == value) return;
        if (Playing) Clear();
        Auto = false;
        mode = active = value;
        cursor = 0;
        physicsBoard.Prepare();
        Check();
        QueueChanged?.Invoke();
    }

    public void SelectWell(int number)
    {
        if (!InQueue || Playing || number < 1 || number > board.WellCount) return;
        if (!CanUndoSelection) cursor = 0;
        queue.steps.Add(new Beat((Pitch)number, .5f));
        Check();
        QueueChanged?.Invoke();
    }

    public void UndoWellSelection()
    {
        if (!CanUndoSelection) return;
        queue.steps.RemoveAt(SequenceLength - 1);
        if (cursor >= SequenceLength) cursor = 0;
        Check();
        QueueChanged?.Invoke();
    }

    internal void ResizeBoard(int size)
    {
        Clear();
        board.SetSize(size);
        queue.steps.RemoveAll(step => (int)step.note > board.WellCount);
        physicsBoard.Prepare();
        Check();
    }

    public void ChangePause(int index, int ticks)
    {
        if (!InQueue || Playing || index <= 0 || index >= SequenceLength) return;
        var step = Step(index);
        step.seconds = Mathf.Clamp(Mathf.RoundToInt(step.seconds * 20) + ticks, 1, 200) / 20f;
        queue.steps[index] = step;
        QueueChanged?.Invoke();
    }

    public void PlayQueue()
    {
        if (!CanUndoSelection) return;
        physicsBoard.Prepare();
        Check();
        if (Message == null)
        {
            plan = Melody.Plan(queue.Phrase(), physicsBoard.Bank);
            pending = 0;
            origin = Time.timeAsDouble;
        }
        QueueChanged?.Invoke();
    }

    public void Spawn() => Drop(Time.timeAsDouble);

    void Drop(double now)
    {
        if (Playing || (InQueue && SequenceLength == 0)) return;
        physicsBoard.Prepare();
        Check();
        if (mode == DropMode.FreeFall)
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
        Auto = !InQueue && !Auto;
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
