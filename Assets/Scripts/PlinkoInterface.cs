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
    [SerializeField] PlinkoNeonTheme theme;
    NeonGraphic guidedMode, freeFallMode, autoGraphic;
    int landed;

    void Awake()
    {
        theme.Apply();
        count.SetTextWithoutNotify(board.Bottom.ToString());
        count.onEndEdit.AddListener(ChangeBoard);
        undo.onClick.AddListener(spawner.UndoWellSelection);
        drop.onClick.AddListener(spawner.Spawn);
        automatic.onClick.AddListener(ToggleAuto);
        guidedMode = CreateModeButton("По очереди", KittenSpawner.DropMode.Queue, 2);
        freeFallMode = CreateModeButton("Свободное падение", KittenSpawner.DropMode.FreeFall, 310);
        autoGraphic = theme.StyleControl(automatic);
        theme.StyleControl(drop, true);
        theme.StyleControl(count);
        theme.StyleUndo(undo);
        for (int i = 0; i < chips.Length; i++) theme.StyleChip(chips[i], i == 0);
    }

    void Start()
    {
        board.BindVisuals(spawner, theme);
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
            board.BindVisuals(spawner, theme);
            RefreshQueue();
        }
        count.SetTextWithoutNotify(board.Bottom.ToString());
    }

    NeonGraphic CreateModeButton(string label, KittenSpawner.DropMode mode, float x)
    {
        var button = Instantiate(automatic, queueHeading.transform.parent, false);
        button.name = label;
        var rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(296, 40);
        rect.anchoredPosition = new Vector2(x, 0);
        var caption = button.GetComponentInChildren<Text>();
        caption.text = label;
        caption.fontSize = 20;
        var captionRect = caption.rectTransform;
        captionRect.anchorMin = Vector2.zero;
        captionRect.anchorMax = Vector2.one;
        captionRect.offsetMin = Vector2.zero;
        captionRect.offsetMax = Vector2.zero;
        button.onClick.AddListener(() => spawner.SetMode(mode));
        return theme.StyleControl(button);
    }

    void RefreshQueue()
    {
        spawner.RefreshGuides();
        theme.SetActive(guidedMode, !spawner.IsFreeFall);
        theme.SetActive(freeFallMode, spawner.IsFreeFall);
        queueHeading.enabled = !spawner.IsFreeFall;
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
        theme.SetActive(autoGraphic, spawner.Auto);
    }

    void OnLanded(int number)
    {
        board.RecordLanding(number);
        landed++;
        RefreshScore();
    }

    void RefreshScore() => score.text = $"Упало: {landed}";
}
