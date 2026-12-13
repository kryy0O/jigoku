using UnityEngine;

// Makes the control panel float up and down gently.
public class FloatBob : MonoBehaviour
{
    public float amplitude = 0.08f;
    public float speed = 1.2f;

    Vector3 start;

    void Start() => start = transform.localPosition;

    void Update()
    {
        transform.localPosition = start + Vector3.up * (Mathf.Sin(Time.time * speed) * amplitude);
    }
}
