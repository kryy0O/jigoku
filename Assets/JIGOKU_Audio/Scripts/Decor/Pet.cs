using UnityEngine;

// Toy pets that wander around (they avoid walls and traps):
//   Dog (wags, barks, follows you for a bit) · Cat (meows, tail sways) · Snake (slithers, hisses)
//   Bunny (hops, squeaks) · Chick (hops, pecks, cheeps)
// Bodies are built from simple shapes at Play; in the editor you see a small wire box.
public class Pet : MonoBehaviour
{
    public enum Kind { Dog, Cat, Snake, Bunny, Chick }
    public Kind kind = Kind.Dog;
    public float speed = 1.1f;
    public float hearDistance = 6f;

    Transform body, head, tail, legsRoot;
    Transform[] legs = new Transform[0];
    Transform[] segments = new Transform[0];
    Vector3[] trail = new Vector3[0];
    AudioSource src;
    Transform player;
    float t, nextTurn, nextSound, followUntil, hopPhase;
    float floorY;

    void Start()
    {
        floorY = transform.position.y;
        body = new GameObject("Pet body").transform;
        body.SetParent(transform, false);
        src = JigokuMats.Source3D(gameObject, 18f, 0.9f);
        switch (kind)
        {
            case Kind.Dog: BuildQuadruped(new Color(0.62f, 0.42f, 0.22f), new Color(0.35f, 0.2f, 0.1f), 1.0f, false); speed = 1.6f; break;
            case Kind.Cat: BuildQuadruped(new Color(0.15f, 0.15f, 0.17f), new Color(0.95f, 0.8f, 0.2f), 0.8f, true); speed = 1.2f; break;
            case Kind.Snake: BuildSnake(); speed = 0.9f; break;
            case Kind.Bunny: BuildBunny(); speed = 1.0f; break;
            case Kind.Chick: BuildChick(); speed = 0.8f; break;
        }
        nextSound = Time.time + Random.Range(2f, 8f);
        t = Random.value * 10f;
    }

