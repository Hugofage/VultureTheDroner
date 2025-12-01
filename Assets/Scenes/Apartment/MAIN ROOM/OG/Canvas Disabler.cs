using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CanvasDisabler : MonoBehaviour
{
    [Header("References")]
    public GameObject targetCanvas; // The canvas to disable
    public Button disableButton; // The button that triggers the action
    public CameraMoveToCoordinates cameraMover; // Reference to your CameraMoveToCoordinates script

    void Start()
    {
        if (disableButton != null)
            disableButton.onClick.AddListener(OnButtonClick);
    }

    void OnButtonClick()
    {
        if (cameraMover != null)
        {
            StartCoroutine(MoveCameraAndDisableCanvas());
        }
        else
        {
            // Fallback: just disable canvas if no cameraMover assigned
            if (targetCanvas != null)
                targetCanvas.SetActive(false);
        }
    }

    private IEnumerator MoveCameraAndDisableCanvas()
    {
        // Start camera movement
        cameraMover.StartMovement();

        // Wait until camera finishes moving
        while (cameraMover.IsMoving)
        {
            yield return null;
        }

        // Disable the canvas after camera movement
        if (targetCanvas != null)
            targetCanvas.SetActive(false);

        // Optional: re-enable grid movement explicitly (already done in CameraMoveToCoordinates)
        cameraMover.ReEnableGridMovement();
    }
}
