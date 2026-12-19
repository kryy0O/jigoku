using UnityEngine;

// Ancient-dungeon wall spikes. Put it ON a wall, blue arrow (forward) pointing into the corridor.
// Cycle: quiet → warning (clicks + plate glows red) → spikes SHOOT out (deadly) → retract.
// Touching extended spikes = same as touching lava (uses the team's "FallZone" tag).
public class SpikeWallTrap : MonoBehaviour
{
    public Vector2 size = new Vector2(1.8f, 1.6f);   // width, height of the spike plate
    public float reach = 1.1f;                       // how far spikes stick out
    public float period = 3.2f;
    public float offset = 0f;                        // so neighbouring traps don't fire together
    public float warnTime = 0.6f, outTime = 0.7f;
    public bool warningSkeleton = true;    // remains of a previous victim lying under the spikes

    Transform spikes;
    BoxCollider killZone;
    Renderer plate;
    Material plateIdle, plateWarn;
    AudioSource src;
    int lastStage = -1;

    void Start()
    {
        var stone = JigokuMats.Get(new Color(0.12f, 0.11f, 0.1f), 0.15f);
        var metal = JigokuMats.Get(new Color(0.35f, 0.32f, 0.3f), 0.7f, 0.8f);
        var rust = JigokuMats.Get(new Color(0.3f, 0.08f, 0.04f), 0.4f, 0.5f);
        plateIdle = stone;
        plateWarn = JigokuMats.Get(new Color(0.25f, 0.04f, 0.02f), 0.2f, 0f, new Color(1.5f, 0.1f, 0f));

        plate = JigokuMats.Part(PrimitiveType.Cube, transform, new Vector3(0, size.y / 2, 0.03f), new Vector3(size.x, size.y, 0.08f), stone, null, false, "Spike plate").GetComponent<Renderer>();
        spikes = JigokuMats.Pivot(transform, new Vector3(0, 0, -reach), "Spikes");
        int cols = Mathf.Max(2, Mathf.RoundToInt(size.x / 0.35f)), rows = Mathf.Max(2, Mathf.RoundToInt(size.y / 0.35f));
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
            {
                var p = new Vector3(-size.x / 2 + (x + 0.5f) * size.x / cols, (y + 0.5f) * size.y / rows, reach * 0.5f);
                JigokuMats.Part(PrimitiveType.Cube, spikes, p, new Vector3(0.07f, 0.07f, reach), (x + y) % 3 == 0 ? rust : metal, new Vector3(0, 0, 45), false, "Spike");
                JigokuMats.Part(PrimitiveType.Cube, spikes, p + new Vector3(0, 0, reach * 0.5f), new Vector3(0.035f, 0.035f, 0.12f), metal, new Vector3(0, 0, 45), false, "Tip");
            }

        var kz = new GameObject("Spike kill zone");
        kz.transform.SetParent(transform, false);
        kz.tag = "FallZone";
        killZone = kz.AddComponent<BoxCollider>();
        killZone.isTrigger = true;
        killZone.center = new Vector3(0, size.y / 2, reach * 0.5f + 0.05f);
        killZone.size = new Vector3(size.x, size.y, reach);
        killZone.enabled = false;
        src = JigokuMats.Source3D(gameObject, 22f);
        if (warningSkeleton) SkeletonProp.Spawn(transform, new Vector3(Random.Range(-0.4f, 0.4f), 0f, reach + 0.25f), Random.Range(70f, 110f), false, false, false);
    }

    void Update()
    {
        float c = Mathf.Repeat(Time.time + offset, period);
        float quiet = period - warnTime - outTime - 0.4f;
        int stage = c < quiet ? 0 : c < quiet + warnTime ? 1 : c < quiet + warnTime + outTime ? 2 : 3;

        float z;
        if (stage == 2) z = Mathf.Lerp(-reach, 0f, Mathf.Clamp01((c - quiet - warnTime) / 0.08f));     // shoot out fast
        else if (stage == 3) z = Mathf.Lerp(0f, -reach, Mathf.Clamp01((c - quiet - warnTime - outTime) / 0.4f));
        else z = -reach;
        spikes.localPosition = new Vector3(0, 0, z);
        killZone.enabled = stage == 2;
        plate.sharedMaterial = stage == 1 ? plateWarn : plateIdle;

        if (stage != lastStage)
        {
            var clip = stage == 1 ? JigokuAutoSetup.Sfx("trap_click") : stage == 2 ? JigokuAutoSetup.Sfx("spike_out") : null;
            if (clip != null) src.PlayOneShot(clip);
            lastStage = stage;
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.2f, 0.1f, 0.8f);
        Gizmos.DrawWireCube(new Vector3(0, size.y / 2, reach / 2), new Vector3(size.x, size.y, reach));
        Gizmos.DrawLine(new Vector3(0, size.y / 2, 0), new Vector3(0, size.y / 2, reach + 0.4f));
    }
}
