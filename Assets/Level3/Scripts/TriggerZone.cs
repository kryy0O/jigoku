using UnityEngine;
using UnityEngine.Events;

namespace Jigoku.Level3
{
    /// <summary>
    /// A general-purpose trigger box. Put it on an empty object with a Box Collider (Is Trigger on).
    /// Use the events in the Inspector to wake zombies, spawn waves, close doors behind the player,
    /// play sounds, start the escape timer, etc.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TriggerZone : MonoBehaviour
    {
        public string requiredTag = "Player";
        [Tooltip("Fire only the first time the player enters.")]
        public bool triggerOnce = true;
        [Tooltip("Optional delay before onEnter fires (good for jump scares).")]
        public float delay = 0f;

        [Header("Shortcut: zombies to wake when the player enters")]
        public ZombieAI[] wakeZombies = System.Array.Empty<ZombieAI>();

        [Header("Events")]
        public UnityEvent onEnter;
        public UnityEvent onExit;

        [Header("Gizmo")]
        public Color gizmoColor = new Color(1f, 0.2f, 0.2f, 0.25f);

        bool hasFired;

        void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        bool IsTarget(Collider other)
        {
            for (Transform candidate = other.transform; candidate != null; candidate = candidate.parent)
                if (candidate.CompareTag(requiredTag)) return true;
            return false;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!IsTarget(other)) return;
            if (triggerOnce && hasFired) return;
            hasFired = true;

            if (delay > 0f) Invoke(nameof(Fire), delay);
            else Fire();
        }

        void OnTriggerExit(Collider other)
        {
            if (!IsTarget(other)) return;
            onExit?.Invoke();
        }

        void Fire()
        {
            foreach (var z in wakeZombies)
                if (z != null) z.Wake();
            onEnter?.Invoke();
        }

        /// <summary>Lets a one-shot trigger fire again (call this on player respawn).</summary>
        public void ResetTrigger()
        {
            CancelInvoke(nameof(Fire));
            hasFired = false;
        }

        void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = gizmoColor;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
