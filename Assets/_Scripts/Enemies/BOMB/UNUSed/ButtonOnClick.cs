using UnityEngine;

public class ButtonOnClick : MonoBehaviour
{
    public GameObject canvasToShow;

    private void OnMouseDown()
    {
        if (canvasToShow != null)
        {
            canvasToShow.SetActive(true);
        }
        else
        {
            Debug.LogWarning("Canvas to show is not assigned!");
        }
    }
}
