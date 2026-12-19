using UnityEngine;

// Changes the fog when the level changes: red haze over the lava, cold mist in the maze,
// sickly green smoke in Ashford Town. Fades smoothly. Put it on any object (the setup tool uses SoundManager).
public class LevelAtmosphere : MonoBehaviour
{
    [System.Serializable]
    public class Look
    {
        public bool fog = true;
        public Color fogColor = Color.gray;
        [Range(0f, 0.1f)] public float density = 0.02f;
    }

    public Look lavaFog = new Look { fogColor = new Color(0.09f, 0.015f, 0.01f), density = 0.02f };
    public Look mazeFog = new Look { fogColor = new Color(0.02f, 0.025f, 0.035f), density = 0.04f };
    public Look townFog = new Look { fogColor = new Color(0.07f, 0.075f, 0.06f), density = 0.03f };
    public float fadeSeconds = 2.5f;

    bool origFog; Color origColor; float origDensity; FogMode origMode;
    Color curColor; float curDensity;

    void Start()
    {
        origFog = RenderSettings.fog; origColor = RenderSettings.fogColor;
        origDensity = RenderSettings.fogDensity; origMode = RenderSettings.fogMode;
        var l = Current();
        curColor = l.fogColor; curDensity = l.fog ? l.density : 0f;
        Apply();
    }

    Look Current()
    {
        int lvl = GameManager.Instance != null ? GameManager.Instance.CurrentLevel : 1;
        return lvl <= 1 ? lavaFog : lvl == 2 ? mazeFog : townFog;
    }

    void Update()
    {
        var l = Current();
        float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f / Mathf.Max(0.1f, fadeSeconds));
        curColor = Color.Lerp(curColor, l.fogColor, k);
        curDensity = Mathf.Lerp(curDensity, l.fog ? l.density : 0f, k);
        Apply();
    }

    void Apply()
    {
        RenderSettings.fog = curDensity > 0.0005f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = curColor;
        RenderSettings.fogDensity = curDensity;
    }

    void OnDisable()
    {
        RenderSettings.fog = origFog; RenderSettings.fogColor = origColor;
        RenderSettings.fogDensity = origDensity; RenderSettings.fogMode = origMode;
    }
}
