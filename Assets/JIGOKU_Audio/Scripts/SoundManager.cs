using UnityEngine;
using UnityEngine.UI;

// One SoundManager in the scene. Drag your audio clips into the slots in the Inspector.
// It WATCHES GameManager (no changes to GameManager needed) and plays:
//   - music for Title / Level 1 / Level 2 / Level 3 / Game Over / Win
//   - lose-a-life, level-clear, game-over and win sounds
//   - countdown ticks in the last 10 seconds of the level timer
//   - a click on EVERY UI Button in the scene (added automatically)
//   - checkpoint / key pickup / locked-door sounds, by watching the hint text
// Other scripts / UnityEvents can call: SoundManager.Instance.PlayClip(clip) etc.
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Music (looping)")]
    public AudioClip titleMusic;
    public AudioClip level1Music;
    public AudioClip level2Music;
    public AudioClip level3Music;
    public AudioClip gameOverMusic;
    public AudioClip winMusic;
    [Range(0f, 1f)] public float musicVolume = 0.45f;
    public float musicFadeTime = 1.0f;

    [Header("Game events")]
    public AudioClip loseLife;
    public AudioClip levelCleared;
    public AudioClip gameOver;
    public AudioClip win;
    public AudioClip timerTick;          // played once per second in the last 10 seconds
    public int tickFromSeconds = 10;

    [Header("UI")]
    public AudioClip buttonClick;
    public AudioClip uiHover;
    public AudioClip uiType;             // typing in the name box
    public AudioClip splitDing;          // level time recorded
    public AudioClip newRecord;          // beat the best time
    public bool autoAddClickToButtons = true;

    [Header("Level 3 cart & doors (attached automatically)")]
    public AudioClip cartRoll;           // loop
    public AudioClip cartDock;
    public AudioClip doorMetalGate;      // extra layer on sliding gates
    public AudioClip doorWoodHeavy;      // extra layer on swinging doors

    [Header("Level 2 / Level 3 (call from UnityEvents or other scripts)")]
    public AudioClip keyPickup;
    public AudioClip doorLocked;
    public AudioClip doorUnlock;         // Level 2 KeyDoor / MathDoor sliding down
    public AudioClip alarm;              // Level 3 escape start
    public AudioClip escaped;            // Level 3 escape success
    public AudioClip timeUp;             // Level 3 escape failed
    public AudioClip quizCorrect;
    public AudioClip quizWrong;

    [Header("Played when these messages appear in the hint text (works in all levels)")]
    public AudioClip checkpoint;         // "Checkpoint reached!"
    public AudioClip hintKeyPickup;      // "Picked up ..." (Level 2 Rust Key)
    public AudioClip hintLocked;         // "...Find the key..." / "...locked..."
    public bool checkpointFlash = true;

    [System.Serializable]
    public class HintSound
    {
        public string textContains;      // e.g. "Orchard Key"
        public AudioClip clip;
    }
    [Tooltip("Extra rules of your own: if the hint text contains X, play Y")]
    public HintSound[] extraHintSounds = new HintSound[0];

    [Header("Tension")]
    public AudioClip heartbeat;          // repeats while the player is on their last life
    public float heartbeatEvery = 1.3f;
    [Range(0f, 1f)] public float heartbeatVolume = 0.35f;

    [Header("Effects")]
    public bool redFlashOnLoseLife = true;
    public Material fxAdditiveMaterial;  // used by BurstFX (set by the setup tool)
    public Material fxAlphaMaterial;

    [Range(0f, 1f)] public float sfxVolume = 0.9f;

    AudioSource musicA, musicB, sfx2D;
    AudioSource activeMusic;
    float fadeT = 1f;

    // what we last saw on the GameManager
    GameManager.State lastState;
    int lastLives = -1, lastLevel = -1, lastTick = -1, lastEscapeTick = -1;
    float nextBeat;
    string lastHint = "";
    bool started;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        musicA = MakeSource("Music A", true);
        musicB = MakeSource("Music B", true);
        sfx2D = MakeSource("SFX 2D", false);
        activeMusic = musicA;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    AudioSource MakeSource(string n, bool loop)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;               // 2D
        s.ignoreListenerPause = true;
        return s;
    }

    void Start()
    {
        if (fxAdditiveMaterial != null) BurstFX.additiveMaterial = fxAdditiveMaterial;
        if (fxAlphaMaterial != null) BurstFX.alphaMaterial = fxAlphaMaterial;
        if (autoAddClickToButtons) HookAllButtons();
        AttachLevel3Sounds();
        InvokeRepeating(nameof(AttachLevel3Sounds), 2f, 2f);   // Level 3 objects can appear later
    }

    readonly System.Collections.Generic.HashSet<Button> hooked = new System.Collections.Generic.HashSet<Button>();

    // Click + hover sound on every Button in the scene. Safe to call again for new buttons.
    public void HookAllButtons()
    {
        var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var b in buttons)
        {
            if (b == null || hooked.Contains(b)) continue;
            hooked.Add(b);
            b.onClick.AddListener(() => PlayClip(buttonClick));
            if (b.GetComponent<UIHoverSound>() == null) b.gameObject.AddComponent<UIHoverSound>();
        }
    }

    void AttachLevel3Sounds()
    {
        foreach (var c in FindObjectsByType<Jigoku.Level3.FuseCart>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.GetComponent<CartSFX>() == null) c.gameObject.AddComponent<CartSFX>();
        foreach (var d in FindObjectsByType<Jigoku.Level3.Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (d.GetComponent<DoorSFX>() == null) d.gameObject.AddComponent<DoorSFX>();
    }

    void Update()
    {
        UpdateMusicFade();

        var gm = GameManager.Instance;
        if (gm == null) return;

        if (!started)
        {
            started = true;
            lastState = gm.state;
            lastLives = gm.Lives;
            lastLevel = gm.CurrentLevel;
            SwitchMusic(MusicFor(gm));
            return;
        }

        // --- state changes (Title / Playing / GameOver / Win) ---
        if (gm.state != lastState)
        {
            if (gm.state == GameManager.State.GameOver) PlayClip(gameOver);
            if (gm.state == GameManager.State.Win) PlayClip(win);
            if (gm.state == GameManager.State.Playing) { lastLives = gm.Lives; lastLevel = gm.CurrentLevel; }
            lastState = gm.state;
            SwitchMusic(MusicFor(gm));
        }

        if (gm.state != GameManager.State.Playing) return;

        // --- lost a life ---
        if (gm.Lives < lastLives)
        {
            PlayClip(loseLife);
            if (redFlashOnLoseLife) ScreenFlash.Flash(new Color(0.8f, 0f, 0f, 0.45f), 0.5f);
            ScreenFX.Pulse(new Color(0.7f, 0f, 0f), 0.8f);
        }
        lastLives = gm.Lives;

        // --- cleared a level (CurrentLevel went up) ---
        if (gm.CurrentLevel > lastLevel)
        {
            PlayClip(levelCleared);
            SwitchMusic(MusicFor(gm));
        }
        lastLevel = gm.CurrentLevel;

        // --- countdown ticks ---
        int secs = Mathf.CeilToInt(gm.TimeLeft);
        if (secs <= tickFromSeconds && secs > 0 && secs != lastTick) PlayClip(timerTick, 0.6f);
        lastTick = secs;

        // --- last life: slow heartbeat ---
        if (heartbeat != null && gm.Lives == 1 && Time.time >= nextBeat)
        {
            nextBeat = Time.time + heartbeatEvery;
            PlayClip(heartbeat, heartbeatVolume);
        }

        // --- hint text sounds ---
        if (gm.hintText != null)
        {
            string h = gm.hintText.gameObject.activeInHierarchy ? gm.hintText.text : "";
            if (h != lastHint && !string.IsNullOrEmpty(h)) OnNewHint(h);
            lastHint = h;
        }
    }

    void OnNewHint(string h)
    {
        // Level 3 escape countdown ("ESCAPE: 9s") -> tick in the last 10 seconds
        int e = h.IndexOf("ESCAPE: ");
        if (e >= 0)
        {
            int start = e + 8, end = start;
            while (end < h.Length && char.IsDigit(h[end])) end++;
            if (end > start && int.TryParse(h.Substring(start, end - start), out int secs))
            {
                if (secs <= tickFromSeconds && secs != lastEscapeTick) PlayClip(timerTick, 0.7f);
                lastEscapeTick = secs;
            }
            return;
        }
        if (h.Contains("Checkpoint"))
        {
            PlayClip(checkpoint);
            if (checkpointFlash) ScreenFlash.Flash(new Color(1f, 0.85f, 0.3f, 0.25f), 0.4f);
            return;
        }
        if (h.Contains("Picked up")) { PlayClip(hintKeyPickup); return; }
        if (h.Contains("Find the key") || h.Contains("locked")) { PlayClip(hintLocked); return; }
        if (extraHintSounds != null)
            foreach (var hs in extraHintSounds)
                if (hs != null && hs.clip != null && !string.IsNullOrEmpty(hs.textContains) && h.Contains(hs.textContains))
                { PlayClip(hs.clip); return; }
    }

    AudioClip MusicFor(GameManager gm)
    {
        switch (gm.state)
        {
            case GameManager.State.Title: return titleMusic;
            case GameManager.State.GameOver: return gameOverMusic;
            case GameManager.State.Win: return winMusic;
        }
        switch (gm.CurrentLevel)
        {
            case 1: return level1Music;
            case 2: return level2Music;
            default: return level3Music;
        }
    }

    // ---------- music crossfade (works while Time.timeScale = 0 on menus) ----------
    void SwitchMusic(AudioClip clip)
    {
        if (activeMusic.clip == clip && activeMusic.isPlaying) return;
        var next = activeMusic == musicA ? musicB : musicA;
        next.clip = clip;
        next.volume = 0f;
        if (clip != null) next.Play(); else next.Stop();
        activeMusic = next;
        fadeT = 0f;
    }

    void UpdateMusicFade()
    {
        if (fadeT >= 1f) { activeMusic.volume = musicVolume; return; }
        fadeT += Time.unscaledDeltaTime / Mathf.Max(0.01f, musicFadeTime);
        float t = Mathf.Clamp01(fadeT);
        var other = activeMusic == musicA ? musicB : musicA;
        activeMusic.volume = musicVolume * t;
        other.volume = musicVolume * (1f - t);
        if (t >= 1f) other.Stop();
    }

    // ---------- public API (use from code or UnityEvents) ----------

    // 2D sound (UI, jingles, player sounds)
    public void PlayClip(AudioClip clip) => PlayClip(clip, 1f);

    public void PlayClip(AudioClip clip, float volume)
    {
        if (clip == null || sfx2D == null) return;
        sfx2D.PlayOneShot(clip, volume * sfxVolume);
    }

    // 2D sound with a small random pitch, so repeated sounds (footsteps) don't sound robotic
    public void PlayVaried(AudioClip clip, float volume = 1f, float pitchRange = 0.08f)
    {
        if (clip == null) return;
        var go = new GameObject("SFX " + clip.name);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.spatialBlend = 0f;
        s.pitch = 1f + Random.Range(-pitchRange, pitchRange);
        s.volume = volume * sfxVolume;
        s.clip = clip;
        s.Play();
        Destroy(go, clip.length / Mathf.Max(0.1f, s.pitch) + 0.1f);
    }

    // 3D sound at a position in the world (door creak, zombie hit...)
    // Mostly-3D sound at a position (doors, cart...). Loud and clear within minDistance, still audible far away.
    public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float maxDistance = 40f)
    {
        if (clip == null) return;
        var go = new GameObject("SFX3D " + clip.name);
        go.transform.position = position;
        var s = go.AddComponent<AudioSource>();
        s.spatialBlend = 0.8f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 6f;
        s.maxDistance = maxDistance;
        s.pitch = 1f + Random.Range(-0.05f, 0.05f);
        s.volume = volume * sfxVolume;
        s.clip = clip;
        s.Play();
        Destroy(go, clip.length / Mathf.Max(0.1f, s.pitch) + 0.1f);
    }

    // Ready-made buttons for UnityEvents (pick them in the Inspector dropdown)
    public void PlayKeyPickup() => PlayClip(keyPickup);
    public void PlayDoorLocked() => PlayClip(doorLocked);
    public void PlayDoorUnlock() => PlayClip(doorUnlock);
    public void PlayQuizCorrect() => PlayClip(quizCorrect);
    public void PlayQuizWrong() => PlayClip(quizWrong);
    public void PlayEscaped() => PlayClip(escaped);
    public void PlayTimeUp() => PlayClip(timeUp);
    public void PlayAlarm()
    {
        PlayClip(alarm);
        PlayEscapeStartFlash();
    }

    // Hooked to EscapeSequence.onEscapeStarted (the alarm itself is EscapeSequence's own AudioSource)
    public void PlayEscapeStartFlash() => ScreenFlash.Flash(new Color(1f, 0.1f, 0f, 0.35f), 0.9f);
}
