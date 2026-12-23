using UnityEngine;
using UnityEngine.UI;

// Emotes for fun, Stumble Guys style: tap the round emote button (or press Q) to open the emote wheel,
// pick one, and your character does it. Keys 1-4 are shortcuts.
//   1 = 67 (hands bobbing up and down)   2 = Dance (loops until you move)   3 = Happy (jumping, arms up)   4 = Cry (head down, hands on face, tears)
// The character really moves: arm, head, spine and hip bones are posed on top of the normal animation (humanoid rig).
// A sticker pops up above the head and a sound plays. Moving or jumping cancels the emote.
public class EmoteSystem : MonoBehaviour
{
    public enum Emote { None, SixSeven, Dance, Happy, Cry }

    [Header("Sounds")]
    public AudioClip sixSevenSound;
    public AudioClip danceMusic;
    public AudioClip happySound;
    public AudioClip crySound;

    [Header("Controls")]
    public bool useNumberKeys = true;
    public bool showButtons = true;

    Transform player, model, sticker;
    Animator anim;
    Transform hips, spine, head, lUp, lLow, lHand, rUp, rLow, rHand;
    Emote current = Emote.None;
    float t, weight, length;
    bool stopping;
    Vector3 startPos;
    AudioSource musicSrc;
    ParticleSystem tears;
    SpriteRenderer stickerRenderer;
    GameObject buttonBar;
    readonly Sprite[] sprites = new Sprite[5];

    static readonly string[] Names = { "", "67", "Dance", "Happy", "Cry" };
    static readonly string[] Files = { "", "emote_67", "emote_dance", "emote_happy", "emote_cry" };

    void Start()
    {
        int loaded = 0;
        for (int i = 1; i < 5; i++)
        {
            var tex = Resources.Load<Texture2D>("JIGOKU/Emotes/" + Files[i]);
            if (tex == null) tex = FromBuiltIn(Files[i]);   // built-in copy if Resources didn't load it
            if (tex != null) loaded++;
            else tex = BackupSticker(i);
            sprites[i] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        }
        Debug.Log("[JIGOKU] emotes: " + loaded + "/4 sticker pictures loaded" + (loaded < 4 ? " (using simple backup stickers)" : ""));
        musicSrc = gameObject.AddComponent<AudioSource>();
        musicSrc.playOnAwake = false; musicSrc.loop = true; musicSrc.spatialBlend = 0f; musicSrc.volume = 0.75f;
        if (showButtons) BuildButtons();
    }

