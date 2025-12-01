using UnityEngine;

public class CanvasToggleAction : MonoBehaviour
{
    [Header("Target Object to Enable/Disable")]
    public GameObject targetObject;

    public void EnableTarget()
    {
        if (targetObject != null)
            targetObject.SetActive(true);
    }

    public void DisableTarget()
    {
        if (targetObject != null)
            targetObject.SetActive(false);
    }
}
