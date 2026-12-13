using UnityEngine;
using System.Collections;

// A platform that shakes and falls after the player steps on it, then comes back.
// Needs: a kinematic Rigidbody, and a second Box Collider (Is Trigger) on top to detect the player.
public class FallingPlatform : MonoBehaviour
{
    public float delay = 1.5f;          // time from stepping on it until it falls
    public float fallSpeed = 8f;        // falling speed
    public float resetTime = 3f;        // time until it returns to its original position
    public float shakeAmount = 0.05f;   // how much it shakes before falling

    Vector3 startPos;
    bool triggered;

    void Start()
    {
        startPos = transform.position;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!triggered && other.CompareTag("Player"))
        {
            Debug.Log("Stepped on " + name);
            StartCoroutine(FallRoutine());
        }
    }

    IEnumerator FallRoutine()
    {
        triggered = true;

        // 1. Shake
        float t = 0f;
        while (t < delay)
        {
            transform.position = startPos + new Vector3(
                Random.Range(-shakeAmount, shakeAmount), 0f,
                Random.Range(-shakeAmount, shakeAmount));
            t += Time.deltaTime;
            yield return null;
        }

        // 2. Fall
        float fallTime = 0f;
        while (fallTime < resetTime)
        {
            transform.position += Vector3.down * fallSpeed * Time.deltaTime;
            fallTime += Time.deltaTime;
            yield return null;
        }

        // 3. Return to the original position
        transform.position = startPos;
        triggered = false;
    }
}
