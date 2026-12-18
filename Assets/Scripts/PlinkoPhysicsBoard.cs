using UnityEngine;

public sealed class PlinkoPhysicsBoard : MonoBehaviour
{
    [SerializeField] PlinkoBoard board;
    [SerializeField] PlinkoNeonTheme theme;
    [SerializeField] KittenFall bodyPrefab;
    [SerializeField, Range(0, 1)] float spawnSpread = .95f;
    [SerializeField, Min(.1f)] float gravityScale = .85f;
    [SerializeField, Range(0, 1)] float bounciness = .8f;
    [SerializeField, HideInInspector] TrackBank bank;
    RectTransform guides;
    public Playfield Field { get; private set; }
    public TrackBank Bank => bank;

    Playfield Capture()
    {
        var layout = new BoardLayout(board.Bottom);
        var f = new Playfield
        {
            pegs = new PegData[board.Obstacles.childCount],
            wells = new float[board.WellCount], pitch = layout.Pitch,
            radius = layout.CatRadius, gravity = 981f * gravityScale, elasticity = bounciness,
            startX = board.SpawnPosition.x, startY = -board.SpawnPosition.y, spread = spawnSpread
        };
        for (int i = 0; i < f.pegs.Length; i++)
        {
            var peg = (RectTransform)board.Obstacles.GetChild(i);
            var p = peg.anchoredPosition;
            f.pegs[i] = new PegData(p.x, -p.y, peg.rect.width * .5f);
        }
        for (int i = 0; i < f.wells.Length; i++)
        {
            var well = (RectTransform)board.Wells.GetChild(i);
            f.wells[i] = well.anchoredPosition.x;
            if (i == 0) f.entry = -well.anchoredPosition.y;
        }
        return f;
    }

    public void Prepare(bool force = false)
    {
        var geometry = Capture();
        string key = Hash128.Compute("v1/" + JsonUtility.ToJson(geometry)).ToString();
        if (!force && Field != null && bank.key == key) return;
        Field = geometry;
        if (force || bank == null || bank.key != key || bank.groups == null ||
            bank.groups.Length != geometry.wells.Length)
        {
            bank = TrackBaker.Bake(geometry, key);
            Debug.Log(bank.Report, this);
        }
        if (!Application.isPlaying) return;
        if (guides) Destroy(guides.gameObject);
        guides = new GameObject("Ограничители", typeof(RectTransform)).GetComponent<RectTransform>();
        guides.SetParent(board.transform, false);
        guides.anchorMin = guides.anchorMax = guides.pivot = Vector2.up;
        guides.anchoredPosition = Vector2.zero;
        guides.SetAsFirstSibling();
        DrawSide((float)Field.Left - Field.radius);
        DrawSide((float)Field.Right + Field.radius);
    }

    void DrawSide(float x)
    {
        var line = new GameObject("Граница", typeof(RectTransform), typeof(NeonGraphic)).GetComponent<NeonGraphic>();
        var rect = line.rectTransform;
        rect.SetParent(guides, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
        rect.anchorMin = rect.anchorMax = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -Field.startY);
        rect.sizeDelta = new Vector2(2, Field.entry - Field.startY);
        line.SetGeometry(NeonGraphic.Shape.Panel, .5f, 0, 7);
        line.SetAppearance(theme.Neon, theme.Neon, theme.Neon, theme.Glow * .65f);
        line.raycastTarget = false;
    }

    internal KittenFall Launch(RectTransform view, float x, double time, Cue cue)
    {
        var body = Instantiate(bodyPrefab, transform, false);
        body.Launch(view, new BallSimulation(Field, x), time, cue);
        return body;
    }
}
