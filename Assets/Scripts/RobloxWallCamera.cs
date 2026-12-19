using UnityEngine;

// Third-person camera with free mouse rotation (Roblox-style)
// Additional first-person view. Use "V" key to change view
public class RobloxWallCamera : MonoBehaviour
{
    public Transform player;                   
    public Vector3 offset = new Vector3(0f, 2f, -4f); // Third-person camera offset from the player
    public float mouseSensitivity = 3f;        // Mouse rotation speed
    public float smoothTime = 0.12f;           // Camera movement smoothness (third person)
    public float pitchLimitsMin = -20f;        // Lower look-down limit (third person)
    public float pitchLimitsMax = 60f;         // Upper look-up limit (third person)

    [Header("First person")]
    public KeyCode toggleKey = KeyCode.V;      // "V" = Switch between back camera and first person
    public float eyeHeight = 1.6f;             // Camera height above the player's position in first person
    public float firstPersonPitchMin = -80f;   // Look-down limit (first person)
    public float firstPersonPitchMax = 80f;    // Look-up limit (first person)
    
    public Transform playerModel;

    private float yaw = 0f;    // Horizontal rotation angle (left-right)
    private float pitch = 15f;   // Vertical rotation angle (up-down)
    private Vector3 velocity;

    private bool firstPerson;
    private Renderer[] modelRenderers;

    void Start()
    {
        if (player == null && transform.parent != null)
        {
            player = transform.parent; // Assign parent if player is unassigned
        }

        // Collect the player's renderers now (to hide them in first person)
        Transform root = playerModel != null ? playerModel : player;
        if (root != null) modelRenderers = root.GetComponentsInChildren<Renderer>(true);

        // Unparent so the camera can move freely outside the player hierarchy
        if (transform.parent != null)
        {
            transform.SetParent(null);
        }

        // Lock cursor to the center of the screen
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // Toggle view (ignored while menus pause the game)
        if (Time.timeScale > 0f && Input.GetKeyDown(toggleKey))
        {
            firstPerson = !firstPerson;
            SetModelVisible(!firstPerson);
            velocity = Vector3.zero;
        }
    }

    void LateUpdate()
    {
        if (player == null) return;

        // Free rotation
        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;

        if (firstPerson)
        {
            pitch = Mathf.Clamp(pitch, firstPersonPitchMin, firstPersonPitchMax);

            // Camera at the player's eyes
            transform.position = player.position + Vector3.up * eyeHeight;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            return;
        }

        pitch = Mathf.Clamp(pitch, pitchLimitsMin, pitchLimitsMax);

        // Rotation based on mouse input
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);

        // Pivot point above the player's position
        Vector3 pivot = player.position + Vector3.up * 1.5f;

        // Camera position behind the player
        Vector3 desired = pivot + rotation * offset;
        Vector3 dir = desired - pivot;
        float dist = dir.magnitude;

        // Collision check to prevent clipping through walls
        float nearest = dist;
        RaycastHit[] hits = Physics.RaycastAll(pivot, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (!h.collider.transform.IsChildOf(player) && h.distance < nearest)
            {
                nearest = h.distance;
            }
        }

        // Adjust camera position forward if an obstacle is detected between camera and player
        Vector3 target = desired;
        if (nearest < dist)
        {
            target = pivot + dir / dist * Mathf.Max(0.7f, nearest - 0.2f);   // [JIGOKU] don't go inside the head
        }

        // Move camera to the target position
        transform.position = Vector3.SmoothDamp(transform.position, target, ref velocity, smoothTime);

        // Make the camera look at the player's pivot point
        transform.LookAt(pivot);
    }

    void SetModelVisible(bool visible)
    {
        if (modelRenderers == null) return;
        foreach (Renderer r in modelRenderers)
            if (r != null) r.enabled = visible;
    }
}