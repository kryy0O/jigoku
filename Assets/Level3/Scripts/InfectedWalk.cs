using UnityEngine;
using UnityEngine.AI;
namespace Jigoku.Level3
{
    public sealed class InfectedWalk : MonoBehaviour
    {
        public Animator walk;
        public NavMeshAgent agent;

        void Update()
        {
            // The agent moves the body; the imported clip supplies the footwork.
            walk.speed = agent.enabled && agent.isOnNavMesh ? Mathf.Clamp(agent.velocity.magnitude / 2f, 0, 1.65f) : 0;
        }
    }
}
