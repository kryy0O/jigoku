using UnityEngine;
using UnityEngine.Events;

namespace Jigoku.Level3
{
    /// <summary>
    /// A key/keycard the player walks into. Needs a collider with Is Trigger on.
    /// The keyId must match Door.requiredKeyId.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class KeyPickup : MonoBehaviour
    {
        public string keyId = "RedKey";
        public string displayName = "Red Keycard";
        public float spinSpeed = 90f;
        public float bobHeight = 0.15f;

        [Tooltip("e.g. spawn a zombie wave the moment the key is grabbed.")]
        public UnityEvent onPickedUp;

        Vector3 startPos;

        void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void Start()
        {
            startPos = transform.position;
        }

        void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            transform.position = startPos + Vector3.up * Mathf.Sin(Time.time * 2f) * bobHeight;
        }

        void OnTriggerEnter(Collider other)
        {
            var inv = other.GetComponentInParent<PlayerInventory>();
            if (inv == null) return;

            inv.AddKey(keyId, displayName);
            onPickedUp?.Invoke();
            gameObject.SetActive(false);
        }
    }
}
