using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// All the new UI, built at runtime on its own Canvas (doesn't touch the team's UI):
//   Title    : "ENTER YOUR NAME" box + LEADERBOARD button
//   Playing  : stopwatch for the current level + your best, and a pop-up when a level is cleared
//   GameOver / Win : your times card (+ rank), LEADERBOARD button
//   Leaderboard window: tabs Level 1 / Level 2 / Level 3 / Full run, top 10, online or this-PC status
public class LeaderboardUI : MonoBehaviour
{
    [Header("Look")]
    public TMP_FontAsset font;                 // empty = same font as the game's timer
    public Color panel = new Color(0.09f, 0.02f, 0.015f, 0.93f);
    public Color accent = new Color(1f, 0.36f, 0.1f, 1f);
    public Color cream = new Color(0.97f, 0.9f, 0.8f, 1f);
    public Color dim = new Color(0.78f, 0.62f, 0.52f, 1f);

    [Header("Positions (1920x1080 reference)")]
    public float nameBoxHeight = 0.40f;        // 0 = bottom, 1 = top of the title screen
    public Vector2 stopwatchOffset = new Vector2(-40f, -150f);

    Canvas canvas;
    GameObject titleGroup, hudGroup, resultsGroup, boardGroup;
    TMP_InputField nameInput;
    RectTransform nameBoxRT, uiRoot;
    RectTransform startButtonRT; float nextStartSearch;
    TMP_Text stopwatch, stopwatchBest, toastBig, toastSmall, boardTitle, boardStatus;
    TMP_Text[] resultRows = new TMP_Text[4];
    CanvasGroup toastGroup;
    readonly List<TMP_Text[]> boardRows = new List<TMP_Text[]>();
    readonly List<Image> tabImages = new List<Image>();
    int boardTab = 3;
    GameManager.State lastState = (GameManager.State)(-1);
    Coroutine toastRoutine, resultsRoutine;

    void Start()
    {
        if (font == null && GameManager.Instance != null && GameManager.Instance.timerText != null) font = GameManager.Instance.timerText.font;
        if (font == null) font = TMP_Settings.defaultFontAsset;
        Build();
        if (RunTimer.Instance != null)
        {
            RunTimer.Instance.LevelFinished += OnLevelFinished;
            RunTimer.Instance.RunFinished += OnRunFinished;
            RunTimer.Instance.RunStarted += OnRunStarted;
        }
        if (Leaderboard.Instance != null) Leaderboard.Instance.BoardUpdated += b => { if (boardGroup.activeSelf) FillBoard(); };
        if (SoundManager.Instance != null) SoundManager.Instance.HookAllButtons();
    }

    void OnDestroy()
    {
        if (RunTimer.Instance != null)
        {
            RunTimer.Instance.LevelFinished -= OnLevelFinished;
            RunTimer.Instance.RunFinished -= OnRunFinished;
            RunTimer.Instance.RunStarted -= OnRunStarted;
        }
    }

