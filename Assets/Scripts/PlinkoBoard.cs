using UnityEngine;
using System.Collections.Generic;

public sealed class PlinkoBoard : MonoBehaviour
{
    [SerializeField, Range(3, 20)] int bottom = 7;
    [SerializeField] RectTransform obstacles, wells, spawnPoint;
    [SerializeField] RectTransform pegPrefab;
    [SerializeField] PlinkoWell wellPrefab;

    PlinkoWell[] cups;
    readonly Dictionary<int, int> landingCounts = new Dictionary<int, int>();
    float Spacing => Mathf.Min(90, 548f / (bottom - 1));
    float RowHeight => Mathf.Min(63, 292f / (bottom - 2));
    float Top => (340 - RowHeight * (bottom - 2)) * .5f + 32;
    float Radius => Mathf.Min(5, Spacing * .069f);
    float WellY => Peg(bottom - 2, 0).y + 22;
    public int Bottom => bottom;
    public int WellCount => bottom - 2;
    public float KittenSize => Mathf.Min(33, Spacing * .42f);
    internal RectTransform Obstacles => obstacles;
    internal float PegSpacing => Spacing;
    internal float PegRadius => Radius;
    internal float PegRowSpacing => RowHeight;
    internal float BoardWidth => ((RectTransform)transform).rect.width;
    internal float WellTop => WellY;
    internal Vector2 SpawnPosition => spawnPoint.anchoredPosition;
    internal float GetWellCenter(int number) => WellX(number - 1);

    void Awake() => cups = wells.GetComponentsInChildren<PlinkoWell>();

    public void SetSize(int value)
    {
        if (value != bottom) Rebuild(value);
    }

    public void Rebuild(int value, bool recordUndo = false)
    {
#if UNITY_EDITOR
        if (recordUndo) UnityEditor.Undo.RecordObject(this, "Resize Plinko board");
#endif
        bottom = Mathf.Clamp(value, 3, 20);
        Clear(obstacles, recordUndo);
        Clear(wells, recordUndo);
        float diameter = Radius * 2;
        for (int row = 0; row < bottom - 1; row++)
        for (int col = 0; col < row + 2; col++)
        {
            var peg = Create(pegPrefab, obstacles);
            peg.anchoredPosition = Peg(row, col) * new Vector2(1, -1);
            peg.sizeDelta = Vector2.one * diameter;
            RecordInstance(peg.gameObject, recordUndo, peg);
        }

        cups = new PlinkoWell[WellCount];
        for (int i = 0; i < cups.Length; i++)
        {
            var cup = Create(wellPrefab, wells);
            var rect = (RectTransform)cup.transform;
            rect.anchoredPosition = new Vector2(WellX(i), -WellY);
            rect.sizeDelta = new Vector2(Spacing - 3, 44);
            cup.SetNumber(i + 1);
            RecordInstance(cup.gameObject, recordUndo, rect, cup.gameObject, cup.NumberLabel);
            cups[i] = cup;
        }
    }

    static void RecordInstance(GameObject instance, bool recordUndo, params UnityEngine.Object[] overrides)
    {
#if UNITY_EDITOR
        if (Application.isPlaying) return;
        foreach (var target in overrides)
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        if (recordUndo) UnityEditor.Undo.RegisterCreatedObjectUndo(instance, "Resize Plinko board");
#endif
    }

    static T Create<T>(T prefab, Transform parent) where T : Component
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
            return ((GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab.gameObject, parent)).GetComponent<T>();
#endif
        return Instantiate(prefab, parent, false);
    }

    static void Clear(Transform group, bool recordUndo)
    {
        for (int i = group.childCount - 1; i >= 0; i--)
        {
            var child = group.GetChild(i).gameObject;
            if (Application.isPlaying)
            {
                child.SetActive(false);
                child.transform.SetParent(null, false);
                Destroy(child);
            }
            else
            {
#if UNITY_EDITOR
                if (recordUndo)
                {
                    UnityEditor.Undo.DestroyObjectImmediate(child);
                    continue;
                }
#endif
                DestroyImmediate(child);
            }
        }
    }

    Vector2 Peg(int row, int column) => new Vector2(304 + (column - (row + 1) * .5f) * Spacing, Top + row * RowHeight);
    float WellX(int index) => Peg(bottom - 2, index + 1).x;

    public Vector2[] Route(int number)
    {
        int target = number - 1;
        var path = new Vector2[bottom + 1];
        int column = target + 1;
        for (int row = bottom - 2; row >= 0; row--)
        {
            path[row + 1] = Peg(row, column) - Vector2.up * (KittenSize * .34f + Radius);
            if (row > 0) column = UnityEngine.Random.Range(Mathf.Max(0, column - 1), Mathf.Min(row, column) + 1);
        }
        var origin = spawnPoint.anchoredPosition;
        path[0] = new Vector2(origin.x + UnityEngine.Random.Range(-Spacing * .5f, Spacing * .5f), -origin.y);
        path[bottom] = new Vector2(WellX(target), WellY + 34);
        return path;
    }

    public void RecordLanding(int number)
    {
        landingCounts.TryGetValue(number, out int count);
        landingCounts[number] = ++count;
        var cup = cups[number - 1];
        cup.SetLandingCount(count);
        cup.Flash();
    }

    internal void BindWellButtons(KittenSpawner spawner)
    {
        for (int i = 0; i < cups.Length; i++)
        {
            int number = i + 1;
            landingCounts.TryGetValue(number, out int count);
            cups[i].SetLandingCount(count);
            cups[i].BindSelection(number, spawner);
        }
    }

    internal void SetWellSelectionEnabled(bool enabled)
    {
        foreach (var cup in cups) cup.SetSelectionEnabled(enabled);
    }
}
