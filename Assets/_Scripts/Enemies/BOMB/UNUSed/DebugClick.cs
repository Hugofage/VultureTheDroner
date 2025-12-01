using UnityEngine;

public class DebugClick : MonoBehaviour
{
    private void OnMouseDown()
    {
        Debug.Log($"Clicked on object: {gameObject.name}");
    }

    private void OnMouseEnter()
    {
        Debug.Log($"Mouse entered: {gameObject.name}");
    }

    private void OnMouseExit()
    {
        Debug.Log($"Mouse exited: {gameObject.name}");
    }
}
