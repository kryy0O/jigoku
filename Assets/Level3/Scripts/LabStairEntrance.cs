using UnityEngine;

namespace Jigoku.Level3
{
    // The stair landing hands control to the first-person rig used by the lab puzzles.
    public sealed class LabStairEntrance : MonoBehaviour
    {
        public Level3Encounter encounter;
        public GameObject labPlayer;

        Transform stairPlayer;
        BoxCollider landing;

        void Start()
        {
            // Read the landing as a volume, so it does not fire the lower game's hazard callbacks.
            landing = GetComponent<BoxCollider>();
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) stairPlayer = player.transform;
        }

        void Update()
        {
            if (stairPlayer == null || labPlayer.activeSelf) return;
            var volume = new Bounds(landing.center, landing.size);
            if (volume.Contains(transform.InverseTransformPoint(stairPlayer.position)))
                Enter(stairPlayer.gameObject);
        }

        public void Enter(GameObject player)
        {
            if (player == null || labPlayer.activeSelf) return;
            var previousCamera = Camera.main;
            if (previousCamera != null && !previousCamera.transform.IsChildOf(player.transform))
                previousCamera.gameObject.SetActive(false);

            player.SetActive(false);
            labPlayer.SetActive(true);
            encounter.Enter(labPlayer);
        }
    }
}
