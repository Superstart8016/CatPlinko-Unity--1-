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
    NeonGraphic autoGraphic;
    readonly NeonGraphic[] modes = new NeonGraphic[5];
    Text status;
    int landed;

    void Awake()
    {
        theme.Apply();
        count.SetTextWithoutNotify(board.Bottom.ToString());
        count.onEndEdit.AddListener(ChangeBoard);
        undo.onClick.AddListener(spawner.UndoWellSelection);
        drop.onClick.AddListener(spawner.Spawn);
        automatic.onClick.AddListener(ToggleAuto);
        string[] labels = { "Моя очередь", "Свободное падение", "Случайная лунка", "По кругу", "Мелодия" };
        int[] widths = { 119, 158, 143, 79, 85 };
        int left = 2;
        for (int i = 0; i < labels.Length; i++)
        {
            modes[i] = CreateModeButton(labels[i], (KittenSpawner.DropMode)i, left, widths[i]);
            left += widths[i] + 5;
        }
        status = Instantiate(queueHeading, queueHeading.transform.parent, false);
        status.rectTransform.sizeDelta = new Vector2(590, 34);
        status.alignment = TextAnchor.MiddleCenter;
        status.fontSize = 18;
        status.raycastTarget = false;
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

    NeonGraphic CreateModeButton(string label, KittenSpawner.DropMode mode, float x, float width)
    {
        var button = Instantiate(automatic, queueHeading.transform.parent, false);
        button.name = label;
        var rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(width, 40);
        rect.anchoredPosition = new Vector2(x, 0);
        var caption = button.GetComponentInChildren<Text>();
        caption.text = label;
        caption.fontSize = 15;
        caption.resizeTextForBestFit = true;
        caption.resizeTextMinSize = 11;
        caption.resizeTextMaxSize = 15;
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
        for (int i = 0; i < modes.Length; i++) theme.SetActive(modes[i], i == (int)spawner.Mode);
        bool queue = spawner.Mode == KittenSpawner.DropMode.Queue;
        bool preview = spawner.SequenceLength > 0 && spawner.Message == null;
        queueHeading.enabled = preview;
        status.enabled = !preview;
        status.text = spawner.Message ?? (spawner.Music ? (spawner.Playing ? "Звучит мелодия" : "Гамма от до первой октавы") :
            spawner.Mode == KittenSpawner.DropMode.Random ? "Случайная лунка" : "Свободное падение");
        undo.gameObject.SetActive(queue);
        status.rectTransform.sizeDelta = new Vector2(queue ? 440 : 590, 34);
        undo.interactable = spawner.CanUndoSelection;
        board.SetWellSelectionEnabled(queue);
        automatic.gameObject.SetActive(!spawner.Music);
        theme.SetActive(autoGraphic, spawner.Auto);
        drop.GetComponentInChildren<Text>().text = spawner.Music ? "Сыграть" : "Бросить котика";
        drop.interactable = !spawner.Music || (!spawner.Playing && spawner.Message == null);
        ((RectTransform)drop.transform).sizeDelta = new Vector2(spawner.Music ? 608 : 296, 54);
        for (int i = 0; i < chips.Length; i++)
        {
            bool visible = preview && i < spawner.SequenceLength;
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
