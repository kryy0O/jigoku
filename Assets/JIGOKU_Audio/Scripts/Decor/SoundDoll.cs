using UnityEngine;

// Creepy toy dolls that come alive when you walk near them.
//   Cymbal Monkey: bangs its cymbals (clang! clang!), head bobs, red eyes light up, creepy wind-up giggle.
//   Toy Dino: opens its jaw and ROARS, stomps, eyes glow.
// The doll's body is built from simple shapes when the game starts (no model files needed).
// In the editor you see a wire outline: move / rotate / scale it like any object.
public class SoundDoll : MonoBehaviour
{
    public enum Kind { CymbalMonkey, ToyDino }
    public Kind kind = Kind.CymbalMonkey;
    public float wakeDistance = 7f;
    [Range(0f, 1f)] public float volume = 1f;

    Transform body, armL, armR, head, jaw;
    Renderer[] eyes;
    AudioSource src;
    Transform player;
    float active, phase, nextRoar;
    int lastClap;
    Material eyeOff, eyeOn;

    void Start()
    {
        body = new GameObject("Doll body").transform;
        body.SetParent(transform, false);
        src = JigokuMats.Source3D(gameObject, 30f, volume);
        eyeOff = JigokuMats.Get(new Color(0.02f, 0.02f, 0.02f), 0.9f);
        eyeOn = JigokuMats.Get(new Color(0.6f, 0f, 0f), 0.9f, 0f, new Color(4f, 0.1f, 0f));
        if (kind == Kind.CymbalMonkey) BuildMonkey(); else BuildDino();
    }

    // ------------------------------------------------------------------ behaviour
    void Update()
    {
        if (player == null) { player = JigokuMats.Player(); if (player == null) return; }
        float d = Vector3.Distance(player.position, transform.position);
        bool near = d < wakeDistance;
        active = near ? 1.5f : Mathf.Max(0f, active - Time.deltaTime);
        bool on = active > 0f;
        foreach (var e in eyes) if (e != null) e.sharedMaterial = on ? eyeOn : eyeOff;
        if (!on) { Relax(); return; }

        // turn slowly to face the player
        Vector3 to = player.position - transform.position; to.y = 0;
        if (to.sqrMagnitude > 0.01f)
            body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(to), Time.deltaTime * 1.5f);

