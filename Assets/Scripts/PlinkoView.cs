using UnityEngine;
using UnityEngine.UI;

internal sealed class PlinkoView
{
    internal static readonly Color Ink = new Color32(16, 21, 29, 255);
    internal static readonly Color Panel = new Color32(26, 34, 43, 255);
    internal static readonly Color Slate = new Color32(46, 60, 69, 255);
    internal static readonly Color Lime = new Color32(210, 248, 135, 255);
    internal static readonly Color Light = new Color32(232, 241, 238, 255);
    readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    internal RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    internal Image Image(Transform parent, string name, float x, float y, float w, float h, Color color, Sprite sprite = null)
    {
        var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    internal Text Label(Transform parent, string value, float x, float y, float w, float h, int size, bool center = false)
    {
        var text = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = Light;
        text.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    internal Button Button(Transform parent, string title, float x, float y, float w, float h,
                           Color color, UnityEngine.Events.UnityAction click)
    {
        var face = Image(parent, title, x, y, w, h, color);
        face.raycastTarget = true;
        var button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.onClick.AddListener(click);
        Label(face.transform, title, 0, 0, w, h, 22, true).color = color == Lime ? Ink : Light;
        return button;
    }
}
