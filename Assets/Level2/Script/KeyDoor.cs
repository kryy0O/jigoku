using UnityEngine;
using System.Collections;

public class KeyDoor : MonoBehaviour
{
    [Header("Key Settings")]
    public string requiredKeyID = "RustKey";
    public GameObject doorVisual;
    public Material unlockedMaterial;

    [Header("Locked Message")]
    public string lockedMessage = "The door is locked. Find the key!";   // shown in the shared hint text

    private bool isOpened = false;

    private void OnTriggerEnter(Collider other)
    {
        if (isOpened) return;

        if (other.CompareTag("Player"))
        {
            int hasKey = PlayerPrefs.GetInt(requiredKeyID, 0);

            if (hasKey == 1)
            {
                Debug.Log("Key matched! Opening door.");

                isOpened = true;

                if (GameManager.Instance != null) GameManager.Instance.ClearHint();

                // [SOUND] door unlock / slide
                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlayAt(SoundManager.Instance.doorUnlock, transform.position);
                BurstFX.Dust(transform.position); // [SOUND] dust cloud

                StartCoroutine(OpenDoorRoutine());
            }
            else
            {
                Debug.Log("Door locked! Showing prompt.");

                // stays up until the player walks away.
                if (GameManager.Instance != null) GameManager.Instance.ShowHint(lockedMessage, 999f);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (isOpened) return;

        if (other.CompareTag("Player"))
        {
            if (GameManager.Instance != null) GameManager.Instance.ClearHint();
        }
    }

    private IEnumerator OpenDoorRoutine()
    {
        Collider col = GetComponent<Collider>();

        if (col != null)
        {
            col.enabled = false;
        }

        MeshRenderer renderer = doorVisual != null
            ? doorVisual.GetComponent<MeshRenderer>()
            : GetComponent<MeshRenderer>();

        if (renderer != null && unlockedMaterial != null)
        {
            renderer.material = unlockedMaterial;
        }

        float timer = 0f;

        Vector3 startPos = transform.position;
        Vector3 targetPos = startPos - new Vector3(0f, 3f, 0f);

        while (timer < 1f)
        {
            transform.position = Vector3.Lerp(
                startPos,
                targetPos,
                timer
            );

            timer += Time.deltaTime * 2.5f;

            yield return null;
        }

        transform.position = targetPos;

        gameObject.SetActive(false);
    }
}