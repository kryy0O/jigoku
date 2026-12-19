using UnityEngine;

// Shared helpers for the JIGOKU particle effects.
// Materials are normally assigned by Tools > JIGOKU > Setup Sound and Effects.
// If they are missing, a fallback material is built at runtime.
public static class FXUtil
{
    static Material fallbackAdd, fallbackAlpha;
    static Texture2D dot;

    public static Material Additive(Material assigned)
    {
        if (assigned != null) return assigned;
        if (fallbackAdd == null) fallbackAdd = Make("JIGOKU/Particles Additive", "Legacy Shaders/Particles/Additive");
        return fallbackAdd;
    }

    public static Material Alpha(Material assigned)
    {
        if (assigned != null) return assigned;
        if (fallbackAlpha == null) fallbackAlpha = Make("JIGOKU/Particles Alpha", "Legacy Shaders/Particles/Alpha Blended");
        return fallbackAlpha;
    }

    static Material Make(string shaderName, string backup)
    {
        Shader s = Shader.Find(shaderName);
        if (s == null) s = Shader.Find(backup);
        if (s == null) s = Shader.Find("Particles/Standard Unlit");
        if (s == null) s = Shader.Find("Sprites/Default");
        var m = new Material(s);
        m.mainTexture = SoftDot();
        return m;
    }

    public static Texture2D SoftDot()
    {
        if (dot != null) return dot;
        dot = Resources.Load<Texture2D>("JIGOKU/FX/fx_softdot");
        if (dot != null) return dot;
        const int N = 64;
        dot = new Texture2D(N, N, TextureFormat.RGBA32, false);
        dot.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a = a * a * (3f - 2f * a);
                dot.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        dot.Apply();
        return dot;
    }

    // Creates a child particle system that is stopped and ready to configure.
    public static ParticleSystem NewSystem(Transform parent, string name, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        var main = ps.main;
        main.playOnAwake = true;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        return ps;
    }

    public static Gradient Fade(Color a, Color b, float alphaPeakTime = 0.15f)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, alphaPeakTime), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    public static AnimationCurve Shrink(float end = 0.2f) => new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, end));
    public static AnimationCurve Grow(float start = 0.4f) => new AnimationCurve(new Keyframe(0f, start), new Keyframe(1f, 1f));

    // World-space bounds of the visible meshes under t (ignores particles).
    public static bool MeshBounds(Transform t, out Bounds b)
    {
        b = new Bounds(t.position, Vector3.zero);
        bool any = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return any;
    }
}
