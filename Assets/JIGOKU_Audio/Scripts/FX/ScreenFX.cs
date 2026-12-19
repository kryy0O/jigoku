using UnityEngine;

// Camera effects: bloom (glow), colour grading per level, vignette, film grain,
// a red edge when zombies are close, and short colour pulses (damage etc.).
// Goes on the Main Camera (the setup tool adds it). If the shader can't run, it switches itself off.
[RequireComponent(typeof(Camera))]
public class ScreenFX : MonoBehaviour
{
    public static ScreenFX Instance { get; private set; }

    public Shader shader;

    [System.Serializable]
    public class Grade
    {
        public Color tint = Color.white;
        [Range(0f, 2f)] public float saturation = 1f;
        [Range(0.5f, 1.5f)] public float contrast = 1.05f;
        [Range(0f, 3f)] public float bloom = 0.8f;
        [Range(0f, 1f)] public float vignette = 0.45f;
        [Range(0f, 0.2f)] public float grain = 0.03f;
    }

    [Header("Per-level look (dark horror)")]
    public Grade lavaLook = new Grade { tint = new Color(0.9f, 0.72f, 0.68f), saturation = 0.85f, contrast = 1.18f, bloom = 0.55f, vignette = 0.75f, grain = 0.045f };
    public Grade mazeLook = new Grade { tint = new Color(0.66f, 0.72f, 0.8f), saturation = 0.6f, contrast = 1.2f, bloom = 0.35f, vignette = 0.82f, grain = 0.05f };
    public Grade townLook = new Grade { tint = new Color(0.78f, 0.8f, 0.7f), saturation = 0.55f, contrast = 1.22f, bloom = 0.5f, vignette = 0.78f, grain = 0.065f };

    [Header("Bloom (only the brightest highlights glow)")]
    [Range(0f, 3f)] public float bloomThreshold = 1.05f;
    [Range(0f, 1f)] public float softKnee = 0.3f;
    [Range(2, 7)] public int iterations = 5;

    [Header("Danger (zombies close)")]
    public Color dangerColor = new Color(0.55f, 0f, 0f, 1f);

    Material mat;
    float pulse, pulseFade = 1f, danger;
    Color pulseColor = Color.red;
    Grade cur = new Grade();

    void OnEnable() { Instance = this; }
    void OnDisable() { if (Instance == this) Instance = null; }

    // Flash a colour over the screen edges (damage, alarm...)
    public static void Pulse(Color c, float seconds)
    {
        if (Instance == null) return;
        Instance.pulseColor = c; Instance.pulse = 1f; Instance.pulseFade = 1f / Mathf.Max(0.05f, seconds);
    }

    // 0..1: how close the nearest hunting zombie is (ZombieDirector sets this)
    public static void SetDanger(float amount)
    {
        if (Instance != null) Instance.danger = Mathf.Clamp01(amount);
    }

    bool EnsureMaterial()
    {
        if (mat != null) return true;
        if (shader == null) shader = Shader.Find("Hidden/JIGOKU/ScreenFX");
        if (shader == null || !shader.isSupported) { enabled = false; return false; }
        mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        return true;
    }

    void Update()
    {
        int lvl = GameManager.Instance != null ? GameManager.Instance.CurrentLevel : 1;
        Grade g = lvl <= 1 ? lavaLook : lvl == 2 ? mazeLook : townLook;
        float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 1.5f);
        cur.tint = Color.Lerp(cur.tint, g.tint, k);
        cur.saturation = Mathf.Lerp(cur.saturation, g.saturation, k);
        cur.contrast = Mathf.Lerp(cur.contrast, g.contrast, k);
        cur.bloom = Mathf.Lerp(cur.bloom, g.bloom, k);
        cur.vignette = Mathf.Lerp(cur.vignette, g.vignette, k);
        cur.grain = Mathf.Lerp(cur.grain, g.grain, k);
        pulse = Mathf.Max(0f, pulse - Time.unscaledDeltaTime * pulseFade);
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (!EnsureMaterial()) { Graphics.Blit(src, dst); return; }

        mat.SetFloat("_Threshold", bloomThreshold);
        mat.SetFloat("_Knee", Mathf.Max(0.0001f, bloomThreshold * softKnee));
        mat.SetFloat("_Vignette", cur.vignette);
        mat.SetFloat("_Grain", cur.grain);
        mat.SetFloat("_Saturation", cur.saturation);
        mat.SetFloat("_Contrast", cur.contrast);
        mat.SetColor("_Tint", cur.tint);

        // danger (constant red edge) and pulses (short flashes) share one slot: strongest wins
        float p = Mathf.Max(pulse, danger * 0.6f);
        Color pc = pulse >= danger * 0.6f ? pulseColor : dangerColor;
        pc.a = 1f;
        mat.SetColor("_PulseColor", pc);
        mat.SetFloat("_Pulse", p);

        var fmt = src.format;
        int w = src.width / 2, h = src.height / 2;
        var mips = new RenderTexture[Mathf.Clamp(iterations, 2, 7)];
        RenderTexture cur0 = RenderTexture.GetTemporary(w, h, 0, fmt);
        Graphics.Blit(src, cur0, mat, 0);
        mips[0] = cur0;
        int count = 1;
        RenderTexture curRT = cur0;
        for (int i = 1; i < mips.Length; i++)
        {
            w /= 2; h /= 2;
            if (w < 4 || h < 4) break;
            var next = RenderTexture.GetTemporary(w, h, 0, fmt);
            Graphics.Blit(curRT, next, mat, 1);
            mips[i] = next; curRT = next; count++;
        }
        for (int i = count - 2; i >= 0; i--)
        {
            Graphics.Blit(curRT, mips[i], mat, 2);   // additive upsample
            RenderTexture.ReleaseTemporary(curRT);
            curRT = mips[i];
        }
        // the upsample passes ADD every blur level together, so divide by how many there are
        mat.SetFloat("_Intensity", cur.bloom / count);
        mat.SetTexture("_BloomTex", curRT);
        Graphics.Blit(src, dst, mat, 3);
        RenderTexture.ReleaseTemporary(curRT);
    }

    void OnDestroy()
    {
        if (mat != null) Destroy(mat);
    }
}
