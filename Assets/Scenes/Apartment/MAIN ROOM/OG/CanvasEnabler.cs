using UnityEngine;

public class CanvasEnabler : MonoBehaviour
{
    public GameObject targetCanvas; // Reference to the canvas you want to enable

    // This method can be called from the OnClick event of the buttons
    public void EnableCanvas()
    {
        if (targetCanvas != null)
        {
            targetCanvas.SetActive(true);
            Debug.Log("Target canvas has been enabled.");
        }
    }
}