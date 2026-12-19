using UnityEngine;

// Creepy toy-room decoration, built from simple shapes at Play:
//   Teddy  : sits still... then its head slowly turns to watch you, with a music-box tinkle
//   Duck   : rubber duck, squeaks when you step close
//   Blocks : a small leaning stack of coloured toy blocks
//   Ball   : rolls away when you walk into it
//   Candles: 1-3 candles with real flames and flickering light (dim horror lighting)
public class Toy : MonoBehaviour
{
    public enum Kind { Teddy, Duck, Blocks, Ball, Candles, WallTorch }
    public Kind kind = Kind.Teddy;
    public int seed = 1;

    Transform head, player, model;
    AudioSource src;
    float cooldown;
    Vector3 rollVel;

    void Start()
    {
        model = new GameObject("Toy body").transform;
        model.SetParent(transform, false);
        src = JigokuMats.Source3D(gameObject, 16f, 0.9f);
        Random.InitState(seed * 7919 + (int)(transform.position.x * 13 + transform.position.z * 31));
        switch (kind)
        {
            case Kind.Teddy: BuildTeddy(); break;
            case Kind.Duck: BuildDuck(); break;
            case Kind.Blocks: BuildBlocks(); break;
            case Kind.Ball: BuildBall(); break;
            case Kind.Candles: BuildCandles(); break;
            case Kind.WallTorch: BuildWallTorch(); break;
        }
    }

    void Update()
    {
        if (player == null) { player = JigokuMats.Player(); if (player == null) return; }
        Vector3 to = player.position - transform.position; to.y = 0;
        float d = to.magnitude;
        cooldown -= Time.deltaTime;

        if (kind == Kind.Teddy && head != null)
        {
            Quaternion look = d < 9f && to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : transform.rotation;
            head.rotation = Quaternion.RotateTowards(head.rotation, look, Time.deltaTime * 25f);   // slow, creepy
            if (d < 5f && cooldown <= 0f) { Play("toy_musicbox", 0.8f); cooldown = 14f; }
        }
        else if (kind == Kind.Duck)
        {
            model.localPosition = Vector3.up * 0.01f * Mathf.Sin(Time.time * 3f + seed);
            if (d < 1.4f && cooldown <= 0f) { Play("toy_squeak", 1f); cooldown = 2.5f; }
        }
        else if (kind == Kind.Ball)
        {
            if (d < 0.9f && d > 0.01f) { rollVel = -to.normalized * 3f; if (cooldown <= 0f) { Play("toy_bounce", 0.7f); cooldown = 0.6f; } }
            if (rollVel.sqrMagnitude > 0.0004f)
            {
                Vector3 step = rollVel * Time.deltaTime;
                if (Physics.Raycast(transform.position + Vector3.up * 0.2f, rollVel.normalized, 0.4f, ~0, QueryTriggerInteraction.Ignore))
                { rollVel = -rollVel * 0.6f; Play("toy_bounce", 0.5f); }
                else
                {
                    transform.position += step;
                    model.Rotate(Vector3.Cross(Vector3.up, rollVel.normalized), step.magnitude / 0.2f * Mathf.Rad2Deg, Space.World);
                }
                rollVel *= Mathf.Pow(0.35f, Time.deltaTime);
            }
        }
    }

    void Play(string clip, float vol)
    {
        var c = JigokuAutoSetup.Sfx(clip);
        if (c != null) { src.pitch = Random.Range(0.92f, 1.08f); src.PlayOneShot(c, vol); }
    }

