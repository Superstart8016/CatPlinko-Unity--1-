using UnityEngine;
using UnityEngine.UI;

public sealed class KittenRoute : MonoBehaviour
{
    [SerializeField] Image portrait;
    [SerializeField] Sprite[] coats;
    RectTransform rect;
    Vector2[] path;
    int step;
    float elapsed;

    public int Target { get; private set; }
    public int CoatCount => coats.Length;

    internal RectTransform PreparePortrait(int coat, float size)
    {
        var view = (RectTransform)transform;
        view.sizeDelta = Vector2.one * size;
        portrait.sprite = coats[coat];
        return view;
    }

    public void Launch(Vector2[] route, int target, int coat, float size)
    {
        path = route;
        Target = target;
        rect = PreparePortrait(coat, size);
        rect.anchoredPosition = new Vector2(path[0].x, -path[0].y);
    }

    float Duration => step == 0 ? .38f : step == path.Length - 2 ? .46f : .30f;

    public bool Advance(float dt)
    {
        elapsed += dt;
        while (step < path.Length - 1 && elapsed >= Duration)
        {
            elapsed -= Duration;
            step++;
        }
        if (step == path.Length - 1) return true;

        var a = path[step];
        var b = path[step + 1];
        float u = elapsed / Duration;
        var pos = Vector2.Lerp(a, b, u);
        float lift = (b.y - a.y) * (step == 0 ? 1 : 1.48f);
        pos.y -= lift * u * (1 - u);
        rect.anchoredPosition = new Vector2(pos.x, -pos.y);
        rect.localRotation = Quaternion.Euler(0, 0, -8 * Mathf.Sign(b.x - a.x) * Mathf.Sin(Mathf.PI * u));
        return false;
    }
}
