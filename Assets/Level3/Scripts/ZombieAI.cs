using UnityEngine;
using UnityEngine.AI;

namespace Jigoku.Level3
{
    /// <summary>
    /// Zombie brain: Dormant -> Idle (shamble around) -> Chase (sees you) -> Attack (in reach).
    /// Mobile zombies use the encounter's baked NavMesh.
    /// Optional Animator parameters: float "Speed", trigger "Attack", trigger "Die".
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ZombieAI : MonoBehaviour
    {
        public enum State { Dormant, Idle, Chase, Attack, Dead }

        [Header("Start")]
        [Tooltip("Dormant zombies stand still (lying down, behind glass...) until Wake() is called by a TriggerZone.")]
        public bool startDormant = false;
        public bool stationary;

        [Header("Senses")]
        public float detectRange = 12f;
        [Tooltip("Stop chasing if the player gets this far away.")]
        public float loseRange = 25f;
        [Range(0, 360)] public float fieldOfView = 140f;
        [Tooltip("Always notices the player this close, even from behind.")]
        public float hearingRange = 4f;
        [Tooltip("Layers that block sight (walls). Exclude the Zombie layer.")]
        public LayerMask sightBlockers = ~0;
        public float eyeHeight = 1.6f;

        [Header("Movement")]
        public float wanderSpeed = 0.8f;
        public float chaseSpeed = 3.2f;
        public float wanderRadius = 4f;

        [Header("Optional")]
        public Animator animator;
        public AudioSource audioSource;
        public AudioClip groanClip;
        public AudioClip attackClip;

        public State CurrentState { get; private set; }

        NavMeshAgent agent;
        Transform player;
        PlayerHealth playerHealth;
        Vector3 home;
        Collider playerBody;
        float nextWanderTime;
        float nextRepathTime;
        bool hasSpeedParam, hasAttackParam, hasDieParam;

        void Awake()
        {
            home = transform.position;
            agent = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                foreach (var p in animator.parameters)
                {
                    if (p.name == "Speed") hasSpeedParam = true;
                    if (p.name == "Attack") hasAttackParam = true;
                    if (p.name == "Die") hasDieParam = true;
                }
            }
        }

        void Start()
        {
            // A gate can start pursuit in the same frame that this resident appears.
            if (CurrentState == State.Chase) return;
            SetState(startDormant ? State.Dormant : State.Idle);
        }

        public void SetTarget(PlayerHealth target)
        {
            playerHealth = target;
            playerBody = target != null ? target.GetComponent<Collider>() : null;
            player = target != null ? target.transform : null;
        }

        /// <summary>Wakes a dormant zombie and sends it straight at the player.</summary>
        public void Wake()
        {
            if (CurrentState == State.Dormant || CurrentState == State.Idle)
            {
                PlaySound(groanClip);
                SetState(State.Chase);
            }
        }

        /// <summary>Puts the zombie back to its starting state (e.g. after the player respawns).</summary>
        public void ResetZombie()
        {
            if (CurrentState == State.Dead) return;
            if (agent.isOnNavMesh) agent.Warp(home);

            SetState(startDormant ? State.Dormant : State.Idle);
        }

        public void Die()
        {
            if (CurrentState == State.Dead) return;
            SetState(State.Dead);
            if (hasDieParam) animator.SetTrigger("Die");
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Destroy(gameObject, 5f);
        }

        void Update()
        {
            if (stationary || !agent.isOnNavMesh || player == null || CurrentState == State.Dead) return;

            if (playerHealth != null && playerHealth.IsDead && CurrentState != State.Dormant)
            {
                if (CurrentState != State.Idle) SetState(State.Idle);
            }

            switch (CurrentState)
            {
                case State.Dormant: break;
                case State.Idle:    UpdateIdle();   break;
                case State.Chase:   UpdateChase();  break;
                case State.Attack:  break;
            }

            if (hasSpeedParam) animator.SetFloat("Speed", agent.velocity.magnitude);
        }

        void UpdateIdle()
        {
            if (CanSensePlayer())
            {
                PlaySound(groanClip);
                SetState(State.Chase);
                return;
            }

            if (Time.time >= nextWanderTime && !agent.pathPending && agent.remainingDistance < 0.5f)
            {
                Vector3 random = home + Random.insideUnitSphere * wanderRadius;
                if (NavMesh.SamplePosition(random, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
                    agent.SetDestination(hit.position);
                nextWanderTime = Time.time + Random.Range(3f, 7f);
            }
        }

        void UpdateChase()
        {
            if (playerHealth != null && playerHealth.IsDead) { SetState(State.Idle); return; }

            float dist = Vector3.Distance(transform.position, player.position);
            if (dist > loseRange) { SetState(State.Idle); return; }


            if (Time.time >= nextRepathTime)
            {
                if (NavMesh.SamplePosition(player.position, out NavMeshHit hit, 1.25f, agent.areaMask))
                    agent.SetDestination(hit.position);
                nextRepathTime = Time.time + 0.2f;
            }
        }

        void OnTriggerEnter(Collider other) => TouchPlayer(other);
        void OnTriggerStay(Collider other) => TouchPlayer(other);

        void TouchPlayer(Collider other)
        {
            if (stationary || CurrentState == State.Dead || playerHealth == null || playerHealth.IsDead) return;
            if (other.isTrigger || other.GetComponentInParent<PlayerHealth>() != playerHealth) return;
            Vector3 chest = transform.position + Vector3.up * 1.18f;
            Vector3 target = other.bounds.center;
            if (Physics.Linecast(chest, target, out RaycastHit hit, sightBlockers, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<PlayerHealth>() != playerHealth) return;
            SetState(State.Attack);
            if (hasAttackParam) animator.SetTrigger("Attack");
            PlaySound(attackClip);
            playerHealth.Kill();
        }

        bool CanSensePlayer()
        {
            if (playerHealth != null && playerHealth.IsDead) return false;

            Vector3 toPlayer = player.position - transform.position;
            float dist = toPlayer.magnitude;
            if (dist <= hearingRange) return true;
            if (dist > detectRange) return false;
            if (Vector3.Angle(transform.forward, toPlayer) > fieldOfView * 0.5f) return false;

            return HasClearSight();
        }

        bool HasClearSight()
        {
            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 target = playerBody != null ? playerBody.bounds.center : player.position + Vector3.up;
            Vector3 direction = target - eye;
            if (Physics.Raycast(eye, direction.normalized, out RaycastHit hit,
                                direction.magnitude, sightBlockers, QueryTriggerInteraction.Ignore))
            {
                return hit.transform == player || hit.transform.IsChildOf(player);
            }
            return true;
        }

        void SetState(State s)
        {
            CurrentState = s;
            if (agent == null || !agent.isOnNavMesh) return;

            switch (s)
            {
                case State.Dormant:
                case State.Dead:
                    agent.isStopped = true;
                    agent.ResetPath();
                    break;
                case State.Idle:
                    agent.isStopped = false;
                    agent.speed = wanderSpeed;
                    agent.ResetPath();
                    nextWanderTime = Time.time + Random.Range(0.5f, 2f);
                    break;
                case State.Chase:
                    agent.isStopped = false;
                    agent.speed = chaseSpeed;
                    nextRepathTime = 0f;
                    break;
                case State.Attack:
                    agent.isStopped = true;
                    agent.ResetPath();
                    break;
            }
        }

        void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectRange);

            Gizmos.color = Color.cyan;   Gizmos.DrawWireSphere(transform.position, hearingRange);
        }
    }
}
