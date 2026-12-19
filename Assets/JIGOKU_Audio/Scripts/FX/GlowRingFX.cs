using UnityEngine;

// Golden motes rising from a ring: marks checkpoints so players see them from far away.
// Placed at the bottom-centre of the object's collider (or mesh).
public class GlowRingFX : MonoBehaviour
{
    public Color color = new Color(1f, 0.8f, 0.3f);
    public float radius = 0f;          // 0 = fit to the object
    public float rate = 18f;
    public Material additiveMaterial;

    void Start()
    {
        var ps = FXUtil.NewSystem(transform, "GlowRingFX", FXUtil.Additive(additiveMaterial));

        Bounds b;
        var col = GetComponent<Collider>();
        if (col != null) b = col.bounds;
        else if (!FXUtil.MeshBounds(transform, out b)) b = new Bounds(transform.position, Vector3.one);

        float r = radius > 0f ? radius : Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 0.9f, 0.4f, 3f);
        ps.transform.position = new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);
        ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        Vector3 ls = transform.lossyScale;
        ps.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, ls.x), 1f / Mathf.Max(0.001f, ls.y), 1f / Mathf.Max(0.001f, ls.z));

        var m = ps.main;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        m.startColor = color;
        m.maxParticles = 80;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = ps.emission; e.rateOverTime = rate;
        // cone with 0 degrees = particles go straight up, spawned on a thin ring
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 0f; sh.radius = r; sh.radiusThickness = 0.1f;
        var c = ps.colorOverLifetime; c.enabled = true; c.color = FXUtil.Fade(color, new Color(1f, 0.5f, 0.1f), 0.2f);
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, FXUtil.Shrink(0.2f));
        ps.Play();
    }
}
