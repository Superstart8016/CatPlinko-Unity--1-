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
    [SerializeField] PlinkoNeonTheme theme;
    [SerializeField] NeonGraphic autoGraphic;
    [SerializeField] Button freeFallButton, queueButton;
    [SerializeField] Button previous, next, minus, plus;
    [SerializeField] Text pause;
    int selected, first, lastCount;
    [SerializeField] Text status;
    int landed;

    void Awake()
    {
        theme.Apply(undo.GetComponentInChildren<Text>(true));
        count.SetTextWithoutNotify(board.Bottom.ToString());
        count.onEndEdit.AddListener(ChangeBoard);
        undo.onClick.AddListener(spawner.UndoWellSelection);
        drop.onClick.AddListener(spawner.Spawn);
        automatic.onClick.AddListener(ToggleAuto);
        freeFallButton.onClick.AddListener(() => spawner.SetMode(KittenSpawner.DropMode.FreeFall));
        queueButton.onClick.AddListener(() => spawner.SetMode(KittenSpawner.DropMode.Queue));
        previous.onClick.AddListener(() => Select(first - 1));
        next.onClick.AddListener(() => Select(first + chips.Length));
        minus.onClick.AddListener(() => spawner.ChangePause(selected, -1));
        plus.onClick.AddListener(() => spawner.ChangePause(selected, 1));
        for (int i = 0; i < chips.Length; i++)
        {
            int slot = i;
            chips[i].transform.parent.GetComponent<Button>().onClick.AddListener(() => Select(first + slot));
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
        theme.SetActive((NeonGraphic)freeFallButton.targetGraphic, spawner.Mode == KittenSpawner.DropMode.FreeFall);
        theme.SetActive((NeonGraphic)queueButton.targetGraphic, queue);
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
        pause.gameObject.SetActive(n > 0);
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
