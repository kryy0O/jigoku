using UnityEngine;

// Makes a light flicker like a real fire (used for the torches).
public class LightFlicker : MonoBehaviour
{
    public float baseIntensity = 2f;  // average brightness
    public float amount = 0.6f;       // how much it flickers
    public float speed = 8f;          // flicker speed

    Light lt;
    float seed;

    void Start()
    {
        lt = GetComponent<Light>();
        seed = Random.value * 100f;   // so each torch flickers differently
    }

    void Update()
    {
        lt.intensity = baseIntensity + (Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f) * 2f * amount;
    }
}
