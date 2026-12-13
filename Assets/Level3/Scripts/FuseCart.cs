using UnityEngine;


namespace Jigoku.Level3
{
    // The cart rides a floor guide so it can always reach its own load pad.
    public sealed class FuseCart : MonoBehaviour
    {
        public BoxCollider pad;
        public KeyPickup fuse;
        public Transform shutter;
        public Renderer indicator;
        public Material lockedLight, readyLight;
        public float pushSpeed = 1.35f;
        Vector3 home, shutterHome;
        int lastPushFrame = -1;
        public bool Docked { get; private set; }

        void Awake()
        {
            home = transform.localPosition;
            shutterHome = shutter.localPosition;
        }

        // Returns true when the cart was actually pushed this frame (used to play the push animation).
        public bool Push(Vector3 direction, float seconds)
        {
            if (Docked || seconds <= 0 || lastPushFrame == Time.frameCount) return false;
            Vector3 remaining = pad.transform.position - transform.position;
            remaining.y = 0;
            if (Vector3.Dot(direction.normalized, remaining.normalized) < .6f) return false;
            lastPushFrame = Time.frameCount;
            transform.position += Vector3.ClampMagnitude(remaining, pushSpeed * Mathf.Min(seconds, .06f));
            Physics.SyncTransforms();
            Vector3 load = transform.position + pad.transform.up * .5f;
            if (!pad.bounds.Contains(load) || remaining.magnitude > .1f) return true;
            Docked = true;
            transform.position += Vector3.ProjectOnPlane(pad.transform.position-transform.position,Vector3.up);
            shutter.localPosition = shutterHome + Vector3.up * 1.12f;
            indicator.sharedMaterial = readyLight;
            fuse.gameObject.SetActive(true);
            return true;
        }

        void OnCollisionStay(Collision collision)
        {
            var body = collision.rigidbody;
            if (body == null || !body.TryGetComponent(out PlayerHealth health) || health.IsDead) return;
            Push(body.velocity, Time.fixedDeltaTime);
        }

        public void ResetLock()
        {
            Docked = false;
            transform.localPosition = home;
            shutter.localPosition = shutterHome;
            indicator.sharedMaterial = lockedLight;
            fuse.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
    }
}