    static Texture2D FromBuiltIn(string file)
    {
        string b64 = EmoteArt.Get(file);
        if (string.IsNullOrEmpty(b64)) return null;
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(t, System.Convert.FromBase64String(b64))) return null;
        t.wrapMode = TextureWrapMode.Clamp;
        t.name = file + " (built-in)";
        return t;
    }

    bool Playing => GameManager.Instance == null || GameManager.Instance.state == GameManager.State.Playing;

    void FindPlayer()
    {
        if (player != null) return;
        var pm = FindFirstObjectByType<PlayerMove>();
        if (pm == null) return;
        player = pm.transform;
        anim = player.GetComponentInChildren<Animator>();
        if (anim != null && anim.isHuman)
        {
            model = anim.transform;
            hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            head = anim.GetBoneTransform(HumanBodyBones.Head);
            lUp = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            lLow = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            lHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            rUp = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rLow = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        }
        else model = player;
    }

    void Update()
    {
        if (buttonBar != null) buttonBar.SetActive(Playing);
        if (!Playing) { if (current != Emote.None) Stop(true); if (wheelOpen) CloseWheel(false); return; }
        FindPlayer();
        if (player == null) return;

        if (showButtons && Input.GetKeyDown(KeyCode.Q)) ToggleWheel();
        if (wheelOpen && Input.GetKeyDown(KeyCode.Escape)) ToggleWheel();
        AnimateWheel();

        if (useNumberKeys)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) Play(Emote.SixSeven);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) Play(Emote.Dance);
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) Play(Emote.Happy);
            if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) Play(Emote.Cry);
        }

        if (current == Emote.None) return;
        t += Time.deltaTime;

        // moving or jumping cancels
        Vector3 d = player.position - startPos; d.y = 0;
        if (t > 0.25f && !stopping && (d.magnitude > 0.35f || Input.GetButtonDown("Jump"))) Stop(false);
        if (length > 0 && t >= length && !stopping) Stop(false);

        weight = Mathf.MoveTowards(weight, stopping ? 0f : 1f, Time.deltaTime / 0.2f);
        if (stopping && weight <= 0f) Clear();
    }

    public void Play(Emote e)
    {
        if (wheelOpen) CloseWheel(true);
        if (!Playing || player == null) return;
        if (current == e && !stopping) { Stop(false); return; }     // press again to stop
        if (current != Emote.None) Clear();
        current = e; t = 0; stopping = false; startPos = player.position;
        length = e == Emote.SixSeven ? 3.4f : e == Emote.Happy ? 2.8f : e == Emote.Cry ? 4.5f : 12f;

        var sm = SoundManager.Instance;
        if (e == Emote.Dance) { if (danceMusic != null) { musicSrc.clip = danceMusic; musicSrc.Play(); } }
        else if (sm != null) sm.PlayClip(e == Emote.SixSeven ? sixSevenSound : e == Emote.Happy ? happySound : crySound);

        ShowSticker((int)e);
        if (e == Emote.Happy) BurstFX.LavaSplash(player.position + Vector3.up * 1.9f, 0.5f);
        if (e == Emote.Cry) StartTears();
    }

    void Stop(bool instant)
    {
        stopping = true;
        if (musicSrc != null) musicSrc.Stop();
        if (tears != null) tears.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (instant) Clear();
    }

    void Clear()
    {
        current = Emote.None; weight = 0; stopping = false;
        if (sticker != null) sticker.gameObject.SetActive(false);
        if (tears != null) { Destroy(tears.gameObject, 2f); tears = null; }
    }

    // ------------------------------------------------------------------ posing (after the Animator)
    void LateUpdate()
    {
        UpdateSticker();
        if (current == Emote.None || weight <= 0f || model == null || hips == null) return;

        Vector3 f = model.forward, r = model.right, u = Vector3.up;
        float w = Mathf.SmoothStep(0, 1, weight);

        switch (current)
        {
            case Emote.SixSeven:
            {
                float s = Mathf.Sin(t * Mathf.PI * 2f * 2.2f);
                Arm(lUp, lLow, lHand, -u * 0.85f + f * 0.45f - r * 0.25f, f + u * (0.15f + 0.6f * s) - r * 0.1f, w);
                Arm(rUp, rLow, rHand, -u * 0.85f + f * 0.45f + r * 0.25f, f + u * (0.15f - 0.6f * s) + r * 0.1f, w);
                Turn(head, f, 8f * s, w);
                hips.position += u * 0.025f * Mathf.Abs(s) * w;
                break;
            }
            case Emote.Dance:
            {
                float b = t * Mathf.PI * 2f * 2f;              // 2 beats a second
                float k = (Mathf.Sin(b * 0.5f) + 1f) * 0.5f;
                Turn(hips, u, 18f * Mathf.Sin(b * 0.5f), w);
                hips.position += (u * 0.06f * Mathf.Abs(Mathf.Sin(b)) + r * 0.05f * Mathf.Sin(b * 0.5f)) * w;
                Turn(spine, f, 10f * Mathf.Sin(b * 0.5f), w);
                Vector3 upPoint = u + r * 0.6f + f * 0.2f, downCross = -u * 0.6f - r * 0.4f + f * 0.6f;
                Arm(rUp, rLow, rHand, Vector3.Lerp(downCross, upPoint, k), Vector3.Lerp(downCross, upPoint * 1.2f, k), w);
                Arm(lUp, lLow, lHand, -r * 0.9f - u * 0.45f, r * 0.7f - u * 0.6f + f * 0.25f, w);   // hand on hip
                Turn(head, r, 10f * Mathf.Sin(b), w);
                break;
            }
            case Emote.Happy:
            {
                float wave = Mathf.Sin(t * 14f);
                Arm(lUp, lLow, lHand, -r * 0.55f + u * 0.85f, -r * (0.35f + 0.3f * wave) + u, w);
                Arm(rUp, rLow, rHand, r * 0.55f + u * 0.85f, r * (0.35f - 0.3f * wave) + u, w);
                hips.position += u * 0.14f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.5f)) * w;
                Turn(head, r, -12f, w);
                break;
            }
            case Emote.Cry:
            {
                float sob = Mathf.Sin(t * 18f);
                Turn(spine, r, 14f + 2f * sob, w);
                Turn(head, r, 24f + 4f * sob, w);
                Vector3 face = head != null ? head.position + f * 0.12f : hips.position + u * 0.6f;
                ArmTo(lUp, lLow, lHand, -u * 0.35f + f * 0.7f - r * 0.3f + u * 0.06f * sob, face - r * 0.06f, w);
                ArmTo(rUp, rLow, rHand, -u * 0.35f + f * 0.7f + r * 0.3f + u * 0.06f * sob, face + r * 0.06f, w);
                if (tears != null && head != null) tears.transform.position = head.position + f * 0.11f + u * 0.04f;
                break;
            }
        }
    }

    static void Aim(Transform bone, Transform child, Vector3 dir, float w)
    {
        if (bone == null || child == null || dir.sqrMagnitude < 1e-6f) return;
        Vector3 cur = child.position - bone.position;
        if (cur.sqrMagnitude < 1e-8f) return;
        Quaternion target = Quaternion.FromToRotation(cur.normalized, dir.normalized) * bone.rotation;
        bone.rotation = Quaternion.Slerp(bone.rotation, target, w);
    }

    static void Arm(Transform up, Transform low, Transform hand, Vector3 elbowDir, Vector3 handDir, float w)
    {
        Aim(up, low, elbowDir, w);
        Aim(low, hand, handDir, w);
    }

    static void ArmTo(Transform up, Transform low, Transform hand, Vector3 elbowDir, Vector3 handTarget, float w)
    {
        Aim(up, low, elbowDir, w);
        if (low != null) Aim(low, hand, handTarget - low.position, w);
    }

    static void Turn(Transform bone, Vector3 axis, float degrees, float w)
    {
        if (bone == null) return;
        bone.rotation = Quaternion.Slerp(bone.rotation, Quaternion.AngleAxis(degrees, axis) * bone.rotation, w);
    }

    // ------------------------------------------------------------------ sticker + tears
    void ShowSticker(int i)
    {
        if (sprites[i] == null) return;
        if (sticker == null)
        {
            var go = new GameObject("Emote sticker");
            sticker = go.transform;
            stickerRenderer = go.AddComponent<SpriteRenderer>();
            stickerRenderer.sortingOrder = 100;
        }
        stickerRenderer.sprite = sprites[i];
        sticker.gameObject.SetActive(true);
    }

    void UpdateSticker()
    {
        if (sticker == null || !sticker.gameObject.activeSelf || player == null) return;
        float pop = t < 0.25f ? Mathf.Sin(t / 0.25f * Mathf.PI * 0.75f) * 1.25f : 1f + 0.05f * Mathf.Sin(t * 6f);
        float fade = stopping ? weight : 1f;
        float top = head != null ? head.position.y + 0.55f : player.position.y + 2.4f;
        sticker.position = new Vector3(player.position.x, top + 0.05f * Mathf.Sin(t * 3f), player.position.z);
        sticker.localScale = Vector3.one * 0.55f * pop * fade;
        var cam = Camera.main;
        if (cam != null) sticker.rotation = Quaternion.LookRotation(sticker.position - cam.transform.position, Vector3.up);
    }

    void StartTears()
    {
        var ps = FXUtil.NewSystem(null, "Emote tears", FXUtil.Alpha(null));
        var m = ps.main;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.045f);
        m.startColor = new Color(0.45f, 0.75f, 1f, 0.9f);
        m.gravityModifier = 1f;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.maxParticles = 80;
        var e = ps.emission; e.rateOverTime = 40f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.05f;
        ps.transform.rotation = Quaternion.Euler(0f, player.eulerAngles.y, 0f);
        ps.Play();
        tears = ps;
    }

    // simple backup sticker: a coloured disc with a white ring (only if the PNGs can't load)
    static Texture2D BackupSticker(int i)
    {
        Color[] cols = { Color.white, new Color(1f, 0.45f, 0.1f), new Color(0.6f, 0.25f, 0.95f), new Color(1f, 0.8f, 0.15f), new Color(0.35f, 0.65f, 1f) };
        const int N = 128;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f));
                float a = Mathf.Clamp01(N / 2f - 2 - d);
                Color c = d > N / 2f - 12 ? Color.white : cols[i];
                c.a = a;
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    // ------------------------------------------------------------------ emote button + wheel
    RectTransform wheel;
    bool wheelOpen;
    float wheelT;
    CursorLockMode prevLock;
    bool prevVisible;
    Sprite circle;

    Sprite Circle()
    {
        if (circle != null) return circle;
        const int N = 128;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(N / 2f - d)));
            }
        tex.Apply();
        circle = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return circle;
    }

    public void ToggleWheel() { if (wheelOpen) CloseWheel(true); else OpenWheel(); }

    void OpenWheel()
    {
        if (wheel == null || !Playing) return;
        wheelOpen = true; wheelT = 0f;
        wheel.gameObject.SetActive(true);
        prevLock = Cursor.lockState; prevVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        var sm = SoundManager.Instance; if (sm != null) sm.PlayClip(sm.uiHover);
    }

    void CloseWheel(bool restoreCursor)
    {
        wheelOpen = false;
        if (wheel != null) wheel.gameObject.SetActive(false);
        if (restoreCursor && Playing) { Cursor.lockState = prevLock; Cursor.visible = prevVisible; }
    }

    void AnimateWheel()
    {
        if (!wheelOpen || wheel == null) return;
        wheelT += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(wheelT / 0.18f);
        float pop = 1f + 0.12f * Mathf.Sin(k * Mathf.PI);
        wheel.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, k) * pop;
    }

    RectTransform MakeRect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    TMPro.TextMeshProUGUI Text(Transform parent, string text, float size, Vector2 pos, Vector2 box, Color c)
    {
        var rt = MakeRect(parent, "Text", new Vector2(0.5f, 0.5f), pos, box);
        var t = rt.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
        if (GameManager.Instance != null && GameManager.Instance.timerText != null) t.font = GameManager.Instance.timerText.font;
        t.text = text; t.fontSize = size; t.color = c; t.alignment = TMPro.TextAlignmentOptions.Center; t.raycastTarget = false;
        return t;
    }

    Button RoundButton(Transform parent, string name, Vector2 anchor, Vector2 pos, float size, Sprite icon, Color bg)
    {
        var rt = MakeRect(parent, name, anchor, pos, new Vector2(size, size));
        var img = rt.gameObject.AddComponent<Image>(); img.sprite = Circle(); img.color = bg;
        var ol = rt.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.05f, 0.01f, 0.01f, 0.9f); ol.effectDistance = new Vector2(4, -4);
        var b = rt.gameObject.AddComponent<Button>();
        var cb = b.colors; cb.highlightedColor = new Color(1f, 0.9f, 0.75f); cb.pressedColor = new Color(0.7f, 0.6f, 0.5f); b.colors = cb;
        if (icon != null)
        {
            var ic = MakeRect(rt, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.78f, size * 0.78f));
            var ii = ic.gameObject.AddComponent<Image>(); ii.sprite = icon; ii.preserveAspect = true; ii.raycastTarget = false;
        }
        return b;
    }

    void BuildButtons()
    {
        var root = new GameObject("JIGOKU Emotes UI", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        buttonBar = root;

        // the round emote button (bottom-right, like mobile games)
        var open = RoundButton(root.transform, "Emote button", new Vector2(1f, 0f), new Vector2(-40, 40), 130, sprites[3], new Color(1f, 0.78f, 0.15f));
        open.onClick.AddListener(ToggleWheel);
        var keyTag = MakeRect(open.transform, "Key", new Vector2(0.5f, 0.5f), new Vector2(46, 46), new Vector2(44, 44));
        var ki = keyTag.gameObject.AddComponent<Image>(); ki.sprite = Circle(); ki.color = new Color(0.1f, 0.02f, 0.02f, 0.95f); ki.raycastTarget = false;
        Text(keyTag, "Q", 26, Vector2.zero, new Vector2(44, 44), new Color(1f, 0.9f, 0.75f));

        // the wheel
        wheel = MakeRect(root.transform, "Emote wheel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 620));
        var bgImg = wheel.gameObject.AddComponent<Image>(); bgImg.sprite = Circle(); bgImg.color = new Color(0.05f, 0.01f, 0.01f, 0.82f);
        var ring = wheel.gameObject.AddComponent<Outline>(); ring.effectColor = new Color(1f, 0.35f, 0.1f, 0.8f); ring.effectDistance = new Vector2(4, -4);
        Text(wheel, "EMOTES", 36, new Vector2(0, 0), new Vector2(240, 50), new Color(1f, 0.85f, 0.7f));
        Vector2[] spots = { Vector2.zero, new Vector2(0, 190), new Vector2(190, 0), new Vector2(0, -190), new Vector2(-190, 0) };
        Color[] cols = { Color.clear, new Color(1f, 0.45f, 0.1f), new Color(0.6f, 0.25f, 0.95f), new Color(1f, 0.8f, 0.15f), new Color(0.35f, 0.65f, 1f) };
        for (int i = 1; i <= 4; i++)
        {
            int id = i;
            var b = RoundButton(wheel, Names[i] + " emote", new Vector2(0.5f, 0.5f), spots[i], 180, sprites[i], cols[i]);
            b.onClick.AddListener(() => Play((Emote)id));
            Text(b.transform, Names[i].ToUpperInvariant() + "  <size=70%>" + i + "</size>", 26, new Vector2(0, -108), new Vector2(220, 36), new Color(1f, 0.92f, 0.85f));
        }
        var close = RoundButton(wheel, "Close", new Vector2(0.5f, 0.5f), new Vector2(230, 230), 70, null, new Color(0.35f, 0.05f, 0.05f));
        close.onClick.AddListener(ToggleWheel);
        Text(close.transform, "X", 34, Vector2.zero, new Vector2(70, 70), Color.white);
        wheel.gameObject.SetActive(false);

        if (SoundManager.Instance != null) SoundManager.Instance.HookAllButtons();
    }
}
