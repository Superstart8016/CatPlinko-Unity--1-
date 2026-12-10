using UnityEngine;
using UnityEngine.UI;

public sealed class PlinkoNeonTheme : MonoBehaviour
{
    [SerializeField] Graphic backdrop;
    [SerializeField] Image field;
    [SerializeField] Color background = new Color32(16, 9, 31, 255);
    [SerializeField] Color surface = new Color32(27, 16, 48, 255);
    [SerializeField] Color text = new Color32(245, 238, 255, 255);
    [SerializeField] Color neon = new Color32(168, 106, 255, 255);
    [SerializeField] Color pink = new Color32(255, 75, 227, 255);
    [SerializeField] Color accentStart = new Color32(94, 37, 195, 255);
    [SerializeField] Color textOnAccent = new Color32(16, 9, 31, 255);
    [SerializeField] Color undoColor = new Color32(255, 103, 138, 255);
    [SerializeField, Range(0, 1)] float glow = .4f;

    internal Color Text => text;
    internal Color Neon => neon;
    internal Color Pink => pink;
    internal Color Surface => surface;
    internal float Glow => glow;

    internal void Apply()
    {
        backdrop.color = background;
        foreach (var label in GetComponentsInChildren<Text>(true)) label.color = text;
        field.enabled = false;
        var frame = AddGraphic(field.rectTransform);
        frame.SetGeometry(NeonGraphic.Shape.Panel, 11, 1.5f, 10);
        frame.SetAppearance(surface, surface, neon, glow * .55f);
    }

    internal NeonGraphic StyleControl(Selectable control, bool primary = false)
    {
        var original = control.targetGraphic;
        var graphic = AddGraphic((RectTransform)control.transform);
        graphic.raycastTarget = true;
        graphic.SetGeometry(NeonGraphic.Shape.Panel, 11, 1.5f, primary ? 10 : 8);
        original.enabled = false;
        control.targetGraphic = graphic;
        if (primary)
        {
            graphic.SetAppearance(accentStart, pink, pink, glow);
            var label = control.GetComponentInChildren<Text>();
            label.color = text;
            var shadow = label.gameObject.AddComponent<Outline>();
            shadow.effectColor = textOnAccent;
            shadow.effectDistance = new Vector2(1, -1.5f);
        }
        else SetActive(graphic, false);
        return graphic;
    }

    internal void SetActive(NeonGraphic graphic, bool active)
    {
        Color fill = active ? Color.Lerp(surface, neon, .23f) : surface;
        graphic.SetAppearance(fill, fill, active ? neon : Color.Lerp(surface, neon, .62f),
            active ? glow : glow * .25f);
    }

    internal void StyleUndo(Button button)
    {
        var graphic = StyleControl(button);
        graphic.SetAppearance(surface, surface, undoColor, glow * .35f);
        button.GetComponentInChildren<Text>().color = undoColor;
    }

    internal void StyleChip(Text label, bool next)
    {
        var parent = (RectTransform)label.transform.parent;
        parent.GetComponent<Graphic>().enabled = false;
        var chip = AddGraphic(parent);
        chip.SetGeometry(NeonGraphic.Shape.Panel, 7, 1, 5);
        SetActive(chip, next);
    }

    static NeonGraphic AddGraphic(RectTransform parent)
    {
        var element = new GameObject("Neon", typeof(RectTransform), typeof(NeonGraphic));
        var graphic = element.GetComponent<NeonGraphic>();
        var rect = graphic.rectTransform;
        rect.SetParent(parent, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        graphic.raycastTarget = false;
        return graphic;
    }
}
