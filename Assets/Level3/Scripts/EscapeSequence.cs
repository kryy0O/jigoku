using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Jigoku.Level3
{
    /// <summary>
    /// The finale: when started (usually by the generator Lever), opens the exit gate,
    /// starts a countdown and keeps spawning hordes. Reach the exit TriggerZone
    /// (wire its onEnter to PlayerEscaped) before time runs out.
    /// </summary>
    public class EscapeSequence : MonoBehaviour
    {
        public Level3Encounter encounter;

        public float timeLimit = 60f;

        [Header("Doors")]
        public Door[] doorsToOpenOnStart;
        public Door[] doorsToCloseOnTimeUp;

        [Header("Horde")]
        public ZombieSpawner[] hordeSpawners;
        public float hordeInterval = 12f;

        [Header("Fail")]
        public bool killPlayerOnTimeUp = true;
        public PlayerHealth playerHealth;
        public AudioSource alarm;

        [Header("Events")]
        public UnityEvent onEscapeStarted;
        public UnityEvent onEscaped;   // e.g. LevelTeleport to Level 4, or show a win screen
        public UnityEvent onTimeUp;

        public bool IsRunning { get; private set; }
        public bool HasEscaped { get; private set; }

        float timeLeft;
        Coroutine hordeRoutine;
        bool triggered;    // true once the winch gate has started the escape
        bool hooked;       // true once we listen to the player's death/respawn

        public void StartEscape()
        {
            if (IsRunning || HasEscaped) return;

            // PlayerHealth is added at runtime, so get it from Level3Encounter
            if (playerHealth == null && encounter != null) playerHealth = encounter.Player;
            if (playerHealth == null) return;

            HookPlayer();
            if (!triggered) timeLeft = timeLimit; // full time only the first time; after a respawn the countdown continues
            triggered = true;
            IsRunning = true;

            // Tell every spawner who to chase
            foreach (var s in hordeSpawners)
                if (s != null) s.target = playerHealth;

            foreach (var d in doorsToOpenOnStart)
                if (d != null) d.UnlockAndOpen();

            if (alarm != null) alarm.Play();
            hordeRoutine = StartCoroutine(HordeLoop());
            onEscapeStarted?.Invoke();
        }

        // Listen to the player once: death cancels the escape, respawn starts it again
        void HookPlayer()
        {
            if (hooked) return;
            hooked = true;
            playerHealth.onDied.AddListener(Cancel);
            playerHealth.onRespawned.AddListener(RestartAfterRespawn);
        }

        void RestartAfterRespawn()
        {
            if (triggered && !HasEscaped) StartEscape();
        }

        void OnDestroy()
        {
            if (!hooked || playerHealth == null) return;
            playerHealth.onDied.RemoveListener(Cancel);
            playerHealth.onRespawned.RemoveListener(RestartAfterRespawn);
        }

        IEnumerator HordeLoop()
        {
            while (IsRunning)
            {
                foreach (var s in hordeSpawners)
                    if (s != null) s.SpawnWave();
                yield return new WaitForSeconds(hordeInterval);
            }
        }

        void Update()
        {
            if (!IsRunning) return;
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) TimeUp();
        }

        /// <summary>Wire the exit TriggerZone's onEnter to this.</summary>
        public void PlayerEscaped()
        {
            if (!IsRunning) return;
            IsRunning = false;
            HasEscaped = true;
            if (hordeRoutine != null) StopCoroutine(hordeRoutine);
            foreach (var s in hordeSpawners)
                if (s != null) s.ClearAll();
            onEscaped?.Invoke();
        }

        void TimeUp()
        {
            IsRunning = false;
            timeLeft = 0f;
            if (hordeRoutine != null) StopCoroutine(hordeRoutine);

            foreach (var d in doorsToCloseOnTimeUp)
                if (d != null) d.CloseAndLock();

            onTimeUp?.Invoke();

            // Out of time = Game Over (not just a lost heart)
            if (GameManager.Instance != null)
            {
                foreach (var s in hordeSpawners)
                    if (s != null) s.ClearAll();
                GameManager.Instance.TriggerGameOver("Out of time!");
            }
            else if (killPlayerOnTimeUp && playerHealth != null) playerHealth.Kill();
        }

        /// <summary>Stops everything and resets doors/zombies so the player can try again. Wire to PlayerHealth.onDied.</summary>
        public void Cancel()
        {
            if (HasEscaped) return;
            if (alarm != null) alarm.Stop();
            IsRunning = false;
            if (hordeRoutine != null) StopCoroutine(hordeRoutine);
            foreach (var s in hordeSpawners)
                if (s != null) s.ClearAll();
            foreach (var d in doorsToOpenOnStart)
                if (d != null) d.CloseAndLock();
        }

        public void ResetSequence()
        {
            HasEscaped = false;
            foreach (var d in doorsToOpenOnStart)
                if (d != null) d.ResetDoor();
            foreach (var d in doorsToCloseOnTimeUp)
                if (d != null) d.ResetDoor();
        }

        int lastShownSecond = -1;

        // Escape countdown goes to the shared hint text instead of OnGUI
        void LateUpdate()
        {
            if (GameManager.Instance == null || !IsRunning) return;
            int s = Mathf.CeilToInt(timeLeft);
            if (s == lastShownSecond) return;
            lastShownSecond = s;
            GameManager.Instance.ShowHint($"Escape to the North exit\nESCAPE: {s}s", 1.5f);
        }
    }
}
