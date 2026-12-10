using UnityEngine;
using UnityEngine.UI;

public sealed class PlinkoWell : MonoBehaviour
{
    [SerializeField] Image face;
    [SerializeField] Text numberLabel, landingCountLabel;
    [SerializeField] Color highlight = new Color32(108, 150, 79, 255);
    Color resting;
    float remaining;
    int landingCount;
    Button selectionButton;
    internal Text NumberLabel => numberLabel;

    void Awake() => resting = face.color;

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
        face.color = highlight;
    }

    void Update()
    {
        if (remaining <= 0) return;
        remaining = Mathf.Max(0, remaining - Time.deltaTime);
        face.color = Color.Lerp(resting, highlight, remaining * 4);
    }
}
