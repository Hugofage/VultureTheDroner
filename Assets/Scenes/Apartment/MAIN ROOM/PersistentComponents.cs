using UnityEngine;

public class PersistentComponents : MonoBehaviour
{
    [Tooltip("Drag scripts/GameObjects here to prevent them from being destroyed on scene load.")]
    public MonoBehaviour[] scriptsToPersist;

    private static bool isCreated = false; // Singleton flag

    void Awake()
    {
        if (isCreated)
        {
            Destroy(gameObject); // Kill duplicates
            return;
        }

        isCreated = true;
        DontDestroyOnLoad(gameObject); // Persist this manager

        foreach (var script in scriptsToPersist)
        {
            if (script != null)
                DontDestroyOnLoad(script.gameObject);
        }
    }
}
