using UnityEngine;

// A stone nozzle in the wall that breathes fire across the corridor.
// Put it ON a wall, blue arrow (forward) pointing into the corridor.
// Cycle: hiss + glowing nozzle (warning) → FIRE (deadly, uses the "FallZone" tag) → cool down.
public class FlameJetTrap : MonoBehaviour
{
    public float length = 3f;
    public float height = 1.1f;          // nozzle height above the floor
    public float period = 4.2f, warnTime = 0.8f, fireTime = 1.6f;
    public float offset = 0f;
    public bool warningSkeleton = true;    // a charred skeleton in the fire's path

    ParticleSystem fire, smoke;
    BoxCollider killZone;
    Light glow;
    Renderer nozzle;
    Material cold, hot;
    AudioSource src;
    int lastStage = -1;

    void Start()
    {
        var stone = JigokuMats.Get(new Color(0.11f, 0.1f, 0.09f), 0.1f);
        cold = JigokuMats.Get(new Color(0.08f, 0.07f, 0.06f), 0.3f, 0.6f);
        hot = JigokuMats.Get(new Color(0.3f, 0.05f, 0.02f), 0.3f, 0.6f, new Color(3f, 0.6f, 0.05f));
        JigokuMats.Part(PrimitiveType.Cube, transform, new Vector3(0, height, 0.06f), new Vector3(0.6f, 0.6f, 0.14f), stone, null, false, "Plate");
        nozzle = JigokuMats.Part(PrimitiveType.Cylinder, transform, new Vector3(0, height, 0.2f), new Vector3(0.22f, 0.12f, 0.22f), cold, new Vector3(90, 0, 0), false, "Nozzle").GetComponent<Renderer>();

        var root = JigokuMats.Pivot(transform, new Vector3(0, height, 0.3f), "Fire");
        fire = FXUtil.NewSystem(root, "Flames", FXUtil.Additive(null));
        var m = fire.main;
        m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(length * 1.6f, length * 2.2f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.maxParticles = 300;
        var e = fire.emission; e.rateOverTime = 120f;
        var sh = fire.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 9f; sh.radius = 0.08f;
        var col = fire.colorOverLifetime; col.enabled = true;
        col.color = FXUtil.Fade(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.15f, 0.02f), 0.05f);
        var sz = fire.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, FXUtil.Grow(0.3f));
        fire.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        smoke = FXUtil.NewSystem(root, "Smoke", FXUtil.Alpha(null));
        var sm = smoke.main;
        sm.loop = true; sm.simulationSpace = ParticleSystemSimulationSpace.World;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        sm.startColor = new Color(0.12f, 0.11f, 0.1f, 0.5f);
        var se = smoke.emission; se.rateOverTime = 10f;
        var ssh = smoke.shape; ssh.shapeType = ParticleSystemShapeType.Cone; ssh.angle = 20f; ssh.radius = 0.05f;
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        glow = new GameObject("Fire light").AddComponent<Light>();
        glow.transform.SetParent(root, false);
        glow.transform.localPosition = new Vector3(0, 0, length * 0.5f);
        glow.type = LightType.Point; glow.color = new Color(1f, 0.45f, 0.1f); glow.range = length * 2f; glow.intensity = 0f; glow.shadows = LightShadows.None;

        var kz = new GameObject("Fire kill zone");
        kz.transform.SetParent(transform, false);
        kz.tag = "FallZone";
        killZone = kz.AddComponent<BoxCollider>();
        killZone.isTrigger = true;
        killZone.center = new Vector3(0, height, 0.3f + length * 0.5f);
        killZone.size = new Vector3(0.9f, 1.2f, length);
        killZone.enabled = false;
        src = JigokuMats.Source3D(gameObject, 25f);
        if (warningSkeleton) SkeletonProp.Spawn(transform, new Vector3(0.35f, 0f, 0.5f + length * 0.35f), Random.Range(60f, 120f), true, false, true);
    }

    void Update()
    {
        float c = Mathf.Repeat(Time.time + offset, period);
        float quiet = period - warnTime - fireTime;
        int stage = c < quiet ? 0 : c < quiet + warnTime ? 1 : 2;

        if (stage != lastStage)
        {
            if (stage == 1) { smoke.Play(); var h = JigokuAutoSetup.Sfx("flame_hiss"); if (h != null) src.PlayOneShot(h, 0.8f); }
            if (stage == 2) { fire.Play(); var b = JigokuAutoSetup.Sfx("flame_burst"); if (b != null) src.PlayOneShot(b); }
            if (stage == 0) { fire.Stop(true, ParticleSystemStopBehavior.StopEmitting); smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
            lastStage = stage;
        }
        killZone.enabled = stage == 2 && c > quiet + warnTime + 0.1f;
        nozzle.sharedMaterial = stage == 0 ? cold : hot;
        float target = stage == 2 ? 3.5f + Mathf.PerlinNoise(Time.time * 12f, 0f) * 1.5f : stage == 1 ? 0.6f : 0f;
        glow.intensity = Mathf.MoveTowards(glow.intensity, target, Time.deltaTime * 20f);
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.8f);
        Gizmos.DrawWireCube(new Vector3(0, height, 0.3f + length / 2), new Vector3(0.9f, 1.2f, length));
    }
}
