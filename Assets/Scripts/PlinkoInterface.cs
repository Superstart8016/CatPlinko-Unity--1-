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
    NeonGraphic freeTab, queueTab;
    Button previous, next, minus, plus;
    Text pause;
    int selected, first, lastCount;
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
        freeTab = Control("Свободное падение", 2, 0, 296, () => spawner.SetMode(KittenSpawner.DropMode.FreeFall)).GetComponentInChildren<NeonGraphic>();
        queueTab = Control("Моя очередь", 310, 0, 296, () => spawner.SetMode(KittenSpawner.DropMode.Queue)).GetComponentInChildren<NeonGraphic>();
        previous = Control("‹", 2, 46, 36, () => Select(first - 1));
        next = Control("›", 498, 46, 36, () => Select(first + chips.Length));
        minus = Control("−", 200, 609, 40, () => spawner.ChangePause(selected, -1));
        plus = Control("+", 566, 609, 40, () => spawner.ChangePause(selected, 1));
        ((RectTransform)undo.transform).anchoredPosition = new Vector2(557, -49);
        queueHeading.enabled = false;
        status = Instantiate(queueHeading, queueHeading.transform.parent, false);
        status.rectTransform.sizeDelta = new Vector2(590, 34);
        status.alignment = TextAnchor.MiddleCenter;
        status.fontSize = 18;
        status.raycastTarget = false;
        pause = Instantiate(status, status.transform.parent, false);
        pause.rectTransform.anchoredPosition = new Vector2(242, -612);
        pause.rectTransform.sizeDelta = new Vector2(322, 34);
        autoGraphic = theme.StyleControl(automatic);
        theme.StyleControl(drop, true);
        theme.StyleControl(count);
        theme.StyleUndo(undo);
        for (int i = 0; i < chips.Length; i++)
        {
            int slot = i;
            var chip = chips[i];
            var rect = (RectTransform)chip.transform.parent;
            rect.anchoredPosition = new Vector2(44 + 64 * i, -47);
            rect.sizeDelta = new Vector2(59, 39);
            chip.rectTransform.sizeDelta = rect.sizeDelta;
            chip.alignment = TextAnchor.MiddleCenter;
            chip.fontSize = 15;
            chip.raycastTarget = true;
            theme.StyleChip(chip, false);
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Select(first + slot));
        }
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

    Button Control(string label, float x, float y, float width, UnityEngine.Events.UnityAction click)
    {
        var button = Instantiate(automatic, queueHeading.transform.parent, false);
        button.name = label;
        var rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(width, 40);
        rect.anchoredPosition = new Vector2(x, -y);
        var caption = button.GetComponentInChildren<Text>();
        caption.text = label;
        caption.fontSize = 15;
        caption.resizeTextForBestFit = true;
        caption.resizeTextMinSize = 11;
        caption.resizeTextMaxSize = 20;
        var captionRect = caption.rectTransform;
        captionRect.anchorMin = Vector2.zero;
        captionRect.anchorMax = Vector2.one;
        captionRect.offsetMin = Vector2.zero;
        captionRect.offsetMax = Vector2.zero;
        button.onClick.AddListener(click);
        theme.StyleControl(button);
        return button;
    }

    void Select(int index)
    {
        selected = index;
        RefreshQueue();
    }

    void RefreshQueue()
    {
        bool queue = spawner.InQueue;
        bool edit = queue && !spawner.Playing;
        int n = queue ? spawner.SequenceLength : 0;
        if (n > lastCount) selected = n - 1;
        lastCount = n;
        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, n - 1));
        first = selected / chips.Length * chips.Length;
        theme.SetActive(freeTab, spawner.Mode == KittenSpawner.DropMode.FreeFall);
        theme.SetActive(queueTab, queue);
        previous.gameObject.SetActive(n > chips.Length);
        next.gameObject.SetActive(n > chips.Length);
        previous.interactable = first > 0;
        next.interactable = first + chips.Length < n;
        status.enabled = n == 0;
        status.text = spawner.Message ?? (queue ? "Нажимайте на лунки, чтобы добавить ноты" :
            spawner.Mode == KittenSpawner.DropMode.Circle ? $"По кругу · следующая лунка {spawner.Upcoming(0)}" :
            spawner.Mode == KittenSpawner.DropMode.Random ? "Случайная лунка" : "Свободное падение");
        status.rectTransform.sizeDelta = new Vector2(queue ? 540 : 590, 34);
        undo.gameObject.SetActive(queue);
        undo.interactable = spawner.CanUndoSelection;
        board.SetWellSelectionEnabled(edit);
        automatic.GetComponentInChildren<Text>().text = queue ? (spawner.Playing ? "Играет…" : "Сыграть") : "Автоподача ×5";
        automatic.interactable = !queue || (edit && n > 0 && spawner.Message == null);
        theme.SetActive(autoGraphic, spawner.Auto || spawner.Playing);
        drop.interactable = !queue || (edit && n > 0);
        score.resizeTextForBestFit = true;
        score.resizeTextMaxSize = score.fontSize;
        score.rectTransform.sizeDelta = new Vector2(queue ? 195 : 608, 39);
        pause.enabled = n > 0;
        bool adjust = edit && selected > 0;
        minus.gameObject.SetActive(adjust);
        plus.gameObject.SetActive(adjust);
        pause.text = spawner.Message ?? (spawner.Playing ? "Звучит мелодия" : selected == 0 ?
            "У первой ноты нет паузы" :
            $"Пауза перед №{selected + 1}  ·  {spawner.Step(selected).seconds:F2} с");
        for (int i = 0; i < chips.Length; i++)
        {
            int index = first + i;
            var chip = chips[i];
            chip.transform.parent.gameObject.SetActive(index < n);
            if (index >= n) continue;
            var note = spawner.Step(index).note;
            chip.text = $"{(int)note} {note}";
            chip.color = index == spawner.Cursor ? theme.Pink : theme.Text;
            theme.SetActive(chip.transform.parent.GetComponentInChildren<NeonGraphic>(), index == selected);
        }
    }

    void ToggleAuto()
    {
        if (spawner.InQueue) spawner.PlayQueue();
        else spawner.ToggleAuto();
        RefreshQueue();
    }

    void OnLanded(int number)
    {
        board.RecordLanding(number);
        landed++;
        RefreshScore();
    }

    void RefreshScore() => score.text = $"Упало: {landed}";
}
