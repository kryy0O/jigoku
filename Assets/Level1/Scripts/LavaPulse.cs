using UnityEngine;

public class LavaPulse : MonoBehaviour
{
    public Color lavaColor = new Color(1f, 0.27f, 0f);
    public float minIntensity = 0.8f;
    public float maxIntensity = 2f;
    public float speed = 1.5f;

    Material mat;

    void Start()
    {
        mat = GetComponent<Renderer>().material;
        mat.EnableKeyword("_EMISSION");
    }

    void Update()
    {
        float t = (Mathf.Sin(Time.time * speed) + 1f) / 2f;
        mat.SetColor("_EmissionColor", lavaColor * Mathf.Lerp(minIntensity, maxIntensity, t));
    }
}