        phase += Time.deltaTime;
        if (kind == Kind.CymbalMonkey) AnimateMonkey(); else AnimateDino();
    }

    void Relax()
    {
        if (armL != null) { armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(0, -35, 0), Time.deltaTime * 4f); }
        if (armR != null) { armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(0, 35, 0), Time.deltaTime * 4f); }
        if (jaw != null) jaw.localRotation = Quaternion.Slerp(jaw.localRotation, Quaternion.identity, Time.deltaTime * 4f);
        if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.identity, Time.deltaTime * 3f);
    }

    void AnimateMonkey()
    {
        const float rate = 3.2f;                       // claps per second
        float c = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * rate));
        float open = 1f - Mathf.Pow(1f - c, 3f);
        armL.localRotation = Quaternion.Euler(0, -38f * open, 0);
        armR.localRotation = Quaternion.Euler(0, 38f * open, 0);
        head.localRotation = Quaternion.Euler(8f * Mathf.Sin(phase * Mathf.PI * rate), 12f * Mathf.Sin(phase * 2.1f), 6f * Mathf.Sin(phase * 7f));
        int clap = Mathf.FloorToInt(phase * rate);
        if (clap != lastClap)
        {
            lastClap = clap;
            var dir = ZombieDirectorClips.Clang();
            if (dir != null) { src.pitch = Random.Range(0.92f, 1.08f); src.PlayOneShot(dir, volume); }
            if (clap % 8 == 3) { var g = ZombieDirectorClips.Giggle(); if (g != null) src.PlayOneShot(g, volume * 0.8f); }
        }
    }

    void AnimateDino()
    {
        if (Time.time >= nextRoar)
        {
            nextRoar = Time.time + Random.Range(3.5f, 5.5f);
            phase = 0f;
            var r = ZombieDirectorClips.Roar();
            if (r != null) { src.pitch = Random.Range(0.9f, 1.05f); src.PlayOneShot(r, volume); }
        }
        float roar = phase < 1.8f ? Mathf.Sin(Mathf.Clamp01(phase / 1.8f) * Mathf.PI) : 0f;
        jaw.localRotation = Quaternion.Euler(35f * roar, 0, 0);
        head.localRotation = Quaternion.Euler(-18f * roar + 3f * Mathf.Sin(phase * 30f) * roar, 6f * Mathf.Sin(phase * 3f), 0);
        float stomp = phase > 1.8f ? Mathf.Abs(Mathf.Sin((phase - 1.8f) * Mathf.PI * 1.5f)) : 0f;
        body.localPosition = Vector3.up * 0.04f * stomp;
        if (phase > 1.8f && Mathf.FloorToInt((phase - 1.8f) * 1.5f) != lastClap && phase < 4f)
        {
            lastClap = Mathf.FloorToInt((phase - 1.8f) * 1.5f);
            var s = ZombieDirectorClips.Stomp();
            if (s != null) src.PlayOneShot(s, volume * 0.8f);
        }
    }

    // ------------------------------------------------------------------ bodies (toy-sized, ~0.9 m)
    void BuildMonkey()
    {
        var fur = JigokuMats.Get(new Color(0.33f, 0.19f, 0.09f), 0.25f);
        var skin = JigokuMats.Get(new Color(0.85f, 0.68f, 0.5f), 0.35f);
        var vest = JigokuMats.Get(new Color(0.55f, 0.04f, 0.05f), 0.5f);
        var brass = JigokuMats.Get(new Color(0.95f, 0.72f, 0.25f), 0.85f, 1f);
        var white = JigokuMats.Get(new Color(0.95f, 0.92f, 0.85f), 0.6f);
        var P = PrimitiveType.Sphere;

        JigokuMats.Part(PrimitiveType.Cylinder, body, new Vector3(0, 0.06f, 0), new Vector3(0.5f, 0.06f, 0.5f), vest, null, false, "Drum");
        JigokuMats.Part(PrimitiveType.Capsule, body, new Vector3(0, 0.36f, 0), new Vector3(0.34f, 0.24f, 0.28f), vest, null, false, "Vest");
        JigokuMats.Part(P, body, new Vector3(-0.1f, 0.18f, 0.12f), new Vector3(0.13f, 0.13f, 0.3f), fur, new Vector3(0, -10, 0), false, "Leg L");
        JigokuMats.Part(P, body, new Vector3(0.1f, 0.18f, 0.12f), new Vector3(0.13f, 0.13f, 0.3f), fur, new Vector3(0, 10, 0), false, "Leg R");

        head = JigokuMats.Pivot(body, new Vector3(0, 0.6f, 0), "Head");
        JigokuMats.Part(P, head, new Vector3(0, 0.08f, 0), new Vector3(0.3f, 0.29f, 0.28f), fur);
        JigokuMats.Part(P, head, new Vector3(0, 0.05f, 0.1f), new Vector3(0.22f, 0.18f, 0.12f), skin, null, false, "Face");
        JigokuMats.Part(P, head, new Vector3(-0.17f, 0.11f, 0), new Vector3(0.1f, 0.12f, 0.05f), skin, null, false, "Ear L");
        JigokuMats.Part(P, head, new Vector3(0.17f, 0.11f, 0), new Vector3(0.1f, 0.12f, 0.05f), skin, null, false, "Ear R");
        var eL = JigokuMats.Part(P, head, new Vector3(-0.05f, 0.11f, 0.15f), Vector3.one * 0.05f, eyeOff, null, false, "Eye L");
        var eR = JigokuMats.Part(P, head, new Vector3(0.05f, 0.11f, 0.15f), Vector3.one * 0.05f, eyeOff, null, false, "Eye R");
        JigokuMats.Part(PrimitiveType.Cube, head, new Vector3(0, 0.0f, 0.165f), new Vector3(0.11f, 0.025f, 0.01f), white, null, false, "Grin");
        JigokuMats.Part(PrimitiveType.Cylinder, head, new Vector3(0, 0.24f, 0), new Vector3(0.11f, 0.04f, 0.11f), vest, null, false, "Fez");
        eyes = new[] { eL.GetComponent<Renderer>(), eR.GetComponent<Renderer>() };

        armL = JigokuMats.Pivot(body, new Vector3(-0.16f, 0.45f, 0.02f), "Arm L");
        armR = JigokuMats.Pivot(body, new Vector3(0.16f, 0.45f, 0.02f), "Arm R");
        for (int k = 0; k < 2; k++)
        {
            Transform arm = k == 0 ? armL : armR; float side = k == 0 ? -1f : 1f;
            JigokuMats.Part(PrimitiveType.Capsule, arm, new Vector3(0, 0, 0.12f), new Vector3(0.08f, 0.13f, 0.08f), fur, new Vector3(90, 0, 0));
            JigokuMats.Part(PrimitiveType.Cylinder, arm, new Vector3(-side * 0.02f, 0, 0.27f), new Vector3(0.2f, 0.008f, 0.2f), brass, new Vector3(0, 0, 90), false, "Cymbal");
        }
    }

    void BuildDino()
    {
        var green = JigokuMats.Get(new Color(0.18f, 0.42f, 0.12f), 0.55f);
        var belly = JigokuMats.Get(new Color(0.75f, 0.7f, 0.35f), 0.5f);
        var spikes = JigokuMats.Get(new Color(0.85f, 0.35f, 0.05f), 0.5f);
        var teeth = JigokuMats.Get(new Color(0.95f, 0.95f, 0.88f), 0.6f);
        var mouth = JigokuMats.Get(new Color(0.45f, 0.05f, 0.06f), 0.4f);
        var S = PrimitiveType.Sphere; var C = PrimitiveType.Capsule; var B = PrimitiveType.Cube;

        JigokuMats.Part(C, body, new Vector3(0, 0.55f, 0), new Vector3(0.38f, 0.34f, 0.38f), green, new Vector3(70, 0, 0), false, "Body");
        JigokuMats.Part(S, body, new Vector3(0, 0.52f, 0.12f), new Vector3(0.28f, 0.42f, 0.22f), belly, new Vector3(20, 0, 0), false, "Belly");
        JigokuMats.Part(C, body, new Vector3(-0.14f, 0.22f, -0.05f), new Vector3(0.17f, 0.22f, 0.17f), green, null, false, "Leg L");
        JigokuMats.Part(C, body, new Vector3(0.14f, 0.22f, -0.05f), new Vector3(0.17f, 0.22f, 0.17f), green, null, false, "Leg R");
        JigokuMats.Part(B, body, new Vector3(-0.14f, 0.03f, 0.05f), new Vector3(0.16f, 0.06f, 0.24f), green);
        JigokuMats.Part(B, body, new Vector3(0.14f, 0.03f, 0.05f), new Vector3(0.16f, 0.06f, 0.24f), green);
        JigokuMats.Part(C, body, new Vector3(0, 0.38f, -0.38f), new Vector3(0.22f, 0.25f, 0.22f), green, new Vector3(-60, 0, 0), false, "Tail 1");
        JigokuMats.Part(C, body, new Vector3(0, 0.22f, -0.68f), new Vector3(0.14f, 0.22f, 0.14f), green, new Vector3(-75, 0, 0), false, "Tail 2");
        JigokuMats.Part(C, body, new Vector3(-0.17f, 0.62f, 0.2f), new Vector3(0.05f, 0.08f, 0.05f), green, new Vector3(60, 0, 0), false, "Arm L");
        JigokuMats.Part(C, body, new Vector3(0.17f, 0.62f, 0.2f), new Vector3(0.05f, 0.08f, 0.05f), green, new Vector3(60, 0, 0), false, "Arm R");
        for (int i = 0; i < 6; i++)
            JigokuMats.Part(B, body, new Vector3(0, 0.92f - i * 0.12f, -0.05f - i * 0.12f), Vector3.one * 0.07f, spikes, new Vector3(45, 0, 45), false, "Spike");

        head = JigokuMats.Pivot(body, new Vector3(0, 0.95f, 0.12f), "Head");
        JigokuMats.Part(B, head, new Vector3(0, 0.06f, 0.14f), new Vector3(0.24f, 0.16f, 0.36f), green, null, false, "Skull");
        JigokuMats.Part(B, head, new Vector3(0, -0.01f, 0.2f), new Vector3(0.2f, 0.02f, 0.3f), mouth, null, false, "Mouth");
        for (int i = 0; i < 4; i++)
            foreach (float sx in new[] { -0.08f, 0.08f })
                JigokuMats.Part(B, head, new Vector3(sx, -0.025f, 0.1f + i * 0.07f), new Vector3(0.025f, 0.04f, 0.02f), teeth, null, false, "Tooth");
        var eL = JigokuMats.Part(S, head, new Vector3(-0.1f, 0.12f, 0.12f), Vector3.one * 0.06f, eyeOff, null, false, "Eye L");
        var eR = JigokuMats.Part(S, head, new Vector3(0.1f, 0.12f, 0.12f), Vector3.one * 0.06f, eyeOff, null, false, "Eye R");
        eyes = new[] { eL.GetComponent<Renderer>(), eR.GetComponent<Renderer>() };

        jaw = JigokuMats.Pivot(head, new Vector3(0, -0.03f, 0.0f), "Jaw");
        JigokuMats.Part(B, jaw, new Vector3(0, -0.04f, 0.16f), new Vector3(0.22f, 0.07f, 0.32f), green, null, false, "Lower jaw");
        for (int i = 0; i < 3; i++)
            foreach (float sx in new[] { -0.07f, 0.07f })
                JigokuMats.Part(B, jaw, new Vector3(sx, 0.0f, 0.12f + i * 0.08f), new Vector3(0.025f, 0.035f, 0.02f), teeth, null, false, "Tooth");
    }

    void OnDrawGizmos()
    {
        Gizmos.color = kind == Kind.CymbalMonkey ? new Color(0.9f, 0.6f, 0.2f) : new Color(0.3f, 0.9f, 0.3f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.9f, kind == Kind.CymbalMonkey ? 0.5f : 1.2f));
        Gizmos.DrawLine(new Vector3(0, 0.45f, 0), new Vector3(0, 0.45f, 0.6f));
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = new Color(1, 1, 1, 0.15f);
        Gizmos.DrawWireSphere(transform.position, wakeDistance);
    }
}

// Clip lookup for dolls & traps (from Resources/JIGOKU/SFX), cached.
public static class ZombieDirectorClips
{
    static AudioClip clang, giggle, roar, stomp;
    static AudioClip L(ref AudioClip c, string n) { if (c == null) c = JigokuAutoSetup.Sfx(n); return c; }
    public static AudioClip Clang() => L(ref clang, "monkey_clang");
    public static AudioClip Giggle() => L(ref giggle, "monkey_giggle");
    public static AudioClip Roar() => L(ref roar, "dino_roar");
    public static AudioClip Stomp() => L(ref stomp, "dino_stomp");
}
