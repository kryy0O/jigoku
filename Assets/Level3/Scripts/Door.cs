using UnityEngine;
using UnityEngine.Events;

namespace Jigoku.Level3
{
    /// <summary>
    /// Sliding or swinging door. Can be locked with a key ID ("RedKey"), opened by the player (E),
    /// or opened/closed by events (levers, triggers, the escape sequence).
    ///
    /// Setup: Door object (this script) -> child "Panel" (the mesh + collider that moves).
    /// Add a NavMeshObstacle (Carve on) to the Panel so zombies can't walk through closed doors.
    /// </summary>
    public class Door : MonoBehaviour, IInteractable
    {
        public enum MotionType { Slide, Swing }

        [Header("Panel")]
        public Transform panel;
        public string keyDisplayName;
        public MotionType motion = MotionType.Slide;
        [Tooltip("Slide: local offset when open (e.g. 0,3,0 = slides up like a shutter).")]
        public Vector3 slideOffset = new Vector3(0f, 3f, 0f);
        [Tooltip("Swing: degrees around the panel's local Y axis.")]
        public float swingAngle = 90f;
        public float openSpeed = 1.5f;

        [Header("State")]
        public bool startOpen = false;
        public bool locked = false;
        [Tooltip("Key needed to unlock. Leave empty if it's opened only by a lever/event.")]
        public string requiredKeyId = "";
        public string secondKeyId;
        public bool consumeKey = false;
        [Tooltip("Can the player press E on it? Turn off for gates controlled by levers.")]
        public bool playerCanOperate = true;
        [Tooltip("Once open, the player can't close it again (stops cheesing zombies).")]
        public bool stayOpen = false;

        [Header("Audio (optional)")]
        public AudioSource audioSource;
        public AudioClip openClip;
        public AudioClip closeClip;
        public AudioClip lockedClip;

        [Header("Events")]
        public UnityEvent onOpened;
        public UnityEvent onClosed;
        public UnityEvent onLockedAttempt;

        public bool IsOpen => targetOpen;

        Vector3 closedPos;
        Quaternion closedRot;
        float progress;      // 0 = closed, 1 = open
        bool targetOpen;
        bool initialLocked;
        bool initialOpen;

        void Awake()
        {
            if (panel == null) panel = transform;
            closedPos = panel.localPosition;
            closedRot = panel.localRotation;
            targetOpen = startOpen;
            progress = startOpen ? 1f : 0f;
            initialLocked = locked;
            initialOpen = startOpen;
            Apply();
        }

        void Update()
        {
            float target = targetOpen ? 1f : 0f;
            if (!Mathf.Approximately(progress, target))
            {
                progress = Mathf.MoveTowards(progress, target, openSpeed * Time.deltaTime);
                Apply();
            }
        }

        void Apply()
        {
            float t = Mathf.SmoothStep(0f, 1f, progress);
            if (motion == MotionType.Slide)
                panel.localPosition = closedPos + slideOffset * t;
            else
                panel.localRotation = closedRot * Quaternion.Euler(0f, swingAngle * t, 0f);
        }

        public void Open()
        {
            if (locked || targetOpen) return;
            targetOpen = true;
            Play(openClip);
            onOpened?.Invoke();
        }

        public void Close()
        {
            if (!targetOpen) return;
            targetOpen = false;
            Play(closeClip);
            onClosed?.Invoke();
        }

        /// <summary>Slams shut and locks, e.g. behind the player when entering the zombie hall.</summary>
        public void CloseAndLock()
        {
            Close();
            locked = true;
        }

        public void Toggle()
        {
            if (targetOpen) { if (!stayOpen) Close(); }
            else Open();
        }

        public void Unlock() => locked = false;
        public void Lock() => locked = true;

        /// <summary>Unlock and open in one call (handy for lever events).</summary>
        public void UnlockAndOpen()
        {
            locked = false;
            Open();
        }

        public void ResetDoor()
        {
            locked = initialLocked;
            targetOpen = initialOpen;
            progress = initialOpen ? 1f : 0f;
            Apply();
        }

        // ---- IInteractable ----

        public void Interact(GameObject interactor)
        {
            if (!playerCanOperate) return;

            if (locked)
            {
                var inv = interactor.GetComponent<PlayerInventory>();
                if (inv != null && inv.HasKey(requiredKeyId) && (string.IsNullOrEmpty(secondKeyId) || inv.HasKey(secondKeyId)))
                {
                    locked = false;
                    if (consumeKey) { inv.RemoveKey(requiredKeyId); inv.RemoveKey(secondKeyId); }
                }
                else
                {
                    Play(lockedClip);
                    onLockedAttempt?.Invoke();
                    return;
                }
            }
            Toggle();
        }

        public string GetPrompt(GameObject interactor)
        {
            if (!playerCanOperate) return null;
            if (locked)
            {
                var inv = interactor.GetComponent<PlayerInventory>();
                string keyName = string.IsNullOrEmpty(keyDisplayName) ? requiredKeyId : keyDisplayName;
                if (inv != null && inv.HasKey(requiredKeyId) && (string.IsNullOrEmpty(secondKeyId) || inv.HasKey(secondKeyId))) return $"Unlock with {keyName}";
                return string.IsNullOrEmpty(keyName) ? "Locked" : $"Requires {keyName}";
            }
            if (targetOpen) return stayOpen ? null : "Close";
            return "Open";
        }

        void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
