using UnityEngine;
using UnityEngine.UI;

public sealed class PlinkoWell : MonoBehaviour
{
    [SerializeField] NeonGraphic face;
    [SerializeField] Text numberLabel, landingCountLabel;
    PlinkoNeonTheme theme;
    float remaining;
    int landingCount;
    Button selectionButton;
    internal Text NumberLabel => numberLabel;

    internal void ApplyTheme(PlinkoNeonTheme value)
    {
        theme = value;
        numberLabel.color = theme.Text;
        landingCountLabel.color = theme.Text;
        RefreshGlow(0);
    }

    public void SetNumber(int number)
    {
        gameObject.name = "Лунка " + number;
        numberLabel.text = number.ToString();
    }

    internal void BindSelection(int number, KittenSpawner spawner)
    {
        selectionButton = gameObject.AddComponent<Button>();
        selectionButton.targetGraphic = face;
        selectionButton.onClick.AddListener(() => spawner.SelectWell(number));
    }

    internal void SetSelectionEnabled(bool enabled)
    {
        face.raycastTarget = enabled;
        selectionButton.enabled = enabled;
    }

    internal void RecordLanding()
    {
        landingCountLabel.text = (++landingCount).ToString();
        remaining = .25f;
        RefreshGlow(1);
    }

    void Update()
    {
        if (remaining <= 0) return;
        remaining = Mathf.Max(0, remaining - Time.deltaTime);
        RefreshGlow(remaining * 4);
    }

    void RefreshGlow(float flash)
    {
        Color fill = Color.Lerp(theme.Surface, theme.Pink, flash * .28f);
        Color rim = Color.Lerp(theme.Neon, theme.Pink, flash);
        face.SetAppearance(fill, fill, rim, theme.Glow * Mathf.Lerp(.4f, 1.8f, flash));
    }
}
