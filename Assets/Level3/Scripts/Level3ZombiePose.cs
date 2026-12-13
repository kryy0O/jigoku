using UnityEngine;
using UnityEngine.AI;

namespace Jigoku.Level3
{
    public sealed class Level3ZombiePose : MonoBehaviour
    {
        public ZombieAI zombie;
        public NavMeshAgent agent;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;
        public Transform head;
        public bool specimen;

        void LateUpdate()
        {
            bool awake = zombie.CurrentState != ZombieAI.State.Dormant;
            float walk = !specimen && agent.isOnNavMesh
                ? Mathf.Clamp01(agent.velocity.magnitude / 2f) : 0f;
            float stride = Mathf.Sin(Time.time * 9f + transform.position.z) * 31f * walk;
            leftLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
            float reach = awake ? -62f : -9f;
            float attack = zombie.CurrentState == ZombieAI.State.Attack ? Mathf.Sin(Time.time * 11f) * 18f : 0f;
            leftArm.localRotation = Quaternion.Euler(reach + attack + stride * 0.3f, 0f, 10f);
            rightArm.localRotation = Quaternion.Euler(reach + attack - stride * 0.3f, 0f, -12f);
            head.localRotation = Quaternion.Euler(awake ? -5f : 20f, 0f, awake ? 9f : 14f);
        }
    }
}
