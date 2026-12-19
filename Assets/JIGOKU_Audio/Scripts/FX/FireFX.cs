using UnityEngine;

// Flame + rising embers + a little smoke, and flickers the nearest light.
// Put it on a torch (or any fire). By default the flame sits on top of the torch model.
public class FireFX : MonoBehaviour
{
    [Header("Look")]
    public float size = 1f;                      // 1 = torch, 3 = bonfire
    public Color coreColor = new Color(1f, 0.85f, 0.35f);
    public Color edgeColor = new Color(1f, 0.25f, 0.02f);
    public bool smoke = true;
    public bool embers = true;

    [Header("Placement")]
    public bool placeOnTopOfModel = true;
    public Vector3 extraOffset = Vector3.zero;   // nudge the flame if it's not quite right

    [Header("Light flicker")]
    public bool flickerNearestLight = true;
    public float lightSearchRadius = 2.5f;
    [Range(0f, 0.6f)] public float flickerAmount = 0.25f;

    [Header("Materials (set by the setup tool)")]
    public Material additiveMaterial;
    public Material alphaMaterial;

    Light lit;
    float baseIntensity, seed;
    Transform root;

    void Start()
    {
        root = new GameObject("FireFX").transform;
        root.SetParent(transform, false);

        Vector3 pos = transform.position;
        if (placeOnTopOfModel && FXUtil.MeshBounds(transform, out Bounds b))
            pos = new Vector3(b.center.x, b.max.y - 0.05f * size, b.center.z);
        root.position = pos + extraOffset;
        root.rotation = Quaternion.Euler(-90f, 0f, 0f);   // particle cones point along +Z -> make it point up
        // keep size independent of the torch's own scale
        Vector3 ls = transform.lossyScale;
        root.localScale = new Vector3(1f / Mathf.Max(0.001f, ls.x), 1f / Mathf.Max(0.001f, ls.y), 1f / Mathf.Max(0.001f, ls.z));

        BuildFlame();
        if (embers) BuildEmbers();
        if (smoke) BuildSmoke();

        if (flickerNearestLight) lit = FindLight(root.position);
        if (lit != null) baseIntensity = lit.intensity;
        seed = Random.value * 100f;
    }

    void BuildFlame()
    {
        var ps = FXUtil.NewSystem(root, "Flame", FXUtil.Additive(additiveMaterial));
        var m = ps.main;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f * size, 0.9f * size);
        m.startSize = new ParticleSystem.MinMaxCurve(0.18f * size, 0.32f * size);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = Color.white;
        m.maxParticles = 80;
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        var e = ps.emission; e.rateOverTime = 35f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.05f * size;
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FXUtil.Fade(coreColor, edgeColor, 0.1f);
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, FXUtil.Shrink(0.1f));
        var n = ps.noise; n.enabled = true; n.strength = 0.25f * size; n.frequency = 2f; n.scrollSpeed = 1.5f;
        ps.Play();
    }

    void BuildEmbers()
    {
        var ps = FXUtil.NewSystem(root, "Embers", FXUtil.Additive(additiveMaterial));
        var m = ps.main;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f * size, 1.4f * size);
        m.startSize = new ParticleSystem.MinMaxCurve(0.02f * size, 0.045f * size);
        m.startColor = new Color(1f, 0.55f, 0.15f);
        m.gravityModifier = -0.05f;
        m.maxParticles = 30;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = ps.emission; e.rateOverTime = 4f * size;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 15f; sh.radius = 0.06f * size;
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FXUtil.Fade(new Color(1f, 0.7f, 0.3f), new Color(1f, 0.2f, 0f), 0.05f);
        var n = ps.noise; n.enabled = true; n.strength = 0.6f; n.frequency = 1.2f;
        ps.Play();
    }

    void BuildSmoke()
    {
        var ps = FXUtil.NewSystem(root, "Smoke", FXUtil.Alpha(alphaMaterial));
        ps.transform.localPosition = new Vector3(0f, 0f, 0.35f * size);
        var m = ps.main;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.3f * size, 0.6f * size);
        m.startSize = new ParticleSystem.MinMaxCurve(0.25f * size, 0.45f * size);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = new Color(0.15f, 0.13f, 0.12f, 0.35f);
        m.maxParticles = 40;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = ps.emission; e.rateOverTime = 6f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 10f; sh.radius = 0.05f * size;
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FXUtil.Fade(Color.white, Color.white, 0.25f);
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, FXUtil.Grow(0.5f));
        ps.Play();
    }

    Light FindLight(Vector3 p)
    {
        Light best = GetComponentInChildren<Light>();
        if (best != null) return best;
        float bestD = lightSearchRadius;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional) continue;
            float d = Vector3.Distance(l.transform.position, p);
            if (d < bestD) { bestD = d; best = l; }
        }
        return best;
    }

    void Update()
    {
        if (lit == null) return;
        float f = Mathf.PerlinNoise(seed, Time.time * 6f) * 0.7f + Mathf.PerlinNoise(seed + 5f, Time.time * 17f) * 0.3f;
        lit.intensity = baseIntensity * (1f - flickerAmount + flickerAmount * 2f * f);
    }

    void OnDisable()
    {
        if (lit != null) lit.intensity = baseIntensity;
    }
}
