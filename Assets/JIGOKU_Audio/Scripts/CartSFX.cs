using UnityEngine;
using Jigoku.Level3;

// Rolling sound while the Level 3 fuse cart is pushed, and a heavy clunk when it docks.
// Added automatically at runtime by SoundManager (no prefab changes).
public class CartSFX : MonoBehaviour
{
    FuseCart cart;
    AudioSource roll;
    Vector3 lastPos;
    bool wasDocked;
    float level;

    void Start()
    {
        cart = GetComponent<FuseCart>();
        var sm = SoundManager.Instance;
        if (cart == null || sm == null) { enabled = false; return; }
        roll = gameObject.AddComponent<AudioSource>();
        roll.clip = sm.cartRoll;
        roll.loop = true;
        roll.playOnAwake = false;
        roll.spatialBlend = 0.75f;
        roll.rolloffMode = AudioRolloffMode.Linear;
        roll.minDistance = 5f;
        roll.maxDistance = 30f;
        roll.dopplerLevel = 0f;
        roll.volume = 0f;
        if (roll.clip != null) roll.Play();
        lastPos = transform.position;
        wasDocked = cart.Docked;
    }

    void Update()
    {
        if (Time.deltaTime <= 0f) return;
        float speed = (transform.position - lastPos).magnitude / Time.deltaTime;
        lastPos = transform.position;
        if (speed > 5f) speed = 0f;                                // reset / teleport
        float target = speed > 0.03f ? Mathf.Clamp01(0.35f + speed / 1.2f) : 0f;
        level = Mathf.MoveTowards(level, target, Time.deltaTime * (target > level ? 8f : 3f));
        if (roll != null) { roll.volume = level; roll.pitch = 0.85f + 0.3f * level; }

        if (cart.Docked && !wasDocked)
        {
            var sm = SoundManager.Instance;
            if (sm != null) sm.PlayAt(sm.cartDock, transform.position, 1f, 40f);
            BurstFX.Dust(transform.position, 0.6f);
        }
        wasDocked = cart.Docked;
    }
}
