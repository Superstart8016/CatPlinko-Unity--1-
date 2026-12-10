using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class KittenSpawner : MonoBehaviour
{
    public enum DropMode
    {
        [InspectorName("По очереди")] Queue,
        [InspectorName("Свободное падение")] FreeFall
    }

    [SerializeField] PlinkoBoard board;
    [SerializeField] RectTransform kittens;
    [SerializeField] KittenRoute kittenPrefab;
    [SerializeField] DropMode mode;
    [SerializeField] PlinkoPhysicsBoard physicsBoard;
    readonly List<KittenRoute> flying = new List<KittenRoute>();
    readonly List<int> selectedWells = new List<int>();
    int cursor, coat;
    float timer;
    DropMode displayedMode;

    public event Action<int> Landed;
    public event Action QueueChanged;
    public bool Auto { get; private set; }
    public bool IsFreeFall => mode == DropMode.FreeFall;
    internal void RefreshGuides() => physicsBoard.SetGuidesVisible(IsFreeFall);
    public bool CanUndoSelection => !IsFreeFall && selectedWells.Count > 0;
    int TargetCount => selectedWells.Count > 0 ? selectedWells.Count : board.WellCount;
    public int SequenceLength => IsFreeFall ? 0 : TargetCount;

    public int Upcoming(int offset)
    {
        int index = (cursor + offset) % TargetCount;
        return selectedWells.Count > 0 ? selectedWells[index] : index + 1;
    }

    public void SetMode(DropMode value)
    {
        mode = displayedMode = value;
        QueueChanged?.Invoke();
    }

    public void SelectWell(int number)
    {
        if (IsFreeFall || number < 1 || number > board.WellCount) return;
        if (selectedWells.Count == 0) cursor = 0;
        selectedWells.Add(number);
        QueueChanged?.Invoke();
    }

    public void UndoWellSelection()
    {
        if (!CanUndoSelection) return;
        selectedWells.RemoveAt(selectedWells.Count - 1);
        if (cursor >= selectedWells.Count) cursor = 0;
        QueueChanged?.Invoke();
    }

    internal void ResizeBoard(int size)
    {
        foreach (var kitten in flying)
        {
            kitten.gameObject.SetActive(false);
            Destroy(kitten.gameObject);
        }
        flying.Clear();
        physicsBoard.Clear();
        board.SetSize(size);
        selectedWells.RemoveAll(number => number > board.WellCount);
        cursor = 0;
    }

    void Awake()
    {
        coat = UnityEngine.Random.Range(0, kittenPrefab.CoatCount);
        displayedMode = mode;
    }

    public void Spawn()
    {
        var kitten = Instantiate(kittenPrefab, kittens, false);
        int nextCoat = coat;
        coat = (coat + 1) % kittenPrefab.CoatCount;
        if (IsFreeFall)
        {
            physicsBoard.Spawn(kitten.PreparePortrait(nextCoat, physicsBoard.KittenSize), ReportLanding);
            return;
        }
        int target = Upcoming(0);
        cursor = (cursor + 1) % TargetCount;
        kitten.Launch(board.Route(target), target, nextCoat, board.KittenSize);
        flying.Add(kitten);
        QueueChanged?.Invoke();
    }

    public void ToggleAuto()
    {
        Auto = !Auto;
        timer = 0;
    }

    void Update()
    {
        if (displayedMode != mode)
        {
            displayedMode = mode;
            QueueChanged?.Invoke();
        }
        float remaining = Time.deltaTime;
        if (Auto)
        {
            const float interval = .2f;
            while (remaining >= interval - timer)
            {
                float untilSpawn = interval - timer;
                AdvanceAll(untilSpawn);
                remaining -= untilSpawn;
                timer = 0;
                Spawn();
            }
            timer += remaining;
        }
        AdvanceAll(remaining);
    }

    void AdvanceAll(float dt)
    {
        int finished = 0;
        foreach (var kitten in flying)
        {
            if (!kitten.Advance(dt)) continue;
            ReportLanding(kitten.Target);
            Destroy(kitten.gameObject);
            finished++;
        }
        flying.RemoveRange(0, finished);
    }

    void ReportLanding(int number) => Landed?.Invoke(number);
}
