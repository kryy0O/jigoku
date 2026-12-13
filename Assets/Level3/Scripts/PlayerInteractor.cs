using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Jigoku.Level3
{
    /// <summary>
    /// Put this on the Player. Looks forward from the camera; press E to use doors and levers.
    /// Works with both the old Input Manager and the new Input System.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Transform viewPoint;
        public float originHeight;
        public PlayerHealth health;
        public float interactRange = 3f;
        public LayerMask interactMask = ~0;

        IInteractable current;
        string currentPrompt;

        void Start()
        {
            if (viewPoint == null && Camera.main != null) viewPoint = Camera.main.transform;
        }

        void Update()
        {
            current = null;
            currentPrompt = null;
            if (health != null && health.IsDead) return;
            if (viewPoint == null && Camera.main != null) viewPoint = Camera.main.transform;
            if (viewPoint == null) return;

            Vector3 origin = viewPoint.position + Vector3.up * originHeight;
            float maxDist = interactRange + Vector3.Distance(origin, transform.position);
            RaycastHit[] hits = Physics.RaycastAll(origin, viewPoint.forward, maxDist, interactMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;                   
                if (Vector3.Distance(transform.position, hit.point) > interactRange) break;  

                current = hit.collider.GetComponentInParent<IInteractable>();
                if (current != null) currentPrompt = current.GetPrompt(gameObject);
                break;                                                                       
            }

            if (current == null) FindNearbyInteractable();

            if (InteractPressed()) TryInteract();
        }

        public float nearbyRadius = 1.8f;

        void FindNearbyInteractable()
        {
            Vector3 center = transform.position + Vector3.up;
            Vector3 facing = Vector3.ProjectOnPlane(viewPoint.forward, Vector3.up).normalized;
            float best = float.MaxValue;
            foreach (Collider c in Physics.OverlapSphere(center, nearbyRadius, interactMask, QueryTriggerInteraction.Ignore))
            {
                if (c.transform.IsChildOf(transform)) continue;
                var candidate = c.GetComponentInParent<IInteractable>();
                if (candidate == null) continue;
                string prompt = candidate.GetPrompt(gameObject);
                if (string.IsNullOrEmpty(prompt)) continue;

                Vector3 to = c.ClosestPoint(center) - center;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist > 0.05f && Vector3.Angle(facing, to) > 100f) continue; 
                if (dist < best) { best = dist; current = candidate; currentPrompt = prompt; }
            }
        }

        // Runs after Update every frame (even when Update returned early), so the prompt always clears
        void LateUpdate()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.SetPrompt(string.IsNullOrEmpty(currentPrompt) ? "" : $"[E] {currentPrompt}");
        }

        public void TryInteract()
        {
            if (health == null || !health.IsDead) current?.Interact(gameObject);
        }

        static bool InteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }
    }
}