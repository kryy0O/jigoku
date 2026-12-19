using UnityEngine;

// Looping sound you hear when you get close: lava bubbling, torch fire, maze wind, town fires, zombie groans.
// Adds and sets up its own AudioSource.
// Area Mode (for big things like the lava field, the maze, the town): the sound comes from the
// closest point of the object's bounds, so you hear it everywhere inside/along it, not just at its centre.
public class AmbientLoop3D : MonoBehaviour
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 0.6f;
    public float hearFromDistance = 15f;   // silent beyond this
    public float fullVolumeWithin = 2f;
    public bool randomPitch = true;        // so 10 torches don't sound identical
    public bool areaMode = false;

    AudioSource src;
    Transform emitter, listener;
    Bounds area;
    bool hasArea;

    void Start()
    {
        if (clip == null) return;

        emitter = transform;
        if (areaMode)
        {
            hasArea = FXUtil.MeshBounds(transform, out area);
            if (!hasArea)
            {
                var col = GetComponentInChildren<Collider>();
                if (col != null) { area = col.bounds; hasArea = true; }
            }
            if (hasArea)
            {
                emitter = new GameObject("AmbientLoop3D Emitter").transform;
                emitter.SetParent(transform, true);
            }
        }

        src = emitter.gameObject.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 1f;                         // 3D
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = fullVolumeWithin;
        src.maxDistance = hearFromDistance;
        src.dopplerLevel = 0f;
        src.spread = areaMode ? 120f : 0f;             // wide, enveloping sound for big areas
        src.volume = volume;
        if (randomPitch) src.pitch = Random.Range(0.92f, 1.08f);
        src.time = Random.Range(0f, clip.length * 0.95f);   // start at a random point
        src.Play();
    }

    void LateUpdate()
    {
        if (!hasArea || emitter == null) return;
        if (listener == null)
        {
            var l = FindFirstObjectByType<AudioListener>();
            if (l == null) return;
            listener = l.transform;
        }
        emitter.position = area.ClosestPoint(listener.position);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, hearFromDistance);
    }
}
