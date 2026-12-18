using UnityEngine;

public sealed class PlinkoBoard : MonoBehaviour
{
    [SerializeField, Range(3, 20)] int bottom = 7;
    [SerializeField] RectTransform obstacles, wells, spawnPoint;
    [SerializeField] RectTransform pegPrefab;
    [SerializeField] RectTransform boundaries;
    [SerializeField] NeonGraphic boundaryPrefab;
    [SerializeField] PlinkoWell wellPrefab;

    PlinkoWell[] cups;
    BoardLayout Layout => new BoardLayout(bottom);
    float Spacing => Layout.Pitch;
    float Radius => Layout.Radius;
    float WellY => Layout.Entry;
    public int Bottom => bottom;
    public int WellCount => bottom - 2;
    internal RectTransform Obstacles => obstacles;
    internal RectTransform Wells => wells;
    internal Vector2 SpawnPosition => spawnPoint.anchoredPosition;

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
        RebuildBoundaries(recordUndo);
    }

    public void RebuildBoundaries(bool recordUndo = false)
    {
        Clear(boundaries, recordUndo);
        var geometry = new Playfield();
        geometry.BuildGuides(Layout);
        DrawSide(geometry.left, "Left", recordUndo);
        DrawSide(geometry.right, "Right", recordUndo);
    }

    void DrawSide(RailPoint[] points, string side, bool recordUndo)
    {
        for (int i = 1; i < points.Length; i++)
        {
            var line = Create(boundaryPrefab, boundaries);
            line.name = $"{side} {i:00}";
            var rect = line.rectTransform;
            var a = points[i-1];
            var b = points[i];
            var delta = new Vector2(b.x-a.x, a.y-b.y);
            rect.anchoredPosition = new Vector2(a.x, -a.y) + delta*.5f;
            rect.sizeDelta = new Vector2(delta.magnitude, 2);
            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x)*Mathf.Rad2Deg);
            RecordInstance(line.gameObject, recordUndo, rect, line.gameObject);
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

    Vector2 Peg(int row, int column) => new Vector2(Layout.X(row, column), Layout.Y(row));
    float WellX(int index) => Layout.X(bottom - 2, index + 1);

    public void RecordLanding(int number) => cups[number - 1].RecordLanding();

    internal void BindVisuals(KittenSpawner spawner, PlinkoNeonTheme theme)
    {
        foreach (RectTransform segment in boundaries)
            segment.GetComponent<NeonGraphic>().SetAppearance(theme.Neon, theme.Neon, theme.Neon, theme.Glow * .65f);
        foreach (RectTransform peg in obstacles)
            peg.GetComponent<NeonGraphic>().SetAppearance(theme.Neon, theme.Neon, theme.Neon, theme.Glow);
        for (int i = 0; i < cups.Length; i++)
        {
            cups[i].ApplyTheme(theme);
            cups[i].BindSelection(i + 1, spawner);
        }
    }

    internal void SetWellSelectionEnabled(bool enabled)
    {
        foreach (var cup in cups) cup.SetSelectionEnabled(enabled);
    }
}
