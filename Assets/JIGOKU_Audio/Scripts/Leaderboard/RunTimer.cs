using System;
using UnityEngine;

// Stopwatch for each level. Watches GameManager (no changes to it needed).
// Level time = from the moment the level starts until its goal is reached (deaths included).
public class RunTimer : MonoBehaviour
{
    public static RunTimer Instance { get; private set; }

    public const int Levels = 3;
    public readonly float[] splits = new float[Levels];   // 0 = not finished
    public float Current { get; private set; }            // time in the level being played
    public int TimingLevel { get; private set; } = 1;
    public bool Running { get; private set; }
    public bool Finished { get; private set; }             // won the whole run
    public float Total { get { float t = 0; foreach (var s in splits) t += s; return t; } }

    public event Action<int, float> LevelFinished;        // level number, seconds
    public event Action<float> RunFinished;               // total seconds
    public event Action RunStarted;

    GameManager.State lastState;
    int lastLevel;
    bool seen;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (!seen)
        {
            seen = true;
            lastState = gm.state; lastLevel = gm.CurrentLevel;
            if (gm.state == GameManager.State.Playing) Begin(gm.CurrentLevel);   // e.g. after Restart (scene reload)
            return;
        }

        // new run: Title -> Playing, or GameOver/Win -> Playing
        if (gm.state == GameManager.State.Playing && lastState != GameManager.State.Playing) Begin(gm.CurrentLevel);

        if (gm.state == GameManager.State.Playing && Running)
        {
            Current += Time.deltaTime;
            if (gm.CurrentLevel > lastLevel)
            {
                Finish(lastLevel);
                TimingLevel = gm.CurrentLevel;
            }
        }

        if (gm.state == GameManager.State.Win && lastState == GameManager.State.Playing && Running)
        {
            Finish(TimingLevel);
            Running = false;
            Finished = true;
            RunFinished?.Invoke(Total);
        }
        if (gm.state == GameManager.State.GameOver) Running = false;

        lastState = gm.state;
        lastLevel = gm.CurrentLevel;
    }

    void Begin(int level)
    {
        Array.Clear(splits, 0, splits.Length);
        Current = 0f;
        TimingLevel = Mathf.Clamp(level, 1, Levels);
        Running = true;
        Finished = false;
        RunStarted?.Invoke();
    }

    void Finish(int level)
    {
        if (level < 1 || level > Levels) return;
        splits[level - 1] = Current;
        LevelFinished?.Invoke(level, Current);
        Current = 0f;
    }

    public static string Format(float seconds)
    {
        if (seconds <= 0f) return "--:--.--";
        int m = (int)(seconds / 60f);
        float s = seconds - m * 60;
        return m + ":" + s.ToString("00.00", System.Globalization.CultureInfo.InvariantCulture);
    }
}
