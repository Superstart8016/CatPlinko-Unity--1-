using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static PlinkoView;

public sealed class CatPlinko : MonoBehaviour
{
    sealed class Kitten
    {
        public RectTransform image;
        public Vector2[] path;
        public int target, step;
        public float elapsed;
    }

    PlinkoView ui;
    readonly List<int> chosen = new List<int>();
    readonly List<Kitten> flying = new List<Kitten>();
    readonly List<AudioSource> voices = new List<AudioSource>();
    readonly Sprite[] cats = new Sprite[6];
    readonly List<Sprite> sprites = new List<Sprite>();
    readonly List<Text> chips = new List<Text>();
    int bottom = 7, cursor, coat, landed;
    float timer, spacing, rowHeight, top, wellY;
    int WellCount => bottom - 2;
    bool running, auto, validCount;
    int[] sequence;
    float[] flashes;
    Image[] cups;
    RectTransform root, setup, keypad, game, board;
    Text selection, range, status, score;
    AudioClip meow;
    Sprite peg;
    Button start, toggle;

    Sprite LoadSprite(string path)
    {
        var texture = Resources.Load<Texture2D>(path);
        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f);
        sprites.Add(sprite);
        return sprite;
    }

    void Awake()
    {
        ui = new PlinkoView();
        var cameraObject = new GameObject("Board Camera", typeof(Camera), typeof(AudioListener));
        var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Ink;
        new GameObject("Event System", typeof(EventSystem), typeof(StandaloneInputModule));
        var canvas = new GameObject("Game UI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        root = ui.Box(canvas.transform, "Plinko", 0, 0, 640, 760);
        root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;
        root.anchoredPosition = Vector2.zero;
        Fit();
        for (int i = 0; i < cats.Length; i++) cats[i] = LoadSprite("Cats/Kitten" + i);
        peg = LoadSprite("Peg");
        meow = Resources.Load<AudioClip>("Meow");
        coat = Random.Range(0, cats.Length);
        ui.Label(root, "Плинко с котиками", 20, 6, 600, 66, 42).fontStyle = FontStyle.Bold;
        SetupScreen();
    }

    void Fit()
    {
        float scale = Mathf.Min(Screen.width / 640f, Screen.height / 760f);
        root.localScale = Vector3.one * scale;
    }

    void SetupScreen()
    {
        setup = ui.Image(root, "Настройки", 16, 84, 608, 630, Panel).rectTransform;
        ui.Label(setup, "Препятствий в нижнем ряду", 24, 20, 560, 40, 25);
        var face = ui.Image(setup, "Количество", 24, 68, 112, 52, Slate);
        face.raycastTarget = true;
        var field = face.gameObject.AddComponent<InputField>();
        field.targetGraphic = face;
        field.textComponent = ui.Label(face.transform, "", 8, 0, 96, 52, 26, true);
        field.contentType = InputField.ContentType.IntegerNumber;
        field.characterLimit = 2;
        field.text = "7";
        range = ui.Label(setup, "", 152, 68, 432, 52, 21);
        ui.Label(setup, "Последовательность лунок", 24, 146, 556, 42, 25);
        var output = ui.Image(setup, "Выбранные номера", 24, 194, 560, 82, Ink);
        var scroll = output.gameObject.AddComponent<ScrollRect>();
        output.raycastTarget = true;
        output.gameObject.AddComponent<RectMask2D>();
        selection = ui.Label(output.transform, "", 0, 0, 560, 82, 23);
        scroll.content = selection.rectTransform;
        scroll.viewport = output.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        keypad = ui.Box(setup, "Номера лунок", 24, 300, 490, 150);
        ui.Button(setup, "←", 520, 300, 64, 46, new Color32(166, 48, 65, 255), () => {
            if (chosen.Count > 0) chosen.RemoveAt(chosen.Count - 1);
            ShowSelection();
        });
        ui.Label(setup, "Пустая очередь запускает лунки по порядку.", 24, 456, 560, 46, 20);
        start = ui.Button(setup, "Начать игру", 24, 538, 560, 60, Lime, Begin);
        field.onValueChanged.AddListener(ChangeBoard);
        ChangeBoard(field.text);
    }

    void ChangeBoard(string value)
    {
        bool valid = int.TryParse(value, out int n) && n >= 3 && n <= 20;
        validCount = valid;
        start.interactable = valid;
        for (int i = keypad.childCount - 1; i >= 0; i--) {
            var old = keypad.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }
        range.text = valid ? "Доступно лунок: " + (n - 2) : "Введите число от 3 до 20";
        if (!valid) return;
        bottom = n;
        for (int i = 0; i < WellCount; i++) {
            int number = i + 1;
            ui.Button(keypad, number.ToString(), (i % 8) * 60, (i / 8) * 52, 54, 46, Slate,
                () => { chosen.Add(number); ShowSelection(); });
        }
        ShowSelection();
    }

    void ShowSelection()
    {
        selection.text = chosen.Count == 0 ? "  Пока пусто" : "  " + string.Join("  ", chosen);
        selection.rectTransform.sizeDelta = new Vector2(560, Mathf.Max(82, selection.preferredHeight + 8));
        selection.rectTransform.anchoredPosition = new Vector2(0, selection.rectTransform.sizeDelta.y - 82);
        if (chosen.Any(n => n > WellCount)) {
            start.interactable = false;
            range.text = "Уберите недоступные номера стрелкой";
        } else {
            start.interactable = validCount;
            if (start.interactable) range.text = "Доступно лунок: " + WellCount;
        }
    }

    void Begin()
    {
        if (running) return;
        sequence = chosen.Count == 0 ? Enumerable.Range(1, WellCount).ToArray() : chosen.ToArray();
        setup.gameObject.SetActive(false);
        game = ui.Image(root, "Игра", 16, 84, 608, 646, Panel).rectTransform;
        ui.Label(game, "Очередь лунок", 18, 8, 190, 48, 21);
        for (int i = 0; i < Mathf.Min(7, sequence.Length); i++) {
            var box = ui.Image(game, "Очередь", 236 + i * 50, 12, 44, 40, i == 0 ? Lime : Slate);
            var label = ui.Label(box.transform, "", 0, 0, 44, 40, 20, true);
            label.color = i == 0 ? Ink : PlinkoView.Light;
            chips.Add(label);
        }
        board = ui.Image(game, "Поле", 0, 64, 608, 435, new Color32(23,32,40,255)).rectTransform;
        spacing = Mathf.Min(90, 548f / (bottom - 1));
        rowHeight = Mathf.Min(63, 292f / (bottom - 2));
        top = (340 - rowHeight * (bottom - 2)) * .5f + 32;
        float radius = Mathf.Min(5, spacing * .069f);
        for (int r = 0; r < bottom - 1; r++)
            for (int j = 0; j < r + 2; j++) {
                Vector2 pos = Peg(r,j);
                ui.Image(board, "Препятствие", pos.x-radius, pos.y-radius, radius*2,radius*2,PlinkoView.Light,peg);
            }
        wellY = Peg(bottom - 2, 0).y + 22;
        cups = new Image[WellCount];
        flashes = new float[WellCount];
        for (int i = 0; i < WellCount; i++) {
            float w = spacing - 3;
            var cup = ui.Image(board, "Лунка " + (i+1), WellX(i)-w/2, wellY, w, 44, Slate);
            cups[i] = cup;
            ui.Image(cup.transform,"Левая стенка",0,0,2,44,PlinkoView.Light);
            ui.Image(cup.transform,"Правая стенка",w-2,0,2,44,PlinkoView.Light);
            ui.Image(cup.transform,"Дно",0,42,w,2,PlinkoView.Light);
            ui.Label(cup.transform,(i+1).ToString(),0,0,w,44,17,true);
        }
        ui.Button(game,"Бросить котика",16,516,280,56,Lime,Spawn);
        toggle = ui.Button(game,"Автоподача ×5",308,516,284,56,Slate,() => {
            auto = !auto;
            timer = 0;
            toggle.targetGraphic.color = auto ? (Color)new Color32(71,111,85,255) : Slate;
            status.text = auto ? "5 котиков/с" : "Ручная подача";
        });
        status = ui.Label(game,"Ручная подача",20,582,270,42,20);
        score = ui.Label(game,"В лунках · 0",332,582,260,42,20);
        RefreshQueue();
        running = true;
    }

    void RefreshQueue()
    {
        for (int i = 0; i < chips.Count; i++) chips[i].text = sequence[(cursor+i)%sequence.Length].ToString();
    }

    Vector2 Peg(int row,int column) => new Vector2(304 + (column - (row+1)*.5f)*spacing, top+row*rowHeight);
    float WellX(int index) => Peg(bottom-2,index+1).x;

    void Spawn()
    {
        int target = sequence[cursor]-1;
        cursor = (cursor+1)%sequence.Length;
        RefreshQueue();
        var path = new Vector2[bottom+1];
        float size = Mathf.Min(33,spacing*.42f);
        int column = target+1;
        for (int r = bottom-2; r >= 0; r--) {
            path[r+1] = Peg(r,column) - Vector2.up * (size*.34f + Mathf.Min(5,spacing*.069f));
            if (r > 0) column = Random.Range(Mathf.Max(0,column-1), Mathf.Min(r,column)+1);
        }
        path[0] = new Vector2(Random.Range(Peg(0,0).x,Peg(0,1).x), 10);
        path[bottom] = new Vector2(WellX(target),wellY+34);
        var image = ui.Image(board,"Котик",0,0,size,size,Color.white,cats[coat]).rectTransform;
        image.pivot = Vector2.one*.5f;
        image.anchoredPosition = new Vector2(path[0].x,-path[0].y);
        flying.Add(new Kitten { image=image, path=path, target=target });
        coat = (coat+1)%cats.Length;
    }

    void Update()
    {
        Fit();
        if (!running) return;
        float dt = Time.deltaTime;
        if (auto) {
            timer += dt;
            while (timer >= .2f) { timer -= .2f; Spawn(); }
        }
        for (int i = flying.Count-1; i >= 0; i--) {
            var cat = flying[i];
            cat.elapsed += dt;
            while (cat.step < bottom && cat.elapsed >= Duration(cat.step)) {
                cat.elapsed -= Duration(cat.step);
                cat.step++;
            }
            if (cat.step == bottom) {
                flashes[cat.target] = .25f;
                score.text = "В лунках · " + (++landed);
                Meow(cat.target);
                Destroy(cat.image.gameObject);
                flying.RemoveAt(i);
                continue;
            }
            var a = cat.path[cat.step];
            var b = cat.path[cat.step+1];
            float u = cat.elapsed / Duration(cat.step);
            Vector2 pos = Vector2.Lerp(a,b,u);
            float lift = cat.step == 0 ? b.y-a.y : (b.y-a.y)*1.48f;
            pos.y -= lift*u*(1-u);
            cat.image.anchoredPosition = new Vector2(pos.x,-pos.y);
            cat.image.localRotation = Quaternion.Euler(0,0,-8*Mathf.Sign(b.x-a.x)*Mathf.Sin(Mathf.PI*u));
        }
        for (int i=0; i<cups.Length; i++) {
            flashes[i] = Mathf.Max(0,flashes[i]-dt);
            cups[i].color = Color.Lerp(Slate,new Color32(108,150,79,255),flashes[i]*4);
        }
    }

    float Duration(int step) => step == 0 ? .38f : step == bottom-1 ? .46f : .30f;

    void Meow(int well)
    {
        var source = voices.Find(v => !v.isPlaying);
        if (!source) {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = meow;
            voices.Add(source);
        }
        source.pitch = Mathf.Lerp(.80f,1.34f,well/(float)Mathf.Max(1,WellCount-1));
        source.Play();
    }

    void OnDestroy() { foreach (var sprite in sprites) Destroy(sprite); }
}
