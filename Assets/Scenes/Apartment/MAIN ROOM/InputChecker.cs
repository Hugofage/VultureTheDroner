using UnityEngine;
using TMPro; // IMPORTANT: Now using TextMeshPro
using UnityEngine.UI; // Still needed for Button

public class InputVerification : MonoBehaviour
{
    public TMP_InputField inputField;    // Updated to TMP_InputField
    public TextMeshProUGUI resultText;    // Also using TMP for result text
    public Button verifyButton;

    // Add your acceptable answers here
    public string[] validAnswers = { "1234", "ABCD", "5678" };

    private void Start()
    {
        if (verifyButton != null)
        {
            verifyButton.onClick.AddListener(CheckInput);
        }
    }

    private void CheckInput()
    {
        if (inputField == null || resultText == null)
        {
            Debug.LogWarning("InputField or ResultText is not assigned.");
            return;
        }

        string userInput = inputField.text.Trim(); // Remove extra spaces

        bool isCorrect = false;
        foreach (string answer in validAnswers)
        {
            if (userInput.Equals(answer, System.StringComparison.OrdinalIgnoreCase)) // Case insensitive match
            {
                isCorrect = true;
                break;
            }
        }

        if (isCorrect)
        {
            resultText.text = "✅ Correct!";
            Debug.Log("User entered a correct code!");
        }
        else
        {
            resultText.text = "❌ Incorrect, try again.";
            Debug.Log("User entered an incorrect code.");
        }
    }
}