    // ------------------------------------------------------------------ update
    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.state != lastState)
        {
            titleGroup.SetActive(gm.state == GameManager.State.Title);
            hudGroup.SetActive(gm.state == GameManager.State.Playing);
            if (gm.state == GameManager.State.Playing) { resultsGroup.SetActive(false); boardGroup.SetActive(false); }
            if (gm.state == GameManager.State.GameOver) ShowResults(0f, false);
            if (gm.state == GameManager.State.Win) ShowResults(gm.winPanelDelay, true);
            lastState = gm.state;
            startButtonRT = null; nextStartSearch = 0f;
        }

        if (gm.state == GameManager.State.Playing && RunTimer.Instance != null)
        {
            int lvl = RunTimer.Instance.TimingLevel;
            stopwatch.text = "L" + lvl + "  " + RunTimer.Format(RunTimer.Instance.Current);
            float best = Leaderboard.Instance != null ? Leaderboard.Instance.Best("level" + lvl) : 0f;
            stopwatchBest.text = best > 0 ? "best " + RunTimer.Format(best) : "";
        }

        if (boardGroup.activeSelf && Input.GetKeyDown(KeyCode.Escape)) boardGroup.SetActive(false);
    }

    void OnRunStarted()
    {
        if (nameInput != null && !string.IsNullOrWhiteSpace(nameInput.text)) Leaderboard.PlayerName = nameInput.text;
    }

    void OnLevelFinished(int level, float time)
    {
        string board = "level" + level;
        bool record = false; int rank = 0;
        if (Leaderboard.Instance != null)
        {
            float before = Leaderboard.Instance.Best(board);
            record = before <= 0f || time < before;
            rank = Leaderboard.Instance.RankOf(board, time);
            Leaderboard.Instance.Submit(board, time);
        }
        var sm = SoundManager.Instance;
        if (sm != null) sm.PlayClip(record ? sm.newRecord : sm.splitDing);
        Toast("LEVEL " + level + "  " + RunTimer.Format(time), record ? "NEW RECORD!" : (rank > 0 ? "#" + rank + " on the leaderboard" : ""), record);
    }

    void OnRunFinished(float total)
    {
        if (Leaderboard.Instance == null) return;
        float before = Leaderboard.Instance.Best("full");
        Leaderboard.Instance.Submit("full", total);
        if ((before <= 0f || total < before) && SoundManager.Instance != null) SoundManager.Instance.PlayClip(SoundManager.Instance.newRecord);
    }

    // ------------------------------------------------------------------ results / toast
    void ShowResults(float delay, bool won)
    {
        if (resultsRoutine != null) StopCoroutine(resultsRoutine);
        resultsRoutine = StartCoroutine(ResultsAfter(delay, won));
    }

    IEnumerator ResultsAfter(float delay, bool won)
    {
        resultsGroup.SetActive(false);
        if (delay > 0) yield return new WaitForSecondsRealtime(delay);
        var rt = RunTimer.Instance;
        if (rt == null) yield break;
        for (int i = 0; i < 3; i++)
        {
            float t = rt.splits[i];
            string rank = t > 0 && Leaderboard.Instance != null ? "   #" + Leaderboard.Instance.RankOf("level" + (i + 1), (float)System.Math.Round(t, 2)) : "";
            resultRows[i].text = "Level " + (i + 1) + "   " + RunTimer.Format(t) + "<size=70%><color=#" + ColorUtility.ToHtmlStringRGB(dim) + ">" + rank + "</color></size>";
        }
        resultRows[3].text = won ? "TOTAL   " + RunTimer.Format(rt.Total) : "<color=#" + ColorUtility.ToHtmlStringRGB(dim) + ">Finish all 3 levels for a full-run time</color>";
        resultsGroup.SetActive(true);
    }

    void Toast(string big, string small, bool record)
    {
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastBig.text = big;
        toastSmall.text = small;
        toastSmall.color = record ? accent : cream;
        toastRoutine = StartCoroutine(ToastRun());
    }

    IEnumerator ToastRun()
    {
        toastGroup.gameObject.SetActive(true);
        for (float t = 0; t < 3.8f; t += Time.unscaledDeltaTime)
        {
            toastGroup.alpha = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((3.8f - t) / 0.6f);
            yield return null;
        }
        toastGroup.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ leaderboard window
    public void OpenBoard(int tab)
    {
        boardTab = tab;
        boardGroup.SetActive(true);
        boardGroup.transform.SetAsLastSibling();
        if (Leaderboard.Instance != null) Leaderboard.Instance.Refresh(Leaderboard.Boards[tab]);
        FillBoard();
    }

    void FillBoard()
    {
        for (int i = 0; i < tabImages.Count; i++) tabImages[i].color = i == boardTab ? accent : new Color(0.25f, 0.06f, 0.04f, 1f);
        boardTitle.text = "BEST TIMES · " + Leaderboard.BoardTitles[boardTab].ToUpperInvariant();
        bool online = false;
        List<Leaderboard.Entry> list = new List<Leaderboard.Entry>();
        if (Leaderboard.Instance != null) list = Leaderboard.Instance.Get(Leaderboard.Boards[boardTab], out online);
        string me = Leaderboard.PlayerName;
        for (int i = 0; i < boardRows.Count; i++)
        {
            var row = boardRows[i];
            if (i < list.Count)
            {
                var e = list[i];
                Color c = e.name == me ? accent : cream;
                row[0].text = (i + 1) + "."; row[1].text = e.name; row[2].text = RunTimer.Format(e.time);
                foreach (var t in row) t.color = c;
            }
            else { row[0].text = (i + 1) + "."; row[1].text = "—"; row[2].text = ""; foreach (var t in row) t.color = dim; }
        }
        if (Leaderboard.Instance == null || !Leaderboard.Instance.Online) boardStatus.text = "Saved on this PC only (no online database set)";
        else if (online) boardStatus.text = "● Online leaderboard";
        else boardStatus.text = "Offline: showing this PC. " + (Leaderboard.Instance.LastError ?? "");
    }

    // Keep the name box clear of the team's START button: put it just below START
    // (or just above, if there is no room below). Runs only on the title screen.
    void LateUpdate()
    {
        if (titleGroup == null || !titleGroup.activeSelf || nameBoxRT == null) return;
        if (startButtonRT == null && Time.unscaledTime >= nextStartSearch)
        {
            nextStartSearch = Time.unscaledTime + 0.5f;
            startButtonRT = FindStartButton();
        }
        if (startButtonRT == null || !startButtonRT.gameObject.activeInHierarchy) return;

        var c = startButtonRT.GetComponentInParent<Canvas>();
        Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
        var corners = new Vector3[4];
        startButtonRT.GetWorldCorners(corners);   // 0 bottom-left, 1 top-left, 2 top-right
        Vector2 bottom = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[3]) * 0.5f);
        Vector2 top = RectTransformUtility.WorldToScreenPoint(cam, (corners[1] + corners[2]) * 0.5f);
        Vector2 lb, lt;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(uiRoot, bottom, null, out lb);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(uiRoot, top, null, out lt);

        float half = nameBoxRT.sizeDelta.y * 0.5f, gap = 24f;
        float rootBottom = -uiRoot.rect.height * 0.5f;
        Vector2 pos = new Vector2(lb.x, lb.y - gap - half);                 // below START
        if (pos.y - half < rootBottom + 20f) pos = new Vector2(lt.x, lt.y + gap + half);   // no room: above
        nameBoxRT.anchorMin = nameBoxRT.anchorMax = new Vector2(0.5f, 0.5f);
        nameBoxRT.anchoredPosition = pos;
    }

    RectTransform FindStartButton()
    {
        var gm = GameManager.Instance;
        Button[] buttons = (gm != null && gm.titlePanel != null)
            ? gm.titlePanel.GetComponentsInChildren<Button>(true)
            : FindObjectsByType<Button>(FindObjectsSortMode.None);
        foreach (var b in buttons)
        {
            if (b == null || b.transform.IsChildOf(transform)) continue;   // not our own buttons
            string label = "";
            var tmp = b.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) label = tmp.text;
            var ugui = b.GetComponentInChildren<Text>(true);
            if (ugui != null) label += ugui.text;
            if (label.ToUpperInvariant().Contains("START") || b.name.ToUpperInvariant().Contains("START"))
                return (RectTransform)b.transform;
        }
        return null;
    }

    // ------------------------------------------------------------------ building
    void Build()
    {
        var root = new GameObject("JIGOKU UI", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // --- title
        titleGroup = Group(root.transform, "Title");
        uiRoot = (RectTransform)root.transform;
        var nameBox = Box(titleGroup.transform, "Name box", new Vector2(0.5f, nameBoxHeight), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 130), new Color(0, 0, 0, 0));
        nameBoxRT = (RectTransform)nameBox;
        Label(nameBox, "ENTER YOUR NAME", 26, TextAlignmentOptions.Center, dim, new Vector2(0, 42), new Vector2(600, 40));
        nameInput = MakeInput(nameBox, new Vector2(0, -16), new Vector2(560, 68));
        nameInput.text = Leaderboard.SavedNameOrEmpty;
        nameInput.onValueChanged.AddListener(_ => { var sm = SoundManager.Instance; if (sm != null) sm.PlayClip(sm.uiType, 0.7f); });
        nameInput.onEndEdit.AddListener(v => { if (!string.IsNullOrWhiteSpace(v)) Leaderboard.PlayerName = v; nameInput.text = Leaderboard.Clean(v); });
        Button(titleGroup.transform, "LEADERBOARD", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -36), new Vector2(330, 72), () => OpenBoard(boardTab));

        // --- HUD
        hudGroup = Group(root.transform, "HUD");
        stopwatch = Label(hudGroup.transform, "", 44, TextAlignmentOptions.Right, cream, stopwatchOffset, new Vector2(520, 60), new Vector2(1, 1));
        stopwatchBest = Label(hudGroup.transform, "", 26, TextAlignmentOptions.Right, dim, stopwatchOffset + new Vector2(0, -54), new Vector2(520, 40), new Vector2(1, 1));
        var toast = Box(hudGroup.transform, "Level pop-up", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -210), new Vector2(980, 150), panel);
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;
        toastBig = Label(toast, "", 60, TextAlignmentOptions.Center, cream, new Vector2(0, 22), new Vector2(940, 80));
        toastSmall = Label(toast, "", 32, TextAlignmentOptions.Center, accent, new Vector2(0, -44), new Vector2(940, 44));
        toast.gameObject.SetActive(false);

        // --- results card
        resultsGroup = Group(root.transform, "Results");
        // bottom-right corner, slightly smaller, so it stays clear of the big win / game-over title
        var card = Box(resultsGroup.transform, "Your times", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30, 30), new Vector2(540, 520), panel);
        card.localScale = Vector3.one * 0.8f;
        Label(card, "YOUR TIMES", 40, TextAlignmentOptions.Center, accent, new Vector2(0, 205), new Vector2(500, 60));
        for (int i = 0; i < 4; i++)
            resultRows[i] = Label(card, "", i == 3 ? 40 : 36, TextAlignmentOptions.Left, i == 3 ? accent : cream, new Vector2(20, 120 - i * 72), new Vector2(460, 60));
        Button(card, "LEADERBOARD", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(330, 72), () => OpenBoard(RunTimer.Instance != null && RunTimer.Instance.Finished ? 3 : 0));
        resultsGroup.SetActive(false);

        // --- leaderboard window
        boardGroup = Group(root.transform, "Leaderboard window");
        var dimBg = boardGroup.AddComponent<Image>(); dimBg.color = new Color(0, 0, 0, 0.72f);
        var win = Box(boardGroup.transform, "Window", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 860), panel);
        boardTitle = Label(win, "BEST TIMES", 44, TextAlignmentOptions.Center, accent, new Vector2(0, 375), new Vector2(800, 64));
        for (int i = 0; i < 4; i++)
        {
            int tab = i;
            var b = Button(win, Leaderboard.BoardTitles[i], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300 + i * 200, 300), new Vector2(190, 58), () => { boardTab = tab; OpenBoard(tab); }, 26);
            tabImages.Add(b.GetComponent<Image>());
        }
        for (int i = 0; i < 10; i++)
        {
            float y = 225 - i * 50;
            var rank = Label(win, "", 30, TextAlignmentOptions.Right, cream, new Vector2(-330, y), new Vector2(80, 46));
            var nm = Label(win, "", 30, TextAlignmentOptions.Left, cream, new Vector2(-60, y), new Vector2(420, 46));
            var tm = Label(win, "", 30, TextAlignmentOptions.Right, cream, new Vector2(300, y), new Vector2(200, 46));
            boardRows.Add(new[] { rank, nm, tm });
        }
        boardStatus = Label(win, "", 22, TextAlignmentOptions.Center, dim, new Vector2(0, -300), new Vector2(800, 40));
        Button(win, "CLOSE", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 34), new Vector2(260, 68), () => boardGroup.SetActive(false));
        boardGroup.SetActive(false);

        titleGroup.SetActive(false); hudGroup.SetActive(false);
    }

    GameObject Group(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return go;
    }

    Transform Box(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
        if (color.a > 0)
        {
            var img = go.AddComponent<Image>(); img.color = color;
            var o = go.AddComponent<Outline>(); o.effectColor = new Color(accent.r, accent.g, accent.b, 0.55f); o.effectDistance = new Vector2(2, -2);
        }
        return go.transform;
    }

    TMP_Text Label(Transform parent, string text, float size, TextAlignmentOptions align, Color color, Vector2 pos, Vector2 box, Vector2? anchor = null)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        Vector2 a = anchor ?? new Vector2(0.5f, 0.5f);
        rt.anchorMin = rt.anchorMax = a; rt.pivot = a; rt.anchoredPosition = pos; rt.sizeDelta = box;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size; t.alignment = align; t.color = color; t.text = text;
        t.raycastTarget = false; t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }

    Button Button(Transform parent, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, float fontSize = 30)
    {
        var go = new GameObject(label + " button", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.AddComponent<Image>(); img.color = new Color(0.25f, 0.06f, 0.04f, 1f);
        var o = go.AddComponent<Outline>(); o.effectColor = accent; o.effectDistance = new Vector2(2, -2);
        var b = go.AddComponent<Button>();
        var cb = b.colors; cb.normalColor = new Color(0.85f, 0.85f, 0.85f); cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.6f, 0.55f, 0.55f); b.colors = cb;
        b.onClick.AddListener(onClick);
        Label(go.transform, label, fontSize, TextAlignmentOptions.Center, cream, Vector2.zero, size);
        return b;
    }

    TMP_InputField MakeInput(Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Name input", typeof(RectTransform));
        go.SetActive(false);                                   // configure before TMP_InputField wakes up
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
        var bg = go.AddComponent<Image>(); bg.color = new Color(0.04f, 0.01f, 0.01f, 0.95f);
        var o = go.AddComponent<Outline>(); o.effectColor = accent; o.effectDistance = new Vector2(2, -2);

        var area = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        area.transform.SetParent(go.transform, false);
        var art = (RectTransform)area.transform;
        art.anchorMin = Vector2.zero; art.anchorMax = Vector2.one; art.offsetMin = new Vector2(18, 6); art.offsetMax = new Vector2(-18, -6);

        var placeholder = InputText(area.transform, "Placeholder", new Color(dim.r, dim.g, dim.b, 0.6f));
        placeholder.text = "type your name";
        placeholder.fontStyle = FontStyles.Italic;
        var text = InputText(area.transform, "Text", cream);

        var input = go.AddComponent<TMP_InputField>();
        input.textViewport = art;
        input.textComponent = text;
        input.placeholder = placeholder;
        if (font != null) input.fontAsset = font;
        input.pointSize = 36;
        input.characterLimit = 12;
        input.caretColor = accent;
        input.customCaretColor = true;
        input.selectionColor = new Color(accent.r, accent.g, accent.b, 0.4f);
        go.SetActive(true);
        return input;
    }

    TMP_Text InputText(Transform area, string n, Color c)
    {
        var g = new GameObject(n, typeof(RectTransform));
        g.transform.SetParent(area, false);
        var r = (RectTransform)g.transform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        var t = g.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = 36; t.color = c; t.alignment = TextAlignmentOptions.Center; t.enableWordWrapping = false;
        return t;
    }
}
