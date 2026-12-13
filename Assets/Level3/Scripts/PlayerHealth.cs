using UnityEngine;
using UnityEngine.Events;

namespace Jigoku.Level3
{
    /// <summary>
    /// Put this on the Player. Zombies call TakeDamage().
    /// Because all levels share one scene, the player respawns at the last checkpoint
    /// instead of reloading the scene (which would send them back to lvl1).
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float invulnerableTime = 0.5f;

        public Transform respawnPoint;

        public float respawnDelay = 0.5f;

        [Header("Events")]
        public UnityEvent<float> onDamaged = new UnityEvent<float>();   // passes current health
        public UnityEvent onDied = new UnityEvent();             // wire ZombieSpawner.ClearAll, EscapeSequence.Cancel, etc.
        public UnityEvent onRespawned = new UnityEvent();

        public float CurrentHealth { get; private set; }
        public bool IsDead { get; private set; }

        float invulnerableUntil;

        void Awake()
        {
            CurrentHealth = maxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || Time.time < invulnerableUntil) return;

            invulnerableUntil = Time.time + invulnerableTime;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            onDamaged?.Invoke(CurrentHealth);

            if (CurrentHealth <= 0f) Die();
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        }

        /// <summary>Instantly kill the player (used by EscapeSequence when time runs out).</summary>
        public void Kill()
        {
            if (IsDead) return;
            CurrentHealth = 0f;
            Die();
        }

        /// <summary>Called by Checkpoint (or a TriggerZone event) to update the respawn spot.</summary>
        public void SetRespawnPoint(Transform point)
        {
            respawnPoint = point;
        }

        void Die()
        {
            IsDead = true;
            onDied?.Invoke(); // still runs so zombies get cleared, escape sequence cancelled, etc.

            bool hasLivesLeft = GameManager.Instance == null || GameManager.Instance.LoseLife();

            if (hasLivesLeft)
                Invoke(nameof(RespawnNow), respawnDelay);
        }

        public void RespawnNow()
        {
            CancelInvoke(nameof(RespawnNow));
            if (respawnPoint != null)
            {
                Vector3 position = respawnPoint.position;
                if (TryGetComponent(out CharacterController controller))
                    position += Vector3.up * (controller.height * 0.5f - controller.center.y) * Mathf.Abs(transform.lossyScale.y);
                PlayerTeleport.Teleport(gameObject, position, respawnPoint.rotation);
            }

            CurrentHealth = maxHealth;
            IsDead = false;
            invulnerableUntil = Time.time + 1.5f;
            onRespawned?.Invoke();
        }
    }
}