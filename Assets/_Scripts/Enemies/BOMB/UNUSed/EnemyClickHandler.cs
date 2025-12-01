using UnityEngine;

public class EnemyClickHandler : MonoBehaviour
{
    public MonoBehaviour clickActionScript; // Drag a script here (like EnableCanvasOnClick)

    private void OnMouseDown()
    {
        if (clickActionScript != null && clickActionScript is IClickableAction action)
        {
            action.OnClicked();
        }
        else
        {
            Debug.LogWarning("No valid click action assigned!");
        }
    }
}
