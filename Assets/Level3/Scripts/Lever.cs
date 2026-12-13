using UnityEngine;
using UnityEngine.Events;

namespace Jigoku.Level3
{
    /// <summary>
    /// A lever / button / generator switch. Press E to fire onActivated.
    /// Wire it to Door.UnlockAndOpen, EscapeSequence.StartEscape, ZombieSpawner.SpawnWave, lights...
    /// </summary>
    public class Lever : MonoBehaviour, IInteractable
    {
        public string prompt = "Pull lever";
        public bool oneShot = true;
        [Tooltip("Optional: requires a key/item, e.g. a fuse.")]
        public string requiredKeyId = "";

        [Header("Visual (optional)")]
        public Transform handle;
        public Vector3 pulledRotation = new Vector3(-60f, 0f, 0f);

        [Header("Audio (optional)")]
        public AudioSource audioSource;
        public AudioClip pullClip;

        public UnityEvent onActivated;

        bool used;
        Quaternion handleStart;

        void Awake()
        {
            if (handle != null) handleStart = handle.localRotation;
        }

        public void Interact(GameObject interactor)
        {
            if (oneShot && used) return;

            if (!string.IsNullOrEmpty(requiredKeyId))
            {
                var inv = interactor.GetComponent<PlayerInventory>();
                if (inv == null || !inv.HasKey(requiredKeyId)) return;
            }

            used = true;
            if (handle != null) handle.localRotation = handleStart * Quaternion.Euler(pulledRotation);
            if (audioSource != null && pullClip != null) audioSource.PlayOneShot(pullClip);
            onActivated?.Invoke();
        }

        public string GetPrompt(GameObject interactor)
        {
            if (oneShot && used) return null;
            if (!string.IsNullOrEmpty(requiredKeyId))
            {
                var inv = interactor.GetComponent<PlayerInventory>();
                if (inv == null || !inv.HasKey(requiredKeyId)) return $"Needs {requiredKeyId}";
            }
            return prompt;
        }

        public void ResetLever()
        {
            used = false;
            if (handle != null) handle.localRotation = handleStart;
        }
    }
}
