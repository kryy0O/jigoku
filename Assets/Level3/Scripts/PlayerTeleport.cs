using UnityEngine;

namespace Jigoku.Level3
{
    /// <summary>
    /// Safely moves the player. A CharacterController overwrites transform.position
    /// on its next Move(), so it has to be disabled during the move.
    /// </summary>
    public static class PlayerTeleport
    {
        public static void Teleport(GameObject player, Vector3 position, Quaternion rotation)
        {
            var cc = player.GetComponent<CharacterController>();
            var rb = player.GetComponent<Rigidbody>();

            if (cc != null) cc.enabled = false;

            if (rb != null && !rb.isKinematic)
            {
                rb.position = position;
                rb.rotation = rotation;
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            player.transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();

            if (cc != null) cc.enabled = true;
        }
    }
}
