using UnityEngine;

namespace Jigoku.Level3
{
    /// <summary>
    /// Walk through it to set the respawn point. Needs a collider with Is Trigger on.
    /// The respawn spot is this object's position/rotation (or the optional spawnPoint child).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        public Transform spawnPoint;

        void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null) return;
            Transform point = spawnPoint != null ? spawnPoint : transform;
            bool isNew = health.respawnPoint != point;
            health.SetRespawnPoint(point);
            if (isNew && GameManager.Instance != null)
                GameManager.Instance.ShowHint("Checkpoint reached!", 2.5f);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.blue;
            Transform p = spawnPoint != null ? spawnPoint : transform;
            Gizmos.DrawWireSphere(p.position, 0.4f);
            Gizmos.DrawRay(p.position, p.forward);
        }
    }
}
