using UnityEngine;

public sealed class PlinkoPhysicsBoard : MonoBehaviour
{
    [SerializeField] PlinkoBoard board;
    [SerializeField] KittenFall bodyPrefab;
    [SerializeField, Range(0, 1)] float spawnSpread = .95f;
    [SerializeField, Min(.1f)] float gravityScale = .85f;
    [SerializeField, Range(0, 1)] float bounciness = .8f;
    [SerializeField, HideInInspector] TrackBank bank;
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
        f.BuildGuides(layout);
        return f;
    }

    public void Prepare(bool force = false)
    {
        var geometry = Capture();
        string key = Hash128.Compute("v5/" + JsonUtility.ToJson(geometry)).ToString();
        if (!force && Field != null && bank.key == key) return;
        Field = geometry;
        if (force || bank == null || bank.key != key || bank.groups == null ||
            bank.groups.Length != geometry.wells.Length)
        {
            bank = TrackBaker.Bake(geometry, key);
            Debug.Log(bank.Report, this);
        }
    }

    internal KittenFall Launch(RectTransform view, float x, double time, Cue cue)
    {
        var body = Instantiate(bodyPrefab, view, false);
        body.Launch(view, new BallSimulation(Field, x), time, cue);
        return body;
    }
}
