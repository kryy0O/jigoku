using UnityEngine;

namespace Jigoku.Level3
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Level3Hazard : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health != null) health.Kill();
        }
    }
}
