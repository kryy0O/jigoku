using System.Collections.Generic;
using UnityEngine;

// Small helper: shared runtime materials + primitive building for the dolls and traps.
public static class JigokuMats
{
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    public static Material Get(Color albedo, float smooth = 0.3f, float metal = 0f, Color? emission = null)
    {
        Color e = emission ?? Color.black;
        string key = albedo + "|" + smooth + "|" + metal + "|" + e;
        if (cache.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(Shader.Find("Standard")) { color = albedo, name = "JIGOKU runtime" };
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", metal);
        if (e.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", e); }
        cache[key] = m;
        return m;
    }

    // A primitive with no collider unless asked, local position/rotation/scale, and a material.
    public static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat,
                                 Vector3? euler = null, bool keepCollider = false, string name = null)
    {
        var go = GameObject.CreatePrimitive(type);
        if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
        go.name = name ?? type.ToString();
        var t = go.transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
        t.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        return t;
    }

    public static Transform Pivot(Transform parent, Vector3 pos, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    public static AudioSource Source3D(GameObject go, float maxDist, float vol = 1f)
    {
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 2.5f; s.maxDistance = maxDist; s.dopplerLevel = 0f; s.volume = vol;
        return s;
    }

    // Flowing lava surface: custom shader if available, otherwise Standard with an orange glow.
    static Material lava;
    public static Material Lava()
    {
        if (lava != null) return lava;
        var sh = Shader.Find("JIGOKU/Lava");
        if (sh != null && sh.isSupported)
        {
            lava = new Material(sh) { name = "JIGOKU lava" };
            var noise = Resources.Load<Texture2D>("JIGOKU/FX/jigoku_lava_noise");
            lava.SetTexture("_NoiseTex", noise != null ? noise : JigokuProcTex.LavaNoise());
        }
        else
        {
            lava = Get(new Color(0.5f, 0.08f, 0.0f), 0.8f, 0f, new Color(1.0f, 0.3f, 0.02f));
        }
        return lava;
    }

    public static Transform Player()
    {
        var pm = Object.FindFirstObjectByType<PlayerMove>();
        return pm != null ? pm.transform : null;
    }
}