    void BuildTeddy()
    {
        var fur = JigokuMats.Get(new Color(0.42f, 0.26f, 0.14f), 0.2f);
        var light = JigokuMats.Get(new Color(0.75f, 0.58f, 0.4f), 0.25f);
        var button = JigokuMats.Get(new Color(0.02f, 0.02f, 0.02f), 0.95f);
        var stitch = JigokuMats.Get(new Color(0.5f, 0.05f, 0.05f), 0.3f);
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(0, 0.22f, 0), new Vector3(0.34f, 0.38f, 0.3f), fur, null, false, "Body");
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(0, 0.2f, 0.1f), new Vector3(0.22f, 0.26f, 0.15f), light, null, false, "Tummy");
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(-0.12f, 0.06f, 0.14f), new Vector3(0.13f, 0.11f, 0.22f), fur, null, false, "Leg");
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(0.12f, 0.06f, 0.14f), new Vector3(0.13f, 0.11f, 0.22f), fur, null, false, "Leg");
        JigokuMats.Part(PrimitiveType.Capsule, model, new Vector3(-0.19f, 0.25f, 0.05f), new Vector3(0.09f, 0.11f, 0.09f), fur, new Vector3(0, 0, 25), false, "Arm");
        JigokuMats.Part(PrimitiveType.Capsule, model, new Vector3(0.19f, 0.25f, 0.05f), new Vector3(0.09f, 0.11f, 0.09f), fur, new Vector3(0, 0, -25), false, "Arm");
        head = JigokuMats.Pivot(model, new Vector3(0, 0.48f, 0), "Head");
        JigokuMats.Part(PrimitiveType.Sphere, head, Vector3.zero, Vector3.one * 0.26f, fur);
        JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0, -0.03f, 0.11f), new Vector3(0.12f, 0.09f, 0.08f), light, null, false, "Muzzle");
        JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(-0.11f, 0.11f, 0), Vector3.one * 0.09f, fur, null, false, "Ear");
        JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0.11f, 0.11f, 0), Vector3.one * 0.09f, fur, null, false, "Ear");
        JigokuMats.Part(PrimitiveType.Cylinder, head, new Vector3(-0.05f, 0.03f, 0.115f), new Vector3(0.04f, 0.006f, 0.04f), button, new Vector3(90, 0, 0), false, "Button eye");
        // one eye stitched shut: creepier
        JigokuMats.Part(PrimitiveType.Cube, head, new Vector3(0.05f, 0.03f, 0.122f), new Vector3(0.05f, 0.008f, 0.006f), stitch, new Vector3(0, 0, 35), false, "Stitch");
        JigokuMats.Part(PrimitiveType.Cube, head, new Vector3(0.05f, 0.03f, 0.122f), new Vector3(0.05f, 0.008f, 0.006f), stitch, new Vector3(0, 0, -35), false, "Stitch");
        JigokuMats.Part(PrimitiveType.Sphere, head, new Vector3(0, -0.01f, 0.155f), Vector3.one * 0.03f, button, null, false, "Nose");
        transform.localScale = Vector3.one * Random.Range(1.1f, 1.6f);
    }

    void BuildDuck()
    {
        var y = JigokuMats.Get(new Color(1f, 0.82f, 0.1f), 0.75f);
        var o = JigokuMats.Get(new Color(1f, 0.45f, 0.05f), 0.6f);
        var black = JigokuMats.Get(new Color(0.02f, 0.02f, 0.02f), 0.95f);
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(0, 0.08f, 0), new Vector3(0.2f, 0.14f, 0.26f), y, null, false, "Body");
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(0, 0.1f, -0.13f), new Vector3(0.08f, 0.08f, 0.06f), y, new Vector3(-30, 0, 0), false, "Tail");
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(0, 0.2f, 0.08f), Vector3.one * 0.13f, y, null, false, "Head");
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(0, 0.19f, 0.16f), new Vector3(0.07f, 0.025f, 0.07f), o, null, false, "Beak");
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(-0.04f, 0.23f, 0.12f), Vector3.one * 0.022f, black, null, false, "Eye");
        JigokuMats.Part(PrimitiveType.Sphere, model, new Vector3(0.04f, 0.23f, 0.12f), Vector3.one * 0.022f, black, null, false, "Eye");
        transform.localScale = Vector3.one * Random.Range(1.2f, 2.2f);
    }

    void BuildBlocks()
    {
        Color[] cols = { new Color(0.8f, 0.1f, 0.1f), new Color(0.1f, 0.35f, 0.8f), new Color(0.95f, 0.75f, 0.1f), new Color(0.15f, 0.6f, 0.2f), new Color(0.6f, 0.2f, 0.7f) };
        int n = Random.Range(2, 5);
        float y = 0;
        for (int i = 0; i < n; i++)
        {
            float s = Random.Range(0.18f, 0.26f);
            var c = JigokuMats.Get(cols[Random.Range(0, cols.Length)] * 0.8f, 0.45f);
            JigokuMats.Part(PrimitiveType.Cube, model, new Vector3(Random.Range(-0.04f, 0.04f), y + s / 2, Random.Range(-0.04f, 0.04f)), Vector3.one * s, c,
                            new Vector3(0, Random.Range(0, 90f), Random.Range(-6f, 6f)), true, "Block");
            y += s;
        }
        if (Random.value < 0.6f)    // one fallen block beside the stack
            JigokuMats.Part(PrimitiveType.Cube, model, new Vector3(0.3f, 0.1f, 0.1f), Vector3.one * 0.2f, JigokuMats.Get(cols[Random.Range(0, cols.Length)] * 0.8f, 0.45f),
                            new Vector3(0, Random.Range(0, 90f), 0), true, "Block");
    }

    void BuildBall()
    {
        Color[] cols = { new Color(0.85f, 0.1f, 0.1f), new Color(0.1f, 0.4f, 0.9f), new Color(0.95f, 0.8f, 0.1f), new Color(0.9f, 0.4f, 0.75f) };
        var a = JigokuMats.Get(cols[Random.Range(0, cols.Length)], 0.7f);
        var w = JigokuMats.Get(new Color(0.95f, 0.95f, 0.92f), 0.7f);
        model.localPosition = Vector3.up * 0.2f;
        var inner = JigokuMats.Pivot(model, Vector3.zero, "Ball");
        JigokuMats.Part(PrimitiveType.Sphere, inner, Vector3.zero, Vector3.one * 0.4f, a);
        JigokuMats.Part(PrimitiveType.Cylinder, inner, Vector3.zero, new Vector3(0.405f, 0.04f, 0.405f), w, null, false, "Stripe");
    }

    void BuildCandles()
    {
        var wax = JigokuMats.Get(new Color(0.92f, 0.86f, 0.72f), 0.3f);
        var dripRed = JigokuMats.Get(new Color(0.45f, 0.03f, 0.03f), 0.5f);
        int n = Random.Range(1, 4);
        for (int i = 0; i < n; i++)
        {
            float h = Random.Range(0.18f, 0.45f);
            var holder = JigokuMats.Pivot(model, new Vector3(Random.Range(-0.15f, 0.15f), 0, Random.Range(-0.12f, 0.12f)), "Candle");
            JigokuMats.Part(PrimitiveType.Cylinder, holder, new Vector3(0, h / 2, 0), new Vector3(0.07f, h / 2, 0.07f), Random.value < 0.3f ? dripRed : wax);
            var fire = holder.gameObject.AddComponent<FireFX>();
            fire.size = 0.22f; fire.smoke = false; fire.embers = false; fire.flickerNearestLight = i == 0;
            if (i == 0)
            {
                var l = new GameObject("Candle light").AddComponent<Light>();
                l.transform.SetParent(holder, false);
                l.transform.localPosition = new Vector3(0, h + 0.15f, 0);
                l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.25f); l.range = 5.5f; l.intensity = 2f; l.shadows = LightShadows.None;
            }
        }
    }

    // Iron bracket on the wall holding a burning torch: real flame, embers, smoke, warm flickering light.
    // Place on a wall with the blue arrow (forward) pointing out into the room.
    void BuildWallTorch()
    {
        var iron = JigokuMats.Get(new Color(0.12f, 0.11f, 0.1f), 0.5f, 0.8f);
        var wood = JigokuMats.Get(new Color(0.28f, 0.16f, 0.08f), 0.2f);
        var cloth = JigokuMats.Get(new Color(0.18f, 0.12f, 0.08f), 0.1f);
        var holder = JigokuMats.Pivot(model, new Vector3(0, 2.1f, 0.05f), "Torch");
        JigokuMats.Part(PrimitiveType.Cube, holder, new Vector3(0, 0, 0), new Vector3(0.14f, 0.22f, 0.04f), iron, null, false, "Wall plate");
        JigokuMats.Part(PrimitiveType.Cube, holder, new Vector3(0, -0.06f, 0.1f), new Vector3(0.04f, 0.04f, 0.2f), iron, null, false, "Arm");
        JigokuMats.Part(PrimitiveType.Cylinder, holder, new Vector3(0, -0.04f, 0.2f), new Vector3(0.09f, 0.03f, 0.09f), iron, null, false, "Ring");
        var stick = JigokuMats.Pivot(holder, new Vector3(0, -0.04f, 0.2f), "Stick");
        stick.localRotation = Quaternion.Euler(20f, 0, 0);
        JigokuMats.Part(PrimitiveType.Cylinder, stick, new Vector3(0, 0.08f, 0), new Vector3(0.05f, 0.22f, 0.05f), wood);
        JigokuMats.Part(PrimitiveType.Cylinder, stick, new Vector3(0, 0.3f, 0), new Vector3(0.075f, 0.05f, 0.075f), cloth, null, false, "Wrap");
        var fire = stick.gameObject.AddComponent<FireFX>();
        fire.size = 0.75f; fire.smoke = true; fire.embers = true;
        var l = new GameObject("Torch light").AddComponent<Light>();
        l.transform.SetParent(holder, false);
        l.transform.localPosition = new Vector3(0, 0.45f, 0.45f);
        l.type = LightType.Point; l.color = new Color(1f, 0.58f, 0.22f); l.range = 9f; l.intensity = 2.4f; l.shadows = LightShadows.None;
        var amb = gameObject.AddComponent<AmbientLoop3D>();
        amb.clip = Resources.Load<AudioClip>("JIGOKU/Ambience/amb_fire");
        amb.volume = 0.3f; amb.hearFromDistance = 6f; amb.fullVolumeWithin = 1.2f;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.8f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.2f, Vector3.one * 0.4f);
    }
}
