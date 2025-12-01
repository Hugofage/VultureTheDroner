using UnityEngine;
using UnityEngine.UI;

public class ShowCanvasOnClick : MonoBehaviour
{
    // Reference to the Canvas you want to show
    public Canvas canvasToShow;

    // This method will be called when the button is clicked
    public void OnButtonClick()
    {
        if (canvasToShow != null)
        {
            // Activate the canvas
            canvasToShow.gameObject.SetActive(true);

            // Bring the canvas to the top of the hierarchy
            canvasToShow.transform.SetAsLastSibling();
        }
        else
        {
            Debug.LogWarning("Canvas to show is not assigned!");
        }
    }
}