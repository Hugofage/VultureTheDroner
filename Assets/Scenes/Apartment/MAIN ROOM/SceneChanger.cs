using UnityEngine;
using UnityEngine.SceneManagement;

namespace DRONER.Managers
{
    public class SceneChanger : MonoBehaviour
    {
        [SerializeField] private string sceneName; // set in Inspector

        [Header("Options")]
        [Tooltip("If true, call EncryptionBank.TemporalSaveNow() before switching scenes.")]
        [SerializeField] private bool callTemporalSave = true;

        public void ChangeScene()
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning("[SceneChanger] No scene name set!");
                return;
            }

            // Ensure temporal save is flushed before we switch scenes
            if (callTemporalSave)
                EncryptionBank.TemporalSaveNow();

            // Try the loading screen first; fall back to direct load if needed
            try
            {
                LoadingScreen.Load(sceneName);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SceneChanger] LoadingScreen.Load failed ({ex.Message}). Falling back to SceneManager.LoadScene.");
                SceneManager.LoadScene(sceneName);
            }
        }
    }
}
