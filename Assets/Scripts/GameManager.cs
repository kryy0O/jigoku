using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// 3 lives for the whole game (losing one -> Respawn at Checkpoint)
// 5 minutes timer for each level; timer resets after clearing one level (out of time -> Game Over)
// Handles Title screen, Game Over screen, and Win screen
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum State { Title, Playing, GameOver, Win }

    [Header("Settings")]
    public int maxLives = 3;
    public int totalLevels = 3;
    public float timePerLevelSeconds = 300f;   // 5 minutes per level
    public bool lockCursorWhilePlaying = true; 

    [Header("Screens")]
    public GameObject titlePanel;
    public GameObject hudPanel;        
    public GameObject gameOverPanel;
    public GameObject winPanel;        

    [Header("HUD")]
    public GameObject[] hearts;
    public TMP_Text timerText;
    public TMP_Text levelText;          

    [Header("Hints")]
    public TMP_Text promptText;
    public TMP_Text hintText;

    [Header("Other texts")]
    public TMP_Text gameOverReasonText;
    public TMP_Text winSummaryText;

    float hintTimeLeft;
    string hintMessage = "";       // Timed message (pickups, countdown)
    string objectiveMessage = "";  // Shows objective when no timed message is active

    public State state { get; private set; }
    public int Lives { get; private set; }
    public int CurrentLevel { get; private set; }   
    public float TimeLeft { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        ResetRun();
        SetState(State.Title);
    }

    void Update()
    {
        if (state != State.Playing) return;

        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            GameOver("Time's up!");
        }
        
        // When a timed message runs out, fall back to the objective (or hide)
        if (hintTimeLeft > 0f)
        {
            hintTimeLeft -= Time.deltaTime;
            if (hintTimeLeft <= 0f) RefreshHint();
        }

        UpdateHud();
    }

    // Runs after every other script's Update, so menus always get a free cursor
    void LateUpdate()
    {
        if (state != State.Playing)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    // When the player dies, returns true if they still have lives -> respawn; false if game over
    public bool LoseLife()
    {
        if (state != State.Playing) return false;

        Lives--;
        if (Lives <= 0)
        {
            Lives = 0;
            UpdateHud();
            GameOver("Out of lives!");
            return false;
        }
        UpdateHud();
        return true;
    }

    // When the player touches a level's goal, only counts if it's the goal of the current level
    // Touching an old goal again does nothing
    public bool LevelCleared(int levelNumber)
    {
        if (state != State.Playing) return false;
        if (levelNumber != CurrentLevel) return false;

        if (CurrentLevel >= totalLevels)
        {
            if (winSummaryText != null)
                winSummaryText.text = "Lives left: " + Lives;
            SetState(State.Win);
            return true;
        }

        CurrentLevel++;
        TimeLeft = timePerLevelSeconds; // Reset 5 minutes for the next level
        UpdateHud();
        return false;
    }

    // Prompt in the bottom-centre text, e.g. "Press E to pull lever"
    // Call every frame while the player is looking at something, and SetPrompt("") when they look away
    public void SetPrompt(string text)
    {
        lastPrompt = text ?? "";
        if (string.IsNullOrEmpty(text)) text = idlePrompt; // nothing to interact with -> show the idle tip (e.g. sprint)
        if (promptText == null) return;
        bool show = state == State.Playing && !string.IsNullOrEmpty(text);
        if (promptText.gameObject.activeSelf != show) promptText.gameObject.SetActive(show);
        if (show && promptText.text != text) promptText.text = text;
    }

    string lastPrompt = "";
    string idlePrompt = "";

    // Tip in the bottom-centre text that shows whenever there's no "[E]" prompt, e.g. "Hold [Shift] to sprint". "" clears it.
    public void SetIdlePrompt(string text)
    {
        text = text ?? "";
        if (idlePrompt == text) return;
        idlePrompt = text;
        SetPrompt(lastPrompt);
    }

    // Timed message in the top-centre text, e.g. "Picked up Rust Key"
    // Overwrite the Objective
    public void ShowHint(string text, float seconds = 4f)
    {
        if (state != State.Playing) return;
        hintMessage = text;
        hintTimeLeft = seconds;
        RefreshHint();
    }

    // Objective in the top-centre text
    public void SetObjective(string text)
    {
        objectiveMessage = text ?? "";
        RefreshHint();
    }

    // Hide any timed message right away (the objective, if any, comes back)
    public void ClearHint()
    {
        hintTimeLeft = 0f;
        RefreshHint();
    }

    void RefreshHint()
    {
        if (hintText == null) return;
        string t = hintTimeLeft > 0f ? hintMessage : objectiveMessage;
        bool show = state == State.Playing && !string.IsNullOrEmpty(t);
        if (hintText.gameObject.activeSelf != show) hintText.gameObject.SetActive(show);
        if (show && hintText.text != t) hintText.text = t;
    }

    // Title screen "Start" button
    public void StartGame()
    {
        ResetRun();
        SetState(State.Playing);
    }

    // Game Over / Win "Restart/Play Again" button: reloads the scene and starts a fresh run
    public void RestartGame()
    {
        SceneManager.sceneLoaded -= OnRestartSceneLoaded;
        SceneManager.sceneLoaded += OnRestartSceneLoaded;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnRestartSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnRestartSceneLoaded;
        ResetRun();
        SetState(State.Playing);
    }

    // Quit button: closes the game (in the Editor it stops Play mode)
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Lets other scripts end the run straight away, e.g. the Level 3 escape timer running out
    public void TriggerGameOver(string reason)
    {
        if (state == State.Playing) GameOver(reason);
    }

    void GameOver(string reason)
    {
        if (gameOverReasonText != null) gameOverReasonText.text = reason;
        SetState(State.GameOver);
    }

    void ResetRun()
    {
        Lives = maxLives;
        CurrentLevel = 1;
        TimeLeft = timePerLevelSeconds;
        objectiveMessage = "";
        idlePrompt = "";
        ClearHint();
        SetPrompt("");
        UpdateHud();
    }

    public float winPanelDelay = 3f;
    Coroutine winPanelRoutine;

    System.Collections.IEnumerator ShowWinPanelAfterDelay()
    {
        yield return new WaitForSecondsRealtime(winPanelDelay); 
        winPanelRoutine = null;
        if (state == State.Win && winPanel != null) winPanel.SetActive(true);
    }

    void SetState(State newState)
    {
        if (winPanelRoutine != null) { StopCoroutine(winPanelRoutine); winPanelRoutine = null; }

        state = newState;
        Time.timeScale = (state == State.Playing) ? 1f : 0f;

        if (titlePanel != null) titlePanel.SetActive(state == State.Title);
        if (hudPanel != null) hudPanel.SetActive(state == State.Playing);
        if (gameOverPanel != null) gameOverPanel.SetActive(state == State.GameOver);
        if (winPanel != null)
        {
            bool delayWin = state == State.Win && winPanelDelay > 0f;
            winPanel.SetActive(state == State.Win && !delayWin);
            if (delayWin) winPanelRoutine = StartCoroutine(ShowWinPanelAfterDelay());
        }

        if (state == State.Playing && lockCursorWhilePlaying)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else if (state != State.Playing)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        RefreshHint();
        UpdateHud();
    }

    Color timerNormalColor = Color.white;
    bool timerColorSaved;

    void UpdateHud()
    {
        if (hearts != null)
        {
            for (int i = 0; i < hearts.Length; i++)
                if (hearts[i] != null) hearts[i].SetActive(i < Lives);
        }

        if (timerText != null)
        {
            timerText.text = FormatTime(TimeLeft);
            if (!timerColorSaved) { timerNormalColor = timerText.color; timerColorSaved = true; }
            timerText.color = (TimeLeft <= 60f) ? Color.red : timerNormalColor; // Timer turns red in the last minute
        }

        if (levelText != null)
            levelText.text = "Level " + CurrentLevel;
    }

    static string FormatTime(float t)
    {
        int total = Mathf.CeilToInt(t);
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }
}