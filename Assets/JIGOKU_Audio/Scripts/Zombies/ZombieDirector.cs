using UnityEngine;
using Jigoku.Level3;

// Makes every zombie scarier, including ones spawned later by ZombieSpawner:
// adds ZombieTerror (voice, scream, footsteps, glowing eyes, faster chase) to each ZombieAI it finds,
// and drives the "they're close" heartbeat + red screen edge.
// Lives on the SoundManager object (the setup tool adds it).
public class ZombieDirector : MonoBehaviour
{
    public static ZombieDirector Instance { get; private set; }

    [Header("Zombie sounds")]
    public AudioClip[] groans;
    public AudioClip[] growls;
    public AudioClip scream;      // when a zombie spots you
    public AudioClip bite;        // when it hits you
    public AudioClip death;
    public AudioClip[] steps;
    [Range(0f, 1f)] public float voiceVolume = 0.9f;
    public float hearFromDistance = 30f;

    [Header("Scarier")]
    [Range(1f, 2f)] public float chaseSpeedMultiplier = 1.25f;
    [Range(1f, 2f)] public float detectRangeMultiplier = 1.3f;
    public bool glowingEyes = true;
    public Color eyeColor = new Color(1f, 0.08f, 0.02f);

    [Header("Tension when they're close")]
    public float dangerRadius = 9f;
    public AudioClip heartbeat;
    [Range(0f, 1f)] public float heartbeatVolume = 0.6f;

    Transform player;
    float nextScan, nextBeat;
    ZombieAI[] cache = new ZombieAI[0];

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        if (Time.time >= nextScan)
        {
            nextScan = Time.time + 0.5f;
            cache = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
            foreach (var z in cache)
                if (z != null && z.GetComponent<ZombieTerror>() == null) z.gameObject.AddComponent<ZombieTerror>();
            if (player == null)
            {
                var pm = FindFirstObjectByType<PlayerMove>();
                if (pm != null) player = pm.transform;
            }
        }

        // nearest hunting zombie -> red edge + heartbeat
        float nearest = float.MaxValue;
        if (player != null)
            foreach (var z in cache)
            {
                if (z == null || !z.isActiveAndEnabled) continue;
                if (z.CurrentState != ZombieAI.State.Chase && z.CurrentState != ZombieAI.State.Attack) continue;
                float d = Vector3.Distance(z.transform.position, player.position);
                if (d < nearest) nearest = d;
            }

        float danger = nearest < dangerRadius ? 1f - nearest / dangerRadius : 0f;
        bool playing = GameManager.Instance == null || GameManager.Instance.state == GameManager.State.Playing;
        if (!playing) danger = 0f;
        ScreenFX.SetDanger(danger);

        if (danger > 0.05f && heartbeat != null && Time.time >= nextBeat && SoundManager.Instance != null)
        {
            nextBeat = Time.time + Mathf.Lerp(1.1f, 0.42f, danger);   // faster as they get closer
            SoundManager.Instance.PlayClip(heartbeat, heartbeatVolume * (0.4f + 0.6f * danger));
        }
    }

    public AudioClip Pick(AudioClip[] list)
    {
        if (list == null || list.Length == 0) return null;
        return list[Random.Range(0, list.Length)];
    }
}