    void Update()
    {
        if (player == null) player = JigokuMats.Player();
        t += Time.deltaTime;
        float d = player != null ? Vector3.Distance(player.position, transform.position) : 99f;

        // dogs follow you for a while when you come close
        if (kind == Kind.Dog && d < 4f) followUntil = Time.time + 6f;
        bool follow = kind == Kind.Dog && Time.time < followUntil && player != null && d > 1.6f;

        Vector3 fwd = transform.forward;
        if (follow)
        {
            Vector3 to = player.position - transform.position; to.y = 0;
            if (to.sqrMagnitude > 0.01f) fwd = Vector3.Slerp(fwd, to.normalized, Time.deltaTime * 4f);
        }
        else if (Time.time > nextTurn)
        {
            nextTurn = Time.time + Random.Range(2f, 5f);
            fwd = Quaternion.Euler(0, Random.Range(-100f, 100f), 0) * fwd;
        }

        // avoid walls and traps (FallZone triggers)
        Vector3 eye = transform.position + Vector3.up * 0.25f;
        if (Blocked(eye, fwd, 0.9f))
        {
            Vector3 left = Quaternion.Euler(0, -70, 0) * fwd, right = Quaternion.Euler(0, 70, 0) * fwd;
            fwd = !Blocked(eye, left, 0.9f) ? left : !Blocked(eye, right, 0.9f) ? right : -fwd;
        }
        transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

        bool resting = kind != Kind.Dog && Mathf.Repeat(t, 9f) > 6.5f;   // little breaks
        float v = resting ? 0f : speed * (follow ? 1.6f : 1f);
        transform.position += transform.forward * v * Time.deltaTime;
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit h, 1.5f, ~0, QueryTriggerInteraction.Ignore))
            floorY = h.point.y;
        transform.position = new Vector3(transform.position.x, floorY, transform.position.z);

        Animate(v);

        if (d < hearDistance && Time.time > nextSound)
        {
            nextSound = Time.time + Random.Range(2.5f, 6f);
            var c = Clip();
            if (c != null) { src.pitch = Random.Range(0.9f, 1.15f); src.PlayOneShot(c); }
        }
    }

    static bool Blocked(Vector3 from, Vector3 dir, float dist)
    {
        foreach (var hit in Physics.RaycastAll(from, dir, dist, ~0, QueryTriggerInteraction.Collide))
        {
            if (hit.collider.isTrigger && !hit.collider.CompareTag("FallZone")) continue;
            if (hit.collider.GetComponentInParent<PlayerMove>() != null) continue;
            return true;
        }
        return false;
    }

    AudioClip Clip()
    {
        switch (kind)
        {
            case Kind.Dog: return JigokuAutoSetup.Sfx(Random.value < 0.5f ? "pet_bark_1" : "pet_bark_2");
            case Kind.Cat: return JigokuAutoSetup.Sfx(Random.value < 0.5f ? "pet_meow_1" : "pet_meow_2");
            case Kind.Snake: return JigokuAutoSetup.Sfx("pet_hiss");
            case Kind.Bunny: return JigokuAutoSetup.Sfx("pet_squeak");
            default: return JigokuAutoSetup.Sfx("pet_cheep");
        }
    }

    void Animate(float v)
    {
        float moving = Mathf.Clamp01(v);
        if (kind == Kind.Snake)
        {
            // segments follow the head's trail, wiggling side to side
            if (trail.Length > 0)
            {
                Vector3 headPos = transform.position + transform.right * Mathf.Sin(t * 6f) * 0.08f * moving;
                segments[0].position = headPos + Vector3.up * 0.06f;
                segments[0].rotation = transform.rotation;
                for (int i = 1; i < segments.Length; i++)
                {
                    Vector3 prev = segments[i - 1].position;
                    Vector3 cur = segments[i].position;
                    Vector3 dir = cur - prev; dir.y = 0;
                    if (dir.sqrMagnitude < 1e-6f) dir = -transform.forward;
                    segments[i].position = prev + dir.normalized * 0.11f;
                    segments[i].position = new Vector3(segments[i].position.x, floorY + 0.05f, segments[i].position.z);
                }
            }
            return;
        }

        if (kind == Kind.Bunny || kind == Kind.Chick)
        {
            hopPhase += Time.deltaTime * (kind == Kind.Bunny ? 5f : 7f) * moving;
            body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(hopPhase)) * (kind == Kind.Bunny ? 0.14f : 0.06f);
            if (head != null && kind == Kind.Chick && moving < 0.1f)
                head.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(t * 8f)) * 50f, 0, 0);   // pecking
            return;
        }

        // dog / cat: legs swing, tail wags (dog) or sways (cat)
        for (int i = 0; i < legs.Length; i++)
            legs[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 10f * moving + (i % 2 == 0 ? 0 : Mathf.PI) + (i < 2 ? 0 : Mathf.PI)) * 30f * moving, 0, 0);
        if (tail != null)
            tail.localRotation = kind == Kind.Dog ? Quaternion.Euler(-40, Mathf.Sin(t * 14f) * 35f, 0) : Quaternion.Euler(-60 + Mathf.Sin(t * 2f) * 10f, Mathf.Sin(t * 1.5f) * 25f, 0);
        if (head != null && player != null)
        {
            Vector3 to = player.position - head.position;
            float yaw = Vector3.SignedAngle(transform.forward, new Vector3(to.x, 0, to.z), Vector3.up);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(0, Mathf.Clamp(yaw, -50, 50), 0), Time.deltaTime * 3f);
        }
    }

    // ------------------------------------------------------------------ bodies
    void BuildQuadruped(Color fur, Color accent, float size, bool cat)
    {
        body.localScale = Vector3.one * size;
        var furM = JigokuMats.Get(fur, 0.3f);
        var accM = JigokuMats.Get(accent, 0.4f);
        var black = JigokuMats.Get(new Color(0.03f, 0.03f, 0.03f), 0.9f);
        var pink = JigokuMats.Get(new Color(0.9f, 0.5f, 0.55f), 0.4f);
        JigokuMats.Part(PrimitiveType.Capsule, body, new Vector3(0, 0.32f, 0), new Vector3(0.24f, cat ? 0.24f : 0.28f, 0.24f), furM, new Vector3(90, 0, 0), false, "Torso");
        legs = new Transform[4];
        int k = 0;
        foreach (float z in new[] { 0.16f, -0.16f })
            foreach (float x in new[] { -0.08f, 0.08f })
            {
                var hip = JigokuMats.Pivot(body, new Vector3(x, 0.26f, z), "Leg");
                JigokuMats.Part(PrimitiveType.Capsule, hip, new Vector3(0, -0.12f, 0), new Vector3(0.07f, 0.12f, 0.07f), furM);
                legs[k++] = hip;
            }
        head = JigokuMats.Pivot(body, new Vector3(0, 0.45f, 0.24f), "Head");
        JigokuMats.Part(PrimitiveType.Sphere, head, Vector3.zero, Vector3.one * (cat ? 0.2f : 0.22f), furM);
        if (cat)
        {
            JigokuMats.Part(PrimitiveType.Cube, head, new Vector3(-0.06f, 0.1f, 0), new Vector3(0.05f, 0.08f, 0.03f), furM, new Vector3(0, 0, 20), false, "Ear");
            JigokuMats.Part(PrimitiveType.Cube, head, new Vector3(0.06f, 0.1f, 0), new Vector3(0.05f, 0.08f, 0.03f), furM, new Vector3(0, 0, -20), false, "Ear");
            JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(-0.045f, 0.02f, 0.09f), new Vector3(0.045f, 0.05f, 0.02f), accM, null, false, "Eye");
            JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0.045f, 0.02f, 0.09f), new Vector3(0.045f, 0.05f, 0.02f), accM, null, false, "Eye");
            JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0, -0.02f, 0.1f), Vector3.one * 0.025f, pink, null, false, "Nose");
        }
        else
        {
            JigokuMats.Part(PrimitiveType.Capsule, head, new Vector3(0, -0.03f, 0.11f), new Vector3(0.11f, 0.06f, 0.11f), accM, new Vector3(90, 0, 0), false, "Snout");
            JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0, -0.01f, 0.18f), Vector3.one * 0.04f, black, null, false, "Nose");
            JigokuMats.Part(PrimitiveType.Capsule, head, new Vector3(-0.1f, -0.02f, -0.01f), new Vector3(0.06f, 0.1f, 0.03f), accM, new Vector3(0, 0, 15), false, "Ear");
            JigokuMats.Part(PrimitiveType.Capsule, head, new Vector3(0.1f, -0.02f, -0.01f), new Vector3(0.06f, 0.1f, 0.03f), accM, new Vector3(0, 0, -15), false, "Ear");
            JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(-0.05f, 0.04f, 0.09f), Vector3.one * 0.035f, black, null, false, "Eye");
            JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0.05f, 0.04f, 0.09f), Vector3.one * 0.035f, black, null, false, "Eye");
        }
        tail = JigokuMats.Pivot(body, new Vector3(0, 0.38f, -0.26f), "Tail");
        JigokuMats.Part(PrimitiveType.Capsule, tail, new Vector3(0, 0, -0.12f), new Vector3(0.04f, cat ? 0.16f : 0.1f, 0.04f), cat ? furM : accM, new Vector3(90, 0, 0));
    }

    void BuildSnake()
    {
        var a = JigokuMats.Get(new Color(0.2f, 0.55f, 0.15f), 0.6f);
        var b = JigokuMats.Get(new Color(0.85f, 0.75f, 0.15f), 0.6f);
        var eyeM = JigokuMats.Get(new Color(1f, 0.2f, 0.05f), 0.9f, 0f, new Color(1f, 0.15f, 0f));
        int n = 12;
        segments = new Transform[n];
        trail = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float s = Mathf.Lerp(0.13f, 0.05f, i / (float)(n - 1));
            var seg = new GameObject("Snake segment").transform;
            seg.position = transform.position - transform.forward * 0.11f * i + Vector3.up * 0.05f;
            seg.SetParent(body, true);
            JigokuMats.Part(PrimitiveType.Sphere, seg, Vector3.zero, new Vector3(s, s * 0.8f, s), i % 3 == 1 ? b : a);
            segments[i] = seg;
        }
        JigokuMats.Part(PrimitiveType.Sphere, segments[0], new Vector3(-0.035f, 0.035f, 0.04f), Vector3.one * 0.025f, eyeM, null, false, "Eye");
        JigokuMats.Part(PrimitiveType.Sphere, segments[0], new Vector3(0.035f, 0.035f, 0.04f), Vector3.one * 0.025f, eyeM, null, false, "Eye");
        var tongue = JigokuMats.Get(new Color(0.8f, 0.05f, 0.1f), 0.5f);
        JigokuMats.Part(PrimitiveType.Cube, segments[0], new Vector3(0, -0.01f, 0.09f), new Vector3(0.01f, 0.004f, 0.06f), tongue, null, false, "Tongue");
    }

    void BuildBunny()
    {
        var w = JigokuMats.Get(new Color(0.92f, 0.9f, 0.88f), 0.3f);
        var pink = JigokuMats.Get(new Color(0.95f, 0.55f, 0.6f), 0.4f);
        var black = JigokuMats.Get(new Color(0.03f, 0.03f, 0.03f), 0.9f);
        JigokuMats.Part(PrimitiveType.Sphere, body, new Vector3(0, 0.16f, 0), new Vector3(0.26f, 0.24f, 0.32f), w, null, false, "Body");
        head = JigokuMats.Pivot(body, new Vector3(0, 0.3f, 0.14f), "Head");
        JigokuMats.Part(PrimitiveType.Sphere, head, Vector3.zero, Vector3.one * 0.18f, w);
        JigokuMats.Part(PrimitiveType.Capsule, head, new Vector3(-0.04f, 0.15f, -0.02f), new Vector3(0.05f, 0.11f, 0.03f), w, new Vector3(-10, 0, 8), false, "Ear");
        JigokuMats.Part(PrimitiveType.Capsule, head, new Vector3(0.04f, 0.15f, -0.02f), new Vector3(0.05f, 0.11f, 0.03f), w, new Vector3(-10, 0, -8), false, "Ear");
        JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0, -0.01f, 0.09f), Vector3.one * 0.03f, pink, null, false, "Nose");
        JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(-0.05f, 0.03f, 0.07f), Vector3.one * 0.03f, black, null, false, "Eye");
        JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0.05f, 0.03f, 0.07f), Vector3.one * 0.03f, black, null, false, "Eye");
        JigokuMats.Part(PrimitiveType.Sphere, body, new Vector3(0, 0.18f, -0.17f), Vector3.one * 0.08f, w, null, false, "Tail");
    }

    void BuildChick()
    {
        var y = JigokuMats.Get(new Color(1f, 0.85f, 0.2f), 0.35f);
        var o = JigokuMats.Get(new Color(1f, 0.5f, 0.1f), 0.4f);
        var black = JigokuMats.Get(new Color(0.03f, 0.03f, 0.03f), 0.9f);
        JigokuMats.Part(PrimitiveType.Sphere, body, new Vector3(0, 0.1f, 0), new Vector3(0.16f, 0.15f, 0.18f), y, null, false, "Body");
        head = JigokuMats.Pivot(body, new Vector3(0, 0.2f, 0.05f), "Head");
        JigokuMats.Part(PrimitiveType.Sphere, head, Vector3.zero, Vector3.one * 0.11f, y);
        JigokuMats.Part(PrimitiveType.Cube, head, new Vector3(0, -0.005f, 0.06f), new Vector3(0.03f, 0.02f, 0.04f), o, new Vector3(0, 45, 0), false, "Beak");
        JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(-0.03f, 0.02f, 0.04f), Vector3.one * 0.02f, black, null, false, "Eye");
        JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0.03f, 0.02f, 0.04f), Vector3.one * 0.02f, black, null, false, "Eye");
        JigokuMats.Part(PrimitiveType.Cylinder, body, new Vector3(-0.03f, 0.02f, 0), new Vector3(0.015f, 0.03f, 0.015f), o, null, false, "Leg");
        JigokuMats.Part(PrimitiveType.Cylinder, body, new Vector3(0.03f, 0.02f, 0), new Vector3(0.015f, 0.03f, 0.015f), o, null, false, "Leg");
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.8f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.2f, new Vector3(0.4f, 0.4f, 0.6f));
    }
}
