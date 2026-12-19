using UnityEngine;

// Put this on the Player (next to PlayerMove). No changes to PlayerMove needed.
// Plays: footsteps, jump, land, lava/hazard death, falling off the map.
// (Checkpoint sound lives in SoundManager so it also works with Level 3's checkpoints.)
[RequireComponent(typeof(CharacterController))]
public class PlayerSFX : MonoBehaviour
{
    [Header("Movement")]
    public AudioClip[] footsteps;        // 2-4 step sounds, picked at random
    public float stepDistance = 1.6f;    // metres walked per step sound
    public float footstepVolume = 0.5f;
    public AudioClip jump;
    public AudioClip land;
    public float minAirTimeForLand = 0.3f;

    [Header("Triggers (uses your existing tags)")]
    public AudioClip hazardDeath;        // touching a "FallZone" (lava, spikes)
    public AudioClip fellOffWorld;       // falling below the map
    public bool splashEffect = true;     // orange sparks when touching lava

    [Header("Hard landings & getting hit")]
    public AudioClip boneCrack;          // landing after a big drop
    public float crackFromHeight = 2.8f; // metres fallen (about one floor)
    public float crackFromSpeed = 10f;   // or landing faster than this (m/s)
    public AudioClip[] hurt;             // zombie hits (Level 3 PlayerHealth)

    CharacterController cc;
    Vector3 lastPos;
    float distAccum, airTime, lastGroundedTime;
    bool wasGrounded = true, fellOff;

    float peakY;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        lastPos = transform.position;
        peakY = transform.position.y;
    }

    // Level 3 adds PlayerHealth to the player only when Level 3 starts, so keep looking for it.
    Jigoku.Level3.PlayerHealth health;
    float nextHealthLook;
    void HookHealth()
    {
        if (health != null || Time.time < nextHealthLook) return;
        nextHealthLook = Time.time + 1f;
        health = GetComponent<Jigoku.Level3.PlayerHealth>();
        if (health != null) health.onDamaged.AddListener(OnDamaged);
    }
    float minVy;

    void OnDamaged(float healthLeft)
    {
        if (hurt != null && hurt.Length > 0) Sfx(hurt[Random.Range(0, hurt.Length)], 1f);
        ScreenFX.Pulse(new Color(0.8f, 0f, 0f), 0.5f);
    }

    bool Playing => GameManager.Instance == null || GameManager.Instance.state == GameManager.State.Playing;

    void Update()
    {
        HookHealth();
        if (!Playing || Time.deltaTime <= 0f) { lastPos = transform.position; return; }

        if (cc.isGrounded) lastGroundedTime = Time.time;
        bool grounded = Time.time - lastGroundedTime < 0.12f;

        Vector3 delta = transform.position - lastPos;
        lastPos = transform.position;
        float vy = delta.y / Time.deltaTime;
        delta.y = 0f;
        float moved = delta.magnitude;

        // Teleports (respawn) move far in one frame -> ignore them
        if (moved > 3f) { distAccum = 0f; wasGrounded = true; airTime = 0f; peakY = transform.position.y; return; }

        // Footsteps
        if (grounded && moved > 0.001f)
        {
            distAccum += moved;
            if (distAccum >= stepDistance)
            {
                distAccum = 0f;
                if (footsteps != null && footsteps.Length > 0)
                    Sfx(footsteps[Random.Range(0, footsteps.Length)], footstepVolume);
            }
        }

        // Jump: we just left the ground while moving up
        if (wasGrounded && !grounded && vy > 1f) Sfx(jump, 0.8f);

        // Land
        if (!grounded)
        {
            airTime += Time.deltaTime;
            if (wasGrounded) { peakY = transform.position.y; minVy = 0f; }
            peakY = Mathf.Max(peakY, transform.position.y);
            minVy = Mathf.Min(minVy, vy);
        }
        else
        {
            if (!wasGrounded && airTime >= minAirTimeForLand)
            {
                float fallen = peakY - transform.position.y;
                if (boneCrack != null && (fallen >= crackFromHeight || -minVy >= crackFromSpeed))
                {
                    Sfx(boneCrack, 1f);
                    ScreenFX.Pulse(new Color(0.6f, 0f, 0f), 0.6f);
                    ScreenFlash.Flash(new Color(0.6f, 0f, 0f, 0.3f), 0.35f);
                }
                else Sfx(land, 0.8f);
            }
            airTime = 0f;
            peakY = transform.position.y;
        }
        wasGrounded = grounded;

        // Fell off the map (PlayerMove kills at y < -15)
        if (!fellOff && transform.position.y < -12f) { fellOff = true; Sfx(fellOffWorld, 1f); }
        if (transform.position.y > -5f) fellOff = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!Playing) return;

        if (other.CompareTag("FallZone"))
        {
            Sfx(hazardDeath, 1f);
            if (splashEffect) BurstFX.LavaSplash(transform.position);
        }
    }

    void Sfx(AudioClip clip, float volume)
    {
        if (clip == null || SoundManager.Instance == null) return;
        SoundManager.Instance.PlayVaried(clip, Mathf.Min(1f, volume * 1.15f));
    }
}
