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
    public Look mazeFog = new Look { fogColor = new Color(0.09f, 0.07f, 0.06f), density = 0.018f };
    public Look townFog = new Look { fogColor = new Color(0.13f, 0.13f, 0.12f), density = 0.014f };
    public float fadeSeconds = 2.5f;

    [Header("Level 3: dark but visible")]
    [Tooltip("Multiplies the scene's ambient light in Level 3 (1 = unchanged)")]
    public float townAmbientBoost = 1.9f;
    [Tooltip("Soft light that follows the player in Level 3 so the ground around you is visible")]
    public bool townPlayerLight = true;
    public float playerLightRange = 11f, playerLightIntensity = 1.4f;

    bool origFog; Color origColor; float origDensity; FogMode origMode;
    Color origAmbient; float origAmbientIntensity; float curBoost = 1f;
    Light playerLight;
    Color curColor; float curDensity;

    void Start()
    {
        origFog = RenderSettings.fog; origColor = RenderSettings.fogColor;
        origDensity = RenderSettings.fogDensity; origMode = RenderSettings.fogMode;
        origAmbient = RenderSettings.ambientLight; origAmbientIntensity = RenderSettings.ambientIntensity;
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
        bool town = l == townFog;
        curBoost = Mathf.Lerp(curBoost, town ? townAmbientBoost : 1f, k);
        Apply();
        UpdatePlayerLight(town);
    }

    void UpdatePlayerLight(bool town)
    {
        if (!townPlayerLight) { if (playerLight != null) playerLight.enabled = false; return; }
        if (playerLight == null)
        {
            if (!town) return;
            var p = JigokuMats.Player();
            if (p == null) return;
            playerLight = new GameObject("JIGOKU player light").AddComponent<Light>();
            playerLight.transform.SetParent(p, false);
            playerLight.transform.localPosition = new Vector3(0f, 2.6f, 0.4f);
            playerLight.type = LightType.Point; playerLight.shadows = LightShadows.None;
            playerLight.color = new Color(0.95f, 0.88f, 0.75f);
            playerLight.intensity = 0f;
        }
        playerLight.range = playerLightRange;
        playerLight.intensity = Mathf.MoveTowards(playerLight.intensity, town ? playerLightIntensity : 0f, Time.unscaledDeltaTime);
        playerLight.enabled = playerLight.intensity > 0.01f;
    }

    void Apply()
    {
        RenderSettings.fog = curDensity > 0.0005f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = curColor;
        RenderSettings.fogDensity = curDensity;
        RenderSettings.ambientLight = origAmbient * curBoost;
        RenderSettings.ambientIntensity = origAmbientIntensity * curBoost;
    }

    void OnDisable()
    {
        RenderSettings.fog = origFog; RenderSettings.fogColor = origColor;
        RenderSettings.fogDensity = origDensity; RenderSettings.fogMode = origMode;
        RenderSettings.ambientLight = origAmbient; RenderSettings.ambientIntensity = origAmbientIntensity;
    }
}
