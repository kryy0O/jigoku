using UnityEngine;

// One-shot particle bursts. No setup needed; call from any script:
//   BurstFX.Dust(doorPosition);        // grey dust cloud (doors sliding down)
//   BurstFX.LavaSplash(playerPosition); // orange sparks (falling in lava)
public static class BurstFX
{
    public static Material additiveMaterial, alphaMaterial;   // set by SoundManager if assigned

    public static void Dust(Vector3 pos, float size = 1f)
    {
        var ps = Make(pos, "DustBurst", FXUtil.Alpha(alphaMaterial));
        var m = ps.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * size, 2.2f * size);
        m.startSize = new ParticleSystem.MinMaxCurve(0.4f * size, 0.9f * size);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = new Color(0.45f, 0.42f, 0.38f, 0.55f);
        m.gravityModifier = 0.05f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.8f * size;
        ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // dome faces up
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FXUtil.Fade(Color.white, Color.white, 0.05f);
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, FXUtil.Grow(0.4f));
        var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.3f; lim.dampen = 0.15f;
        Fire(ps, (short)(30 * size));
    }

    public static void LavaSplash(Vector3 pos, float size = 1f)
    {
        var ps = Make(pos, "LavaSplash", FXUtil.Additive(additiveMaterial));
        var m = ps.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(3f * size, 7f * size);
        m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.18f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.25f, 0f));
        m.gravityModifier = 1.2f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.3f;
        ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FXUtil.Fade(Color.white, new Color(1f, 0.3f, 0f), 0.02f);
        Fire(ps, (short)(45 * size));
    }

    static ParticleSystem Make(Vector3 pos, string name, Material mat)
    {
        var ps = FXUtil.NewSystem(null, name, mat);
        ps.transform.position = pos;
        var m = ps.main;
        m.loop = false;
        m.duration = 2f;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.maxParticles = 100;
        m.stopAction = ParticleSystemStopAction.Destroy;   // cleans itself up
        var e = ps.emission; e.rateOverTime = 0f;
        return ps;
    }

    static void Fire(ParticleSystem ps, short count)
    {
        var e = ps.emission;
        e.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        ps.Play();
    }
}
