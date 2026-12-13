using UnityEngine;

public class KeyItem : MonoBehaviour
{
    [Header("Key Identification")]
    public string keyID = "RustKey";
    public string keyDisplayName = "Rust Key";   

    [Header("Hand Slot")]
    public Transform playerHandSlot;

    [Header("Prompt")]
    public string prompt = "Take key";           

    private bool playerIsClose = false;
    private bool isCollected = false;

    void Start()
    {
        // Reset key status for testing
        PlayerPrefs.SetInt(keyID, 0);
        PlayerPrefs.Save();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected) return;

        if (other.CompareTag("Player"))
        {
            playerIsClose = true;
            ShowPrompt();

            Debug.Log("Player is near the Key!");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerIsClose = false;
            HidePrompt();
        }
    }

    void Update()
    {
        if (playerIsClose && !isCollected && Input.GetKeyDown(KeyCode.E))
        {
            PickUpKey();
        }
    }

    void PickUpKey()
    {
        isCollected = true;

        // Save key status
        PlayerPrefs.SetInt(keyID, 1);
        PlayerPrefs.Save();

        HidePrompt();

        // Short pickup message in the shared hint text
        if (GameManager.Instance != null)
            GameManager.Instance.ShowHint("Picked up " + keyDisplayName, 2.5f);

        Debug.Log("Key collected successfully!");

        if (playerHandSlot != null)
        {
            Collider col = GetComponent<Collider>();

            if (col != null)
            {
                col.enabled = false;
            }

            transform.SetParent(playerHandSlot);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * 0.5f;
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    // Helpers that talk to the shared UI
    void ShowPrompt()
    {
        if (GameManager.Instance != null) GameManager.Instance.SetPrompt("[E] " + prompt);
    }

    void HidePrompt()
    {
        if (GameManager.Instance != null) GameManager.Instance.SetPrompt("");
    }
}