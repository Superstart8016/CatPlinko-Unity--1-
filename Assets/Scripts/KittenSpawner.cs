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
    int[] sequence;
    int cursor, coat;
    float timer;
    DropMode displayedMode;

    public event Action<int> Landed;
    public event Action QueueChanged;
    public bool Auto { get; private set; }
    public bool IsFreeFall => mode == DropMode.FreeFall;
    public int SequenceLength => IsFreeFall ? 0 : sequence.Length;
    public int Upcoming(int offset) => sequence[(cursor + offset) % sequence.Length];

    void Awake() => coat = UnityEngine.Random.Range(0, kittenPrefab.CoatCount);

    public void Begin(int[] targets)
    {
        sequence = targets;
        displayedMode = mode;
        QueueChanged?.Invoke();
    }

    public void Spawn()
    {
        if (sequence == null) return;
        var kitten = Instantiate(kittenPrefab, kittens, false);
        int nextCoat = coat;
        coat = (coat + 1) % kittenPrefab.CoatCount;
        if (IsFreeFall)
        {
            physicsBoard.Spawn(kitten.PreparePortrait(nextCoat, physicsBoard.KittenSize), ReportLanding);
            return;
        }
        int target = Upcoming(0);
        cursor = (cursor + 1) % sequence.Length;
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
        if (sequence != null && displayedMode != mode)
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
