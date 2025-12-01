using UnityEngine;
using UnityEngine.UI;

public class PopupManager : MonoBehaviour
{
    public GameObject mainCanvas; // Reference to the main canvas
    public GameObject popupCanvas; // Reference to the popup canvas
    public GameObject newCanvas; // Reference to the new canvas to load

    public Button mainButton; // Reference to the main button
    public Button yesButton; // Reference to the Yes button
    public Button noButton; // Reference to the No button

    void Start()
    {
        // Add listeners to the buttons
        mainButton.onClick.AddListener(ShowPopup);
        yesButton.onClick.AddListener(OnYesClicked);
        noButton.onClick.AddListener(OnNoClicked);

        // Ensure the popup and new canvas are inactive at the start
        popupCanvas.SetActive(false);
        newCanvas.SetActive(false);
    }

    void ShowPopup()
    {
        // Show the popup and deactivate the main canvas
        popupCanvas.SetActive(true);
        mainCanvas.SetActive(false);
    }

    void OnYesClicked()
    {
        // Logic for when Yes is clicked
        Debug.Log("Yes clicked! Loading new canvas...");

        // Deactivate the popup and activate the new canvas
        popupCanvas.SetActive(false);
        newCanvas.SetActive(true);
    }

    void OnNoClicked()
    {
        // Logic for when No is clicked
        Debug.Log("No clicked! Closing popup...");

        // Just close the popup and reactivate the main canvas
        popupCanvas.SetActive(false);
        mainCanvas.SetActive(true);
    }
}