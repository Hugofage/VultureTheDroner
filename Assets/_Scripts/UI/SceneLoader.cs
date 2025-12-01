using UnityEngine;
using UnityEngine.SceneManagement;

namespace DRONER.UI
{
    public class SceneLoader : MonoBehaviour
    {
        [Header("Scene Settings")]
        [Tooltip("Name of the scene to load")]
        public string sceneName;
        
        [Tooltip("Optional fade transition duration")]
        public float fadeTime = 0.5f;
        
        [Tooltip("Optional loading screen object")]
        public GameObject loadingScreen;

        /// <summary>
        /// Changes the scene to the one specified in sceneName.
        /// Can be called from a button or a gameobject click.
        /// </summary>
        public void ChangeScene()
        {
            Debug.Log("Loading scene: " + sceneName);
            
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning("Scene name is not set in SceneLoader script.");
                return;
            }
            
            if (loadingScreen != null)
            {
                loadingScreen.SetActive(true);
            }
            
            // Load the scene
            SceneManager.LoadScene(sceneName);
        }

        /// <summary>
        /// Allows immediate scene loading through code
        /// </summary>
        /// <param name="sceneToLoad">Name of scene to load</param>
        public void LoadSceneImmediate(string sceneToLoad)
        {
            if (string.IsNullOrEmpty(sceneToLoad))
            {
                Debug.LogWarning("Invalid scene name provided.");
                return;
            }
            
            SceneManager.LoadScene(sceneToLoad);
        }

        // Optional: Allows clicking on a 3D object with a collider to change scenes
        private void OnMouseDown()
        {
            Debug.Log("GameObject clicked: " + gameObject.name);
            ChangeScene();
        }
    }
}
