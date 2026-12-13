using UnityEngine;

// Creates a hanging chain when the game starts, and makes it sway slowly.
// The chain only appears in Play mode.
public class HangingChain : MonoBehaviour
{
    public int links = 50;            // number of links (length of the chain)
    public float spacing = 0.35f;     // distance between links
    public Material linkMaterial;     // chain material
    public float swayAngle = 3f;      // sway angle
    public float swaySpeed = 0.7f;    // sway speed

    float seed;

    void Start()
    {
        seed = Random.value * 10f;
        for (int i = 0; i < links; i++)
        {
            GameObject link = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(link.GetComponent<Collider>());   // decoration only, no collision
            link.name = "Link_" + i;
            link.transform.SetParent(transform, false);
            link.transform.localPosition = new Vector3(0f, -i * spacing, 0f);
            link.transform.localRotation = Quaternion.Euler(0f, (i % 2) * 90f, 0f);  // rotate every other link 90 degrees
            link.transform.localScale = new Vector3(0.12f, 0.45f, 0.04f);
            if (linkMaterial != null) link.GetComponent<Renderer>().sharedMaterial = linkMaterial;
        }
    }

    void Update()
    {
        // Sway slowly
        float a = Mathf.Sin(Time.time * swaySpeed + seed) * swayAngle;
        transform.localRotation = Quaternion.Euler(a, 0f, a * 0.5f);
    }
}
