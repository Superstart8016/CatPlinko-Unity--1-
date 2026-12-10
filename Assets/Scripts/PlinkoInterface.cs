using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class PlinkoInterface : MonoBehaviour
{
    [SerializeField] GameObject setup, game;
    [SerializeField] PlinkoBoard board;
    [SerializeField] KittenSpawner spawner;
    [SerializeField] InputField count;
    [SerializeField] Button start, undo, drop, automatic;
    [SerializeField] Button[] numbers;
    [SerializeField] Text selection, range, status, score;
    [SerializeField] Text[] chips;
    [SerializeField] Text queueHeading;
    [SerializeField] Color automaticEnabledColor = new Color32(71, 111, 85, 255);
    readonly List<int> chosen = new List<int>();
    Color automaticIdleColor;
    bool valid;
    int landed;

    void Awake()
    {
        game.SetActive(false);
        setup.SetActive(true);
        count.SetTextWithoutNotify(board.Bottom.ToString());
        count.onValueChanged.AddListener(ChangeBoard);
        start.onClick.AddListener(Begin);
        undo.onClick.AddListener(Undo);
        drop.onClick.AddListener(spawner.Spawn);
        automatic.onClick.AddListener(ToggleAuto);
        automaticIdleColor = automatic.targetGraphic.color;
        for (int i = 0; i < numbers.Length; i++)
        {
            int number = i + 1;
            numbers[i].onClick.AddListener(() => Select(number));
        }
        ChangeBoard(count.text);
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
        valid = int.TryParse(value, out int size) && size >= 3 && size <= 20;
        if (valid) board.SetSize(size);
        for (int i = 0; i < numbers.Length; i++)
            numbers[i].gameObject.SetActive(valid && i < board.WellCount);
        ShowSelection();
    }

    void Select(int number)
    {
        chosen.Add(number);
        ShowSelection();
    }

    void Undo()
    {
        if (chosen.Count > 0) chosen.RemoveAt(chosen.Count - 1);
        ShowSelection();
    }

    void ShowSelection()
    {
        selection.text = chosen.Count == 0 ? "  Пока пусто" : "  " + string.Join("  ", chosen);
        var rect = selection.rectTransform;
        rect.sizeDelta = new Vector2(560, Mathf.Max(82, selection.preferredHeight + 8));
        rect.anchoredPosition = new Vector2(0, rect.sizeDelta.y - 82);
        bool fits = chosen.All(number => number <= board.WellCount);
        start.interactable = valid && fits;
        range.text = !valid ? "Введите число от 3 до 20" :
            fits ? "Доступно лунок: " + board.WellCount : "Уберите недоступные номера стрелкой";
    }

    void Begin()
    {
        if (!start.interactable || !setup.activeSelf) return;
        setup.SetActive(false);
        game.SetActive(true);
        spawner.Begin(chosen.Count == 0 ? Enumerable.Range(1, board.WellCount).ToArray() : chosen.ToArray());
    }

    void RefreshQueue()
    {
        queueHeading.text = spawner.IsFreeFall ? "Свободное падение" : "Очередь лунок";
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
        status.text = spawner.Auto ? "5 котиков/с" : "Ручная подача";
    }

    void OnLanded(int number)
    {
        board.Flash(number);
        score.text = "В лунках · " + ++landed;
    }
}
