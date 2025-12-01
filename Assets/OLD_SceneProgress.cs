using UnityEngine;
using UnityEngine.SceneManagement;

public class OLD_SceneProgress : MonoBehaviour
{
    [Header("Scene Settings")]
    [Tooltip("Name of the scene to load")]
    public string sceneName;

    /// <summary>
    /// Changes the scene to the one specified in sceneName.
    /// Can be called from a button or a gameobject click.
    /// </summary>
    public void ChangeScene()
    {
        Debug.Log("ChangeScene() function called."); // ✅ Debug log for button press

        if (!string.IsNullOrEmpty(sceneName))
        {
            Debug.Log("Loading scene: " + sceneName);
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.LogWarning("Scene name is not set in SceneProgress script.");
        }
    }

    // Optional: Allows clicking on a 3D object with a collider to change the scene
    private void OnMouseDown()
    {
        Debug.Log("GameObject clicked: " + gameObject.name); // ✅ Debug log for object click
        ChangeScene();
    }
}
