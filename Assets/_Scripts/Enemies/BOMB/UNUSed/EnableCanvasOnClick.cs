using UnityEngine;

public class EnableCanvasOnClick : MonoBehaviour, IClickableAction
{
    public GameObject canvasObjectToEnable; // <-- drag the Canvas GameObject here

    public void OnClicked()
    {
        if (canvasObjectToEnable != null)
        {
            canvasObjectToEnable.SetActive(true);

            // Bring the canvas to the front (optional but safe)
            Canvas canvasComponent = canvasObjectToEnable.GetComponent<Canvas>();
            if (canvasComponent != null)
            {
                canvasComponent.sortingOrder = 100;
            }
        }
        else
        {
            Debug.LogWarning("No Canvas GameObject assigned!");
        }
    }
}
