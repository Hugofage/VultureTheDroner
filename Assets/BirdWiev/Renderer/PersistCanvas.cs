using UnityEngine;

[DisallowMultipleComponent]
public class PersistCanvas : MonoBehaviour
{
    private static PersistCanvas _instance;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            // a duplicate exists in the new scene—remove it
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
