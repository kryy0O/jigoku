using UnityEngine;
using Jigoku.Level3;

// Player controller: Connects to the GameManager (lives, per-level goals) and to Level 3's PlayerHealth.
[RequireComponent(typeof(CharacterController))]
public class PlayerMove : MonoBehaviour
{
    public float speed = 5f;
    public float jumpHeight = 2.5f;
    public float gravity = -25f;

    CharacterController cc;
    float yVelocity;
    float lastGrounded;       
    Vector3 startPos;         // Respawn position (updated at checkpoints)
    Quaternion startRot;      // Respawn rotation (updated at checkpoints)
    Collider lastCheckpoint;  // The checkpoint announced last
    bool cleared;             // True only after clearing the FINAL level

    void Start()
    {
        cc = GetComponent<CharacterController>();
        startPos = transform.position;   // First respawn point = where the player starts
        startRot = transform.rotation;

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
    }

    void Update()
    {
        // The player cannot move after clearing the final level
        if (cleared) return;

        // PlayerHealth is added to the player at runtime, so look it up each time.
        if (TryGetComponent(out PlayerHealth deadCheck) && deadCheck.IsDead)
        {
            yVelocity = 0f;
            return;
        }

        // Movement following Main Camera look direction (Roblox style)
        float moveX = Input.GetAxis("Horizontal"); // A & D / Arrow keys
        float moveZ = Input.GetAxis("Vertical");   // W & S / Arrow keys

        Vector3 camForward = Camera.main.transform.forward;
        Vector3 camRight = Camera.main.transform.right;

        // Lock Y axis so the player doesn't float up/down when moving
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDir = (camForward * moveZ + camRight * moveX).normalized;
        Vector3 move = moveDir * speed;

        // Automatically rotate player towards movement direction
        if (moveDir != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 15f * Time.deltaTime);
        }

        // Ground check
        float castDist = cc.height / 2f - cc.radius * 0.9f + 0.15f;
        bool grounded = cc.isGrounded || Physics.SphereCast(
            transform.position + cc.center, cc.radius * 0.9f, Vector3.down,
            out RaycastHit hit, castDist, ~0, QueryTriggerInteraction.Ignore);

        // Only count as grounded while not moving upward
        if (grounded && yVelocity <= 0f)
        {
            lastGrounded = Time.time;
            yVelocity = -2f;
        }

        // Jump with a short grace period
        if (Time.time - lastGrounded < 0.15f && Input.GetButtonDown("Jump"))
        {
            yVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            lastGrounded = -1f; // Stops double jumps
        }

        yVelocity += gravity * Time.deltaTime;
        move.y = yVelocity;

        cc.Move(move * Time.deltaTime);

        // Lose a life and respawn if the player falls too far
        if (transform.position.y < -15f) Die();
    }

    void OnTriggerEnter(Collider other)
    {
        if (cleared) return;

        if (other.CompareTag("FallZone"))
        {
            // Fell into lava or hit a hazard
            Die();
        }
        else if (other.CompareTag("Checkpoint"))
        {
            // CHECKPOINT: Respawn in the MIDDLE of the checkpoint
            Vector3 centre = other.bounds.center;
            startPos = new Vector3(centre.x, transform.position.y, centre.z);
            startRot = transform.rotation;

            // Only announce each checkpoint once
            if (other != lastCheckpoint && GameManager.Instance != null)
                GameManager.Instance.ShowHint("Checkpoint reached!", 2.5f);
            lastCheckpoint = other;
        }
        else if (other.CompareTag("Goal"))
        {
            // Each level has its own goal (LevelGoal script)
            LevelGoal goal = other.GetComponent<LevelGoal>();
            if (goal != null && GameManager.Instance != null)
            {
                bool finishedTower = GameManager.Instance.LevelCleared(goal.levelNumber);
                if (finishedTower)
                {
                    cleared = true;
                }
            }
        }
    }

    // In Level 3, PlayerHealth owns death + respawn
    void Die()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentLevel == 3
            && TryGetComponent(out PlayerHealth health)
            && health.respawnPoint != null)
        {
            health.Kill(); // PlayerHealth takes a heart and respawns at the Level 3 checkpoint
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.LoseLife())
            return;
        Respawn();
    }

    // Move the player back to the last respawn point
    void Respawn()
    {
        cc.enabled = false;   // CharacterController must be disabled to teleport
        transform.position = startPos;
        transform.rotation = startRot;
        yVelocity = 0;
        cc.enabled = true;
    }
}