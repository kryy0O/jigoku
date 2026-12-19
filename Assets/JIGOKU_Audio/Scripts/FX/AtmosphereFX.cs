using UnityEngine;

// Floating particles that fill the air around the camera, different per level:
//   Level 1: embers rising from the lava · Level 2: cold dust drifting in the maze · Level 3: ash falling on the burning town
// One emitter box follows the camera; particles live in world space so the air feels full everywhere.
public class AtmosphereFX : MonoBehaviour
{
    public Material additiveMaterial;
    public Material alphaMaterial;
    public Vector3 boxSize = new Vector3(36f, 16f, 36f);
    [Range(0f, 3f)] public float density = 1f;

    ParticleSystem embers, dust, ash, ashEmbers;
    Transform cam;
    int shownLevel = -1;

    void Start()
    {
        embers = Make("Atmos Embers", FXUtil.Additive(additiveMaterial), p =>
        {
            var m = p.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.3f, 0.05f));
            m.gravityModifier = -0.03f;
            var e = p.emission; e.rateOverTime = 45f * density;
            var n = p.noise; n.enabled = true; n.strength = 0.5f; n.frequency = 0.4f; n.scrollSpeed = 0.2f;
            var c = p.colorOverLifetime; c.enabled = true; c.color = FXUtil.Fade(Color.white, new Color(1f, 0.3f, 0.1f), 0.15f);
        });
        dust = Make("Atmos Dust", FXUtil.Alpha(alphaMaterial), p =>
        {
            var m = p.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.1f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            m.startColor = new Color(0.75f, 0.82f, 0.9f, 0.35f);
            var e = p.emission; e.rateOverTime = 35f * density;
            var n = p.noise; n.enabled = true; n.strength = 0.15f; n.frequency = 0.25f; n.scrollSpeed = 0.05f;
            var c = p.colorOverLifetime; c.enabled = true; c.color = FXUtil.Fade(Color.white, Color.white, 0.3f);
        });
        ash = Make("Atmos Ash", FXUtil.Alpha(alphaMaterial), p =>
        {
            var m = p.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.11f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.55f, 0.52f, 0.75f), new Color(0.25f, 0.24f, 0.23f, 0.75f));
            m.gravityModifier = 0.015f;
            var e = p.emission; e.rateOverTime = 70f * density;
            var n = p.noise; n.enabled = true; n.strength = 0.6f; n.frequency = 0.3f; n.scrollSpeed = 0.3f;
            var c = p.colorOverLifetime; c.enabled = true; c.color = FXUtil.Fade(Color.white, Color.white, 0.1f);
            var r = p.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
        });
        ashEmbers = Make("Atmos Town Embers", FXUtil.Additive(additiveMaterial), p =>
        {
            var m = p.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            m.startColor = new Color(1f, 0.5f, 0.15f);
            m.gravityModifier = -0.05f;
            var e = p.emission; e.rateOverTime = 12f * density;
            var n = p.noise; n.enabled = true; n.strength = 0.8f; n.frequency = 0.5f;
            var c = p.colorOverLifetime; c.enabled = true; c.color = FXUtil.Fade(Color.white, new Color(1f, 0.2f, 0f), 0.1f);
        });
    }

    ParticleSystem Make(string name, Material mat, System.Action<ParticleSystem> setup)
    {
        var ps = FXUtil.NewSystem(transform, name, mat);
        var m = ps.main;
        m.loop = true;
        m.maxParticles = 600;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.scalingMode = ParticleSystemScalingMode.Local;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = boxSize;
        setup(ps);
        return ps;
    }

    void LateUpdate()
    {
        if (cam == null)
        {
            var c = Camera.main;
            if (c == null) return;
            cam = c.transform;
        }
        transform.position = cam.position;

        int lvl = GameManager.Instance != null ? GameManager.Instance.CurrentLevel : 1;
        if (lvl == shownLevel) return;
        shownLevel = lvl;
        Set(embers, lvl <= 1);
        Set(dust, lvl == 2);
        Set(ash, lvl >= 3);
        Set(ashEmbers, lvl >= 3);
    }

    static void Set(ParticleSystem ps, bool on)
    {
        if (ps == null) return;
        if (on && !ps.isPlaying) ps.Play();
        if (!on && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
