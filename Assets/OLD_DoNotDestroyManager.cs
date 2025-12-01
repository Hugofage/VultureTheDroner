using System.Collections.Generic;
using UnityEngine;

public class OLD_DonotDestroyManager : MonoBehaviour
{
    [Tooltip("Drag any GameObjects you want to persist across scenes here.")]
    public List<GameObject> objectsToPersist = new List<GameObject>();

    private void Awake()
    {
        // Ensure this manager itself is not destroyed
        DontDestroyOnLoad(gameObject);

        // Apply DontDestroyOnLoad to all assigned objects
        foreach (GameObject obj in objectsToPersist)
        {
            if (obj != null)
            {
                DontDestroyOnLoad(obj);
            }
        }
    }
}
