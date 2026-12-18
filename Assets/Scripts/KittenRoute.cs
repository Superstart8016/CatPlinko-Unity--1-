using UnityEngine;
using UnityEngine.UI;

public sealed class KittenRoute : MonoBehaviour
{
    [SerializeField] Image portrait;
    [SerializeField] Sprite[] coats;
    public int CoatCount => coats.Length;

    internal RectTransform PreparePortrait(int coat, float size)
    {
        var view = (RectTransform)transform;
        view.sizeDelta = Vector2.one * size;
        portrait.sprite = coats[coat];
        return view;
    }
}
