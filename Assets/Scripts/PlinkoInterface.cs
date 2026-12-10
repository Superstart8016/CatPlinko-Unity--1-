using UnityEngine;
using UnityEngine.UI;

public sealed class PlinkoInterface : MonoBehaviour
{
    [SerializeField] PlinkoBoard board;
    [SerializeField] KittenSpawner spawner;
    [SerializeField] InputField count;
    [SerializeField] Button undo, drop, automatic;
    [SerializeField] Text score;
    [SerializeField] Text[] chips;
    [SerializeField] Text queueHeading;
    [SerializeField] Color automaticEnabledColor = new Color32(71, 111, 85, 255);
    Button guidedMode, freeFallMode;
    Color automaticIdleColor;
    int landed;

    void Awake()
    {
        count.SetTextWithoutNotify(board.Bottom.ToString());
        count.onEndEdit.AddListener(ChangeBoard);
        undo.onClick.AddListener(spawner.UndoWellSelection);
        drop.onClick.AddListener(spawner.Spawn);
        automatic.onClick.AddListener(ToggleAuto);
        automaticIdleColor = automatic.targetGraphic.color;
        guidedMode = CreateModeButton("Ручная доводка", KittenSpawner.DropMode.Queue, 0);
        freeFallMode = CreateModeButton("Свободное падение", KittenSpawner.DropMode.FreeFall, -26);
        queueHeading.enabled = false;
    }

    void Start()
    {
        board.BindWellButtons(spawner);
        RefreshQueue();
        RefreshScore();
    }

    void OnEnable()
    {
        spawner.Landed += OnLanded;
        spawner.QueueChanged += RefreshQueue;
    }

    void OnDisable()
    {
        spawner.Landed -= OnLanded;
        spawner.QueueChanged -= RefreshQueue;
    }

    void ChangeBoard(string value)
    {
        if (int.TryParse(value, out int size) && size >= 3 && size <= 20 && size != board.Bottom)
        {
            spawner.ResizeBoard(size);
            landed = 0;
            RefreshScore();
            board.BindWellButtons(spawner);
            RefreshQueue();
        }
        count.SetTextWithoutNotify(board.Bottom.ToString());
    }

    Button CreateModeButton(string label, KittenSpawner.DropMode mode, float y)
    {
        var heading = queueHeading.rectTransform;
        var button = Instantiate(automatic, heading, false);
        button.name = label;
        var rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(.5f, 1);
        rect.sizeDelta = new Vector2(0, 24);
        rect.anchoredPosition = new Vector2(0, y);
        var caption = button.GetComponentInChildren<Text>();
        caption.text = label;
        caption.fontSize = 17;
        var captionRect = caption.rectTransform;
        captionRect.anchorMin = Vector2.zero;
        captionRect.anchorMax = Vector2.one;
        captionRect.offsetMin = Vector2.zero;
        captionRect.offsetMax = Vector2.zero;
        button.onClick.AddListener(() => spawner.SetMode(mode));
        return button;
    }

    void RefreshQueue()
    {
        spawner.RefreshGuides();
        guidedMode.targetGraphic.color = spawner.IsFreeFall ? automaticIdleColor : automaticEnabledColor;
        freeFallMode.targetGraphic.color = spawner.IsFreeFall ? automaticEnabledColor : automaticIdleColor;
        undo.gameObject.SetActive(!spawner.IsFreeFall);
        undo.interactable = spawner.CanUndoSelection;
        board.SetWellSelectionEnabled(!spawner.IsFreeFall);
        for (int i = 0; i < chips.Length; i++)
        {
            bool visible = i < spawner.SequenceLength;
            chips[i].transform.parent.gameObject.SetActive(visible);
            if (visible) chips[i].text = spawner.Upcoming(i).ToString();
        }
    }

    void ToggleAuto()
    {
        spawner.ToggleAuto();
        automatic.targetGraphic.color = spawner.Auto ? automaticEnabledColor : automaticIdleColor;
    }

    void OnLanded(int number)
    {
        board.RecordLanding(number);
        landed++;
        RefreshScore();
    }

    void RefreshScore() => score.text = $"Упало: {landed}";
}
