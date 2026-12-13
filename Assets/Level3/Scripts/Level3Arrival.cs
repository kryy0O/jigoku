using UnityEngine;

namespace Jigoku.Level3
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Level3Arrival : MonoBehaviour
    {
        public Level3Encounter encounter;
        public Transform spawnPoint;

        void OnTriggerEnter(Collider other)
        {
            Transform candidate = other.transform;
            while (candidate != null && !candidate.CompareTag("Player"))
                candidate = candidate.parent;
            if (candidate != null)
            {
                encounter.Bind(candidate.gameObject);

                if (spawnPoint != null
                    && candidate.TryGetComponent(out PlayerHealth health)
                    && health.respawnPoint == null)
                {
                    health.SetRespawnPoint(spawnPoint);
                }
            }
        }
    }
}