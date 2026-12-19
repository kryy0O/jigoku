using UnityEngine;

// Gentle flicker for the lava light.
public class LightPulse : MonoBehaviour
{
    Light l; float b, s;
    void Start() { l = GetComponent<Light>(); b = l.intensity; s = Random.value * 10f; }
    void Update() { l.intensity = b * (0.8f + 0.35f * Mathf.PerlinNoise(s, Time.time * 1.7f)); }
}
