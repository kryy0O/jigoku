using UnityEngine;
using UnityEngine.AI;
using Jigoku.Level3;

// Added to each zombie at runtime by ZombieDirector. Doesn't change the team's ZombieAI code.
//  - moans while wandering, growls while chasing, SCREAMS when it first spots you, bites, death gurgle
//  - dragging footsteps
//  - glowing red eyes (+ a small red light)
//  - chases faster and notices you from further away
public class ZombieTerror : MonoBehaviour
{
    ZombieAI ai;
    NavMeshAgent agent;
    AudioSource voice, feet;
    ZombieDirector dir;
    ZombieAI.State last;
    float nextVoice, nextScream, stepDist;
    Light eyeLight;
    Vector3 lastPos;
    bool boosted;

    void Start()
    {
        ai = GetComponent<ZombieAI>();
        agent = GetComponent<NavMeshAgent>();
        dir = ZombieDirector.Instance;
        if (ai == null || dir == null) { enabled = false; return; }

        voice = MakeSource("Zombie Terror Voice");
        feet = MakeSource("Zombie Terror Feet");
        feet.maxDistance = dir.hearFromDistance * 0.5f;

        if (!boosted)
        {
            boosted = true;
            ai.chaseSpeed *= dir.chaseSpeedMultiplier;
            ai.detectRange *= dir.detectRangeMultiplier;
            ai.hearingRange *= dir.detectRangeMultiplier;
            if (agent != null) { agent.acceleration = Mathf.Max(agent.acceleration, 14f); agent.angularSpeed = Mathf.Max(agent.angularSpeed, 400f); }
        }

        if (dir.glowingEyes) MakeEyes();
        last = ai.CurrentState;
        nextVoice = Time.time + Random.Range(1f, 5f);
        lastPos = transform.position;
    }

    AudioSource MakeSource(string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * 1.5f;
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 1.5f;
        s.maxDistance = dir.hearFromDistance;
        s.dopplerLevel = 0f;
        return s;
    }

    void Say(AudioClip c, float vol, float pitchMin, float pitchMax)
    {
        if (c == null || voice == null) return;
        voice.pitch = Random.Range(pitchMin, pitchMax);
        voice.PlayOneShot(c, vol * dir.voiceVolume);
    }

    void Update()
    {
        if (ai == null) return;
        var s = ai.CurrentState;

        if (s != last)
        {
            if (s == ZombieAI.State.Chase && Time.time >= nextScream)
            {
                Say(dir.scream, 1f, 0.9f, 1.12f);
                nextScream = Time.time + 9f;
                nextVoice = Time.time + 2.5f;
            }
            else if (s == ZombieAI.State.Attack) Say(dir.bite, 1f, 0.9f, 1.1f);
            else if (s == ZombieAI.State.Dead)
            {
                Say(dir.death, 1f, 0.9f, 1.05f);
                if (eyeLight != null) eyeLight.enabled = false;
            }
            last = s;
        }

        // ambient voice
        if (Time.time >= nextVoice && s != ZombieAI.State.Dead)
        {
            switch (s)
            {
                case ZombieAI.State.Chase:
                    Say(Random.value < 0.6f ? dir.Pick(dir.growls) : dir.Pick(dir.groans), 0.95f, 1.0f, 1.2f);
                    nextVoice = Time.time + Random.Range(1.8f, 3.5f);
                    break;
                case ZombieAI.State.Dormant:
                    Say(dir.Pick(dir.groans), 0.45f, 0.75f, 0.9f);
                    nextVoice = Time.time + Random.Range(8f, 15f);
                    break;
                default:
                    Say(dir.Pick(dir.groans), 0.75f, 0.85f, 1.05f);
                    nextVoice = Time.time + Random.Range(4f, 9f);
                    break;
            }
        }

        // dragging footsteps
        Vector3 d = transform.position - lastPos; d.y = 0f;
        lastPos = transform.position;
        if (d.magnitude < 2f) stepDist += d.magnitude;
        float stride = s == ZombieAI.State.Chase ? 1.1f : 0.8f;
        if (stepDist > stride)
        {
            stepDist = 0f;
            var c = dir.Pick(dir.steps);
            if (c != null) { feet.pitch = Random.Range(0.85f, 1.1f); feet.PlayOneShot(c, s == ZombieAI.State.Chase ? 0.8f : 0.5f); }
        }

        if (eyeLight != null && eyeLight.enabled)
            eyeLight.intensity = 1.2f + 0.4f * Mathf.PerlinNoise(Time.time * 3f, transform.position.x);
    }

    void MakeEyes()
    {
        // 1) the team's clown zombie has objects named "... eye": make them glow
        Vector3 sum = Vector3.zero; int count = 0;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            string n = r.gameObject.name.ToLowerInvariant();
            if (!n.Contains("eye")) continue;
            var m = r.material;                          // instance, so other zombies aren't affected
            if (m.HasProperty("_Color")) m.color = dir.eyeColor;
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", dir.eyeColor * 6f); }
            sum += r.bounds.center; count++;
        }

        Vector3 eyePos;
        if (count > 0) eyePos = sum / count;
        else
        {
            // 2) any other model: find the head and add two small glowing eyes
            Transform head = null;
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman) head = anim.GetBoneTransform(HumanBodyBones.Head);
            Vector3 fwd = transform.forward, right = transform.right;
            if (head != null) eyePos = head.position + Vector3.up * 0.07f + fwd * 0.1f;
            else if (FXUtil.MeshBounds(transform, out Bounds b)) eyePos = new Vector3(b.center.x, b.max.y - 0.14f, b.center.z) + fwd * 0.1f;
            else eyePos = transform.position + Vector3.up * 1.62f + fwd * 0.1f;
            Transform parent = head != null ? head : transform;
            var mat = new Material(Shader.Find("Standard"));
            mat.color = dir.eyeColor; mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", dir.eyeColor * 6f);
            foreach (float side in new[] { -1f, 1f })
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(eye.GetComponent<Collider>());
                eye.name = "Glowing eye";
                eye.transform.SetParent(parent, true);
                eye.transform.position = eyePos + right * 0.035f * side;
                eye.transform.localScale = Vector3.one * 0.028f / Mathf.Max(0.001f, parent.lossyScale.x);
                var er = eye.GetComponent<Renderer>();
                er.sharedMaterial = mat;
                er.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        var lgo = new GameObject("Eye glow light");
        lgo.transform.SetParent(transform, true);
        lgo.transform.position = eyePos + transform.forward * 0.15f;
        eyeLight = lgo.AddComponent<Light>();
        eyeLight.type = LightType.Point;
        eyeLight.color = dir.eyeColor;
        eyeLight.range = 2.5f;
        eyeLight.intensity = 1.4f;
        eyeLight.shadows = LightShadows.None;
    }
}
