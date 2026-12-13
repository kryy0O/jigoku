using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Jigoku.Level3
{
    /// <summary>
    /// Spawns waves of zombies at spawn points. Call SpawnWave() from a TriggerZone or EscapeSequence.
    /// </summary>
    public class ZombieSpawner : MonoBehaviour
    {
        public GameObject zombiePrefab;
        public GameObject[] variants;
        int spawned;
        [Tooltip("Empty objects placed in the room (vents, doorways, behind crates).")]
        public Transform[] spawnPoints;
        public int zombiesPerWave = 4;
        public float delayBetweenSpawns = 0.6f;
        [Tooltip("Spawned zombies chase the player straight away.")]
        public bool wakeOnSpawn = true;
        [Tooltip("Never more than this many alive from this spawner (keeps performance OK).")]
        public int maxAlive = 12;
        [HideInInspector] public PlayerHealth target;
        int nextSpawnPoint;

        readonly List<ZombieAI> alive = new List<ZombieAI>();

        public void SpawnWave()
        {
            StartCoroutine(SpawnRoutine(zombiesPerWave));
        }

        IEnumerator SpawnRoutine(int count)
        {
            for (int i = 0; i < count; i++)
            {
                alive.RemoveAll(z => z == null);
                if (alive.Count >= maxAlive) yield break;

                SpawnOne();
                yield return new WaitForSeconds(delayBetweenSpawns);
            }
        }

        void SpawnOne()
        {
            if (zombiePrefab == null || spawnPoints == null || spawnPoints.Length == 0) return;

            Transform point = spawnPoints[nextSpawnPoint];
            nextSpawnPoint = (nextSpawnPoint + 1) % spawnPoints.Length;
            Vector3 pos = point.position;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                pos = hit.position;
            else
            {
                Debug.LogWarning($"{name}: spawn point {point.name} is not near the NavMesh.", point);
                return;
            }

            int index = variants == null ? 0 : spawned++ % (variants.Length + 1);
            GameObject skin = index == 0 ? zombiePrefab : variants[index - 1];
            GameObject go = Instantiate(skin, pos, point.rotation, transform);
            var zombie = go.GetComponent<ZombieAI>();
            if (zombie == null) return;

            zombie.startDormant = false;
            zombie.SetTarget(target);
            alive.Add(zombie);
            if (wakeOnSpawn) StartCoroutine(WakeNextFrame(zombie)); // after its Start() runs
        }

        IEnumerator WakeNextFrame(ZombieAI z)
        {
            yield return null;
            if (z != null) z.Wake();
        }

        /// <summary>Removes every zombie this spawner made (call on player death / level reset).</summary>
        public void ClearAll()
        {
            StopAllCoroutines();
            foreach (var z in alive)
                if (z != null) Destroy(z.gameObject);
            alive.Clear();
            nextSpawnPoint = 0;
        }

        void OnDrawGizmos()
        {
            if (spawnPoints == null) return;
            Gizmos.color = Color.green;
            foreach (var p in spawnPoints)
                if (p != null) Gizmos.DrawWireSphere(p.position, 0.5f);
        }
    }
}
