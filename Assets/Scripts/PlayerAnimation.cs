using UnityEngine;
using Jigoku.Level3;

// Feeds Speed + Grounded to the Animator on the Character (Timmy model) and turns the model toward its movement.
[RequireComponent(typeof(CharacterController))]
public class PlayerAnimation : MonoBehaviour
{
    public Transform model;
    public Animator animator;

    public float jogSpeed = 5.5f;
    public float turnSpeed = 15f;
    public float groundedGrace = 0.1f;
    public float speedDamp = 0.08f;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int GroundedId = Animator.StringToHash("Grounded");

    static readonly int PushingId = Animator.StringToHash("Pushing");
    static readonly int VictoryId = Animator.StringToHash("Victory");
    bool hasPushing, hasVictory;
    float pushUntil;

    CharacterController cc;
    PlayerMove tempMove;
    Level3PreviewController level3Move;
    Quaternion facing;
    float lastGroundedTime;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        tempMove = GetComponent<PlayerMove>();
        level3Move = GetComponent<Level3PreviewController>(); // may be added at runtime by Level3Encounter
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (model == null && animator != null) model = animator.transform;
        if (animator != null)
        {
            animator.applyRootMotion = false; // the CharacterController does the moving
            foreach (var p in animator.parameters)
            {
                if (p.nameHash == PushingId) hasPushing = true;
                if (p.nameHash == VictoryId) hasVictory = true;
            }
        }
        if (model != null) facing = model.rotation;
        lastGroundedTime = Time.time;
    }

    void Update()
    {
        if (animator == null) return;
        if (level3Move == null) level3Move = GetComponent<Level3PreviewController>();

        // The game freezes time on the Win screen -> victory pose is on unscaled time.
        bool won = HasWon;
        animator.updateMode = won ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
        if (hasVictory) animator.SetBool(VictoryId, won);
        if (won) return;

        Vector3 v = cc.velocity;
        v.y = 0f;
        float speed = v.magnitude;

        bool level3Active = level3Move != null && level3Move.enabled;
        if (!level3Active && tempMove != null && tempMove.enabled && tempMove.speed > 0.01f)
            speed *= jogSpeed / tempMove.speed;

        if (cc.isGrounded || NearGround()) lastGroundedTime = Time.time;   // [JIGOKU] steadier on bumpy floors
        bool grounded = Time.time - lastGroundedTime <= groundedGrace;

        animator.SetFloat(SpeedId, speed, speedDamp, Time.deltaTime);
        animator.SetBool(GroundedId, grounded);
        if (hasPushing) animator.SetBool(PushingId, Time.time < pushUntil);
    }

    // [JIGOKU] cc.isGrounded flickers on bumpy floors / slopes; also count the ground just below the feet.
    bool NearGround()
    {
        if (cc.velocity.y > 1f) return false;   // going up = jumping
        float dist = cc.height / 2f - cc.radius * 0.9f + 0.3f;
        return Physics.SphereCast(transform.position + cc.center, cc.radius * 0.9f, Vector3.down,
            out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore);
    }

    // True when the Win screen is up
    static bool HasWon => GameManager.Instance != null && GameManager.Instance.state == GameManager.State.Win;

    // Called by LabCartPusher every frame the player is actually moving a cart
    public void NotifyPushing() => pushUntil = Time.time + 0.2f;

    void LateUpdate()
    {
        if (model == null) return;
        Vector3 v = cc.velocity;
        v.y = 0f;

        // After winning: turn to face the camera for the victory pose
        if (HasWon && hasVictory && Camera.main != null)
        {
            Vector3 toCam = Camera.main.transform.position - model.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.01f)
                facing = Quaternion.Slerp(facing, Quaternion.LookRotation(toCam.normalized), turnSpeed * Time.unscaledDeltaTime);
            model.rotation = facing;
            return;
        }

        if (v.sqrMagnitude > 0.04f)
            facing = Quaternion.Slerp(facing, Quaternion.LookRotation(v.normalized), turnSpeed * Time.deltaTime);
        model.rotation = facing;
    }
}
