using UnityEngine;

namespace Jigoku.Level3
{
    public sealed class LabCartPusher : MonoBehaviour
    {
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (Mathf.Abs(hit.normal.y) > .55f || GetComponent<PlayerHealth>().IsDead) return;
            if (hit.collider.TryGetComponent(out FuseCart cart)
                && cart.Push(Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up), Time.deltaTime)
                && TryGetComponent(out PlayerAnimation anim))
                anim.NotifyPushing();
        }
    }
}