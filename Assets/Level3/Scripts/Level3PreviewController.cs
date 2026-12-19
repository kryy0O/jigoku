using UnityEngine;

namespace Jigoku.Level3
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class Level3PreviewController : MonoBehaviour
    {
        public Transform eyes;
        public Level3Encounter encounter;
        public float speed = 5.5f;
        public float sprintSpeed = 7.5f;
        public float jumpHeight = 1.55f;
        public float sensitivity = 2f;

        CharacterController controller;
        PlayerHealth health;
        float yaw;
        float pitch = 15f;
        float cameraDistance = 5f;
        float verticalSpeed;
        bool ownsCamera;

        void Start()
        {
            ownsCamera = eyes.IsChildOf(transform);
            controller = GetComponent<CharacterController>();
            health = GetComponent<PlayerHealth>();
            health.onRespawned.AddListener(ResetMotion);
            ResetMotion();
            LockCursor();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) UnlockCursor();
            if (Input.GetMouseButtonDown(0)) LockCursor();
            if (encounter.Cleared || health.IsDead) return;

            if (!ownsCamera) yaw = eyes.eulerAngles.y;
            else if (Cursor.lockState == CursorLockMode.Locked)
            {
                yaw += Input.GetAxisRaw("Mouse X") * sensitivity;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, -20f, 60f);
            }

            const float gravity = 22f;
            // [JIGOKU] isGrounded flickers on the cobblestones -> also check just below the feet, and stick harder
            bool grounded = controller.isGrounded || (verticalSpeed <= 0f && Physics.SphereCast(
                transform.position + controller.center, controller.radius * 0.9f, Vector3.down, out RaycastHit groundHit,
                controller.height / 2f - controller.radius * 0.9f + 0.25f, ~0, QueryTriggerInteraction.Ignore));
            if (grounded)
                verticalSpeed = Input.GetButtonDown("Jump") ? Mathf.Sqrt(2f * gravity * jumpHeight) : -5f;
            verticalSpeed -= gravity * Time.deltaTime;

            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * input;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 15f * Time.deltaTime);
            float pace = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? sprintSpeed : speed;
            controller.Move((Vector3.ClampMagnitude(direction, 1f) * pace + Vector3.up * verticalSpeed) * Time.deltaTime);

            if (transform.position.y < encounter.transform.position.y - 9f) health.Kill();
        }

        void LateUpdate()
        {
            if (!ownsCamera) return;
            Vector3 pivot = transform.position + Vector3.up * 1.5f;
            Vector3 offset = Quaternion.Euler(pitch, yaw, 0f) * new Vector3(0f, 3f, -4f);
            Vector3 direction = offset.normalized;
            float clearance = offset.magnitude;
            if (Physics.SphereCast(pivot, .15f, direction, out var hit, clearance, ~0, QueryTriggerInteraction.Ignore))
                clearance = Mathf.Max(.05f, hit.distance - .05f);
            cameraDistance = Mathf.Min(clearance, Mathf.MoveTowards(cameraDistance, clearance, 10f * Time.deltaTime));
            eyes.SetPositionAndRotation(pivot + direction * cameraDistance, Quaternion.LookRotation(-direction));
        }


        void ResetMotion()
        {
            verticalSpeed = -1.5f;
            yaw = transform.eulerAngles.y;
            pitch = 15f;
            cameraDistance = 5f;
        }

        static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnDisable() => UnlockCursor();
    }
}

