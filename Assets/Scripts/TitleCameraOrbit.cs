using UnityEngine;

// During the Title screen, the camera slowly circles the player's start position
// When the game starts, the RobloxWallCamera takes over again
public class TitleCameraOrbit : MonoBehaviour
{
    public Transform target;

    public float radius = 9f;
    public float height = 4f;
    public float lookHeight = 1.5f;
    public float degreesPerSecond = 8f;
    
    public Behaviour followScript;

    float angle;
    bool orbiting;

    void Awake()
    {
        if (followScript == null) followScript = GetComponent<RobloxWallCamera>();
    }

    void LateUpdate()
    {
        var gm = GameManager.Instance;
        bool title = gm != null && gm.state == GameManager.State.Title;

        if (title && target == null)
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }
        bool canOrbit = title && target != null;

        if (canOrbit != orbiting)
        {
            orbiting = canOrbit;
            if (followScript != null) followScript.enabled = !orbiting; // Roblox camera is off while orbiting
            if (orbiting)
            {
                // Start from wherever the camera currently is, so there is no jump.
                Vector3 offset = transform.position - target.position;
                angle = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
            }
        }
        if (!orbiting) return;

        angle += degreesPerSecond * Time.unscaledDeltaTime;
        Quaternion around = Quaternion.Euler(0f, angle, 0f);
        Vector3 pos = target.position + around * new Vector3(0f, height, radius);
        transform.position = pos;
        transform.LookAt(target.position + Vector3.up * lookHeight);
    }
}
