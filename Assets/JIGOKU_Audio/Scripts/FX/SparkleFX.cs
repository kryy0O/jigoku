using UnityEngine;

// Twinkling sparkles around a pickup (keys) so players notice it.
// Stops by itself when the item is picked up (hidden or moved into the player's hand).
public class SparkleFX : MonoBehaviour
{
    public Color color = new Color(1f, 0.85f, 0.4f);
    public float radius = 0.4f;
    public float rate = 10f;
    public Material additiveMaterial;

    ParticleSystem ps;
    Transform startParent;

    void Start()
    {
        startParent = transform.parent;
        ps = FXUtil.NewSystem(transform, "SparkleFX", FXUtil.Additive(additiveMaterial));
        if (FXUtil.MeshBounds(transform, out Bounds b)) ps.transform.position = b.center;
        Vector3 ls = transform.lossyScale;
        ps.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, ls.x), 1f / Mathf.Max(0.001f, ls.y), 1f / Mathf.Max(0.001f, ls.z));

        var m = ps.main;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        m.startColor = color;
        m.gravityModifier = -0.02f;
        m.maxParticles = 40;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = ps.emission; e.rateOverTime = rate;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));
        ps.Play();
    }

    void Update()
    {
        // picked up into the hand -> stop sparkling
        if (ps != null && ps.isEmitting && transform.parent != startParent)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
