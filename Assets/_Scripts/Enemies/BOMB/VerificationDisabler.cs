using UnityEngine;
using UnityEngine.UI;
using System.Collections; // For IEnumerator

public class VerificationDisabler : MonoBehaviour
{
    public GameObject targetCanvas;  // Reference to the canvas you want to disable
    public RawImage currentRawImage; // Reference to the current RawImage you want to replace
    public RawImage newRawImage;    // The new RawImage that will replace the current one

    void Start()
    {
        // Optional: You can check if everything is assigned properly
        if (targetCanvas == null)
        {
            Debug.LogError("Target Canvas is not assigned!");
        }

        if (currentRawImage == null)
        {
            Debug.LogError("Current RawImage is not assigned!");
        }

        if (newRawImage == null)
        {
            Debug.LogError("New RawImage is not assigned!");
        }
    }

    public void ChangeRawImageAndDisableCanvas()
    {
        if (targetCanvas != null && currentRawImage != null && newRawImage != null)
        {
            // Replace the current RawImage with the new one
            currentRawImage.enabled = false; // Disable the current RawImage
            newRawImage.enabled = true;      // Enable the new RawImage

            Debug.Log("Raw Image has been switched.");

            // Log the switch for confirmation
            Debug.Log("Switched to new RawImage: " + newRawImage.name);

            // Start the delay to disable the canvas
            StartCoroutine(DelayAndDisableCanvas());
        }
        else
        {
            Debug.LogError("Missing references! Ensure Canvas, Current RawImage, and New RawImage are assigned.");
        }
    }

    // Delay function to wait for 1 second before disabling the canvas
    private IEnumerator DelayAndDisableCanvas()
    {
        yield return new WaitForSeconds(1f); // Wait for 1 second
        targetCanvas.SetActive(false); // Disable the canvas
        Debug.Log("Target canvas has been disabled after 1 second.");
    }
}
