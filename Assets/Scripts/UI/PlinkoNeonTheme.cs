using UnityEngine;
using UnityEngine.UI;

public sealed class PlinkoNeonTheme : MonoBehaviour
{
    [SerializeField] Graphic backdrop;
    [SerializeField] Image field;
    [SerializeField] NeonGraphic frame;
    [SerializeField] Color background = new Color32(16, 9, 31, 255);
    [SerializeField] Color surface = new Color32(27, 16, 48, 255);
    [SerializeField] Color text = new Color32(245, 238, 255, 255);
    [SerializeField] Color neon = new Color32(168, 106, 255, 255);
    [SerializeField] Color pink = new Color32(255, 75, 227, 255);
    [SerializeField] Color undoColor = new Color32(255, 103, 138, 255);
    [SerializeField, Range(0, 1)] float glow = .4f;

    internal Color Text => text;
    internal Color Neon => neon;
    internal Color Pink => pink;
    internal Color Surface => surface;
    internal float Glow => glow;

    internal void Apply(Text undoLabel)
    {
        backdrop.color = background;
        foreach (var label in GetComponentsInChildren<Text>(true)) label.color = text;
        field.enabled = false;
        undoLabel.color = undoColor;
        frame.SetGeometry(NeonGraphic.Shape.Panel, 11, 1.5f, 10);
        frame.SetAppearance(surface, surface, neon, glow * .55f);
    }

    internal void SetActive(NeonGraphic graphic, bool active)
    {
        Color fill = active ? Color.Lerp(surface, neon, .23f) : surface;
        graphic.SetAppearance(fill, fill, active ? neon : Color.Lerp(surface, neon, .62f),
            active ? glow : glow * .25f);
    }
}
