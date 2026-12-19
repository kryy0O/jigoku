using UnityEngine;

// A strip of lava across a corridor with stepping stones to jump on.
// Blue arrow (forward) = the direction you walk through it. Size = corridor width × length of lava.
// Walking into the lava = same as Level 1's lava ("FallZone" tag). Stones are solid.
public class LavaJumpTrap : MonoBehaviour
{
    public float width = 3f;        // across the corridor
    public float length = 5.5f;     // along the corridor
    public int stones = 2;
    public float stoneHeight = 0.45f;
    public bool warningSkeleton = true;    // a skeleton at the edge, reaching toward the lava

    void Start()
    {
        var lava = JigokuMats.Get(new Color(0.35f, 0.05f, 0.01f), 0.85f, 0f, new Color(2.8f, 0.55f, 0.06f));
        var crust = JigokuWalls.LavaRock();
        var stone = JigokuMats.Get(new Color(0.13f, 0.12f, 0.11f), 0.15f);

        // glowing lava surface + darker crust around the edges
        JigokuMats.Part(PrimitiveType.Cube, transform, new Vector3(0, 0.02f, 0), new Vector3(width, 0.04f, length), lava, null, false, "Lava");
        if (crust != null)
        {
            JigokuMats.Part(PrimitiveType.Cube, transform, new Vector3(0, 0.03f, -length / 2 - 0.15f), new Vector3(width, 0.06f, 0.3f), crust, null, false, "Crust");
            JigokuMats.Part(PrimitiveType.Cube, transform, new Vector3(0, 0.03f, length / 2 + 0.15f), new Vector3(width, 0.06f, 0.3f), crust, null, false, "Crust");
        }

        // stepping stones (solid), zig-zag across
        for (int i = 0; i < stones; i++)
        {
            float z = -length / 2 + (i + 1) * length / (stones + 1);
            float x = (i % 2 == 0 ? -1 : 1) * width * 0.18f;
            JigokuMats.Part(PrimitiveType.Cube, transform, new Vector3(x, stoneHeight / 2, z), new Vector3(0.95f, stoneHeight, 0.95f), stone, new Vector3(0, 12f * i, 0), true, "Stepping stone");
        }

        var kz = new GameObject("Lava kill zone");
        kz.transform.SetParent(transform, false);
        kz.tag = "FallZone";
        var box = kz.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0, 0.15f, 0);
        box.size = new Vector3(width, 0.3f, length);

        // bubbles + glow + sound
        var ps = FXUtil.NewSystem(transform, "Lava bubbles", FXUtil.Additive(null));
        ps.transform.localPosition = new Vector3(0, 0.08f, 0);
        var m = ps.main;
        m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.7f, 0.2f), new Color(1f, 0.25f, 0f));
        m.maxParticles = 150;
        var e = ps.emission; e.rateOverTime = 18f * width * length / 15f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, 0.05f, length);
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FXUtil.Fade(Color.white, new Color(1f, 0.2f, 0f), 0.05f);
        ps.Play();

        var l = new GameObject("Lava light").AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.transform.localPosition = new Vector3(0, 0.8f, 0);
        l.type = LightType.Point; l.color = new Color(1f, 0.35f, 0.08f); l.range = Mathf.Max(width, length) * 1.4f; l.intensity = 2.2f; l.shadows = LightShadows.None;
        l.gameObject.AddComponent<LightPulse>();

        var amb = gameObject.AddComponent<AmbientLoop3D>();
        amb.clip = Resources.Load<AudioClip>("JIGOKU/Ambience/amb_lava");
        amb.volume = 0.55f; amb.hearFromDistance = 14f; amb.fullVolumeWithin = 2f;

        if (warningSkeleton)
            SkeletonProp.Spawn(transform, new Vector3(width * 0.22f, 0f, -length / 2 - 1.55f), Random.Range(-15f, 15f), false, true, false);
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.35f, 0.05f, 0.85f);
        Gizmos.DrawWireCube(new Vector3(0, 0.15f, 0), new Vector3(width, 0.3f, length));
        Gizmos.DrawLine(Vector3.zero, new Vector3(0, 0, length / 2 + 0.6f));
    }
}
