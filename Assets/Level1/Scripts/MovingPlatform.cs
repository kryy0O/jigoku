using UnityEngine;

// A platform that moves back and forth (used for the side-moving platform and the elevator).
// The player standing on it is carried along.
// Needs: a kinematic Rigidbody, and a second Box Collider (Is Trigger) on top to detect the player.
[DefaultExecutionOrder(-100)]   // run before the player's movement
public class MovingPlatform : MonoBehaviour
{
    public Vector3 moveOffset = new Vector3(4f, 0f, 0f);  // how far it moves from the start position
    public float speed = 0.5f;                            // how fast it moves

    Vector3 startPos;
    CharacterController rider;   // the player currently standing on the platform

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        // Smooth back-and-forth movement between startPos and startPos + moveOffset
        float t = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(Time.time * speed, 1f));
        Vector3 newPos = startPos + moveOffset * t;
        Vector3 delta = newPos - transform.position;

        if (rider != null && rider.enabled)
        {
            if (delta.y > 0f)
            {
                // Going up: move the player first, then the platform (so it does not sink into the player)
                rider.Move(delta);
                MovePlatform(newPos);
            }
            else
            {
                // Going down or sideways: move the platform first, then the player
                MovePlatform(newPos);
                rider.Move(delta);
            }
            // Push the player down a little so it counts as "grounded" (needed for jumping)
            rider.Move(Vector3.down * 0.05f);
        }
        else
        {
            MovePlatform(newPos);
        }
    }

    void MovePlatform(Vector3 pos)
    {
        transform.position = pos;
        Physics.SyncTransforms();   // update the collider position immediately
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) rider = other.GetComponent<CharacterController>();
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) rider = null;
    }
}
