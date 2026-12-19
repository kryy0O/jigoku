using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class MathDoor : MonoBehaviour
{
    [Header("UI Quiz (TextMeshPro)")]
    public GameObject quizPanel;
    public TextMeshProUGUI questionText;
    public TMP_InputField answerInput;
    public Button submitButton;

    [Header("Visual & Movement")]
    public GameObject doorVisual;
    public Material crackedMaterial;

    private int correctAnswer;
    private bool isOpened = false;
    private MeshRenderer doorRenderer;

    void Start()
    {
        if (quizPanel != null)
            quizPanel.SetActive(false);

        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(CheckAnswer);
        }

        if (doorVisual != null)
            doorRenderer = doorVisual.GetComponent<MeshRenderer>();
    }

    void Update()
    {
        if (quizPanel != null && quizPanel.activeSelf && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            CheckAnswer();
        }
    }

    void GenerateNewQuestion()
    {
        // Randomly select an operator: 0 = +, 1 = -, 2 = *, 3 = /
        int operatorType = Random.Range(0, 4);
        int num1 = 0, num2 = 0;

        switch (operatorType)
        {
            case 0: // Addition (+): numbers 1 to 20
                num1 = Random.Range(1, 21);
                num2 = Random.Range(1, 21);
                correctAnswer = num1 + num2;
                questionText.text = $"Solve to open the door!\n{num1} + {num2} = ?";
                break;

            case 1: // Subtraction (-): ensure positive result
                num1 = Random.Range(5, 25);
                num2 = Random.Range(1, num1);
                correctAnswer = num1 - num2;
                questionText.text = $"Solve to open the door!\n{num1} - {num2} = ?";
                break;

            case 2: // Multiplication (*): smaller numbers 1 to 10
                num1 = Random.Range(1, 11);
                num2 = Random.Range(1, 11);
                correctAnswer = num1 * num2;
                questionText.text = $"Solve to open the door!\n{num1} × {num2} = ?";
                break;

            case 3: // Division (/): clean division with no remainders
                num2 = Random.Range(1, 10);
                int multiplier = Random.Range(1, 10);
                num1 = num2 * multiplier; // Guarantees num1 is cleanly divisible by num2
                correctAnswer = multiplier;
                questionText.text = $"Solve to open the door!\n{num1} ÷ {num2} = ?";
                break;
        }

        if (answerInput != null)
        {
            answerInput.text = "";
            answerInput.ActivateInputField();
        }

        // Hidden from the player console to prevent cheating
    }

    public void CheckAnswer()
    {
        if (isOpened) return;

        int playerAnswer;

        if (answerInput != null && int.TryParse(answerInput.text.Trim(), out playerAnswer))
        {
            if (playerAnswer == correctAnswer)
            {
                Debug.Log("Correct answer! Door is falling down...");
                isOpened = true;

                if (quizPanel != null)
                    quizPanel.SetActive(false);

                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;

                // [SOUND] correct answer + door sliding down
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayQuizCorrect();
                    SoundManager.Instance.PlayAt(SoundManager.Instance.doorUnlock, transform.position);
                }
                BurstFX.Dust(transform.position); // [SOUND] dust cloud

                StartCoroutine(DoorFallDownSequence());
            }
            else
            {
                Debug.Log("Wrong answer, try again!");
                // [SOUND] wrong answer
                if (SoundManager.Instance != null) SoundManager.Instance.PlayQuizWrong();
                answerInput.text = "";
                answerInput.ActivateInputField();
            }
        }
        else
        {
            Debug.Log("Input is empty or not a valid number!");
        }
    }

    private IEnumerator DoorFallDownSequence()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (doorRenderer != null && crackedMaterial != null)
        {
            doorRenderer.material = crackedMaterial;
        }

        yield return new WaitForSeconds(0.4f);

        float timer = 0f;
        Vector3 startPos = transform.position;
        Vector3 targetPos = startPos - new Vector3(0f, 3f, 0f);

        while (timer < 1f)
        {
            transform.position = Vector3.Lerp(startPos, targetPos, timer);
            timer += Time.deltaTime * 2.5f;
            yield return null;
        }

        gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isOpened) return;

        if (other.CompareTag("Player"))
        {
            GenerateNewQuestion();

            if (quizPanel != null)
                quizPanel.SetActive(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (isOpened) return;

        if (other.CompareTag("Player"))
        {
            if (quizPanel != null)
                quizPanel.SetActive(false);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}