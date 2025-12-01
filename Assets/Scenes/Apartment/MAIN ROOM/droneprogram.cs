using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;   // <-- needed for ScriptableRendererFeature

namespace DRONER.Managers
{
    /// <summary>
    /// Scene changer that optionally requires DRONESTATUS to be true.
    /// Enables a blackout canvas BEFORE turning off the CRT effect to avoid visible raw frames,
    /// then proceeds with save + scene change.
    /// </summary>
    public class DroneProgram : MonoBehaviour
    {
        [SerializeField] private string sceneName; // set in Inspector

        [Header("Options")]
        [Tooltip("If true, call EncryptionBank.TemporalSaveNow() before switching scenes.")]
        [SerializeField] private bool callTemporalSave = true;

        [Header("Drone Status Gate")]
        [Tooltip("If enabled, scene change is allowed only when TimeManager.Instance.DRONESTATUS is true.")]
        [SerializeField] private bool requireDroneStatusPositive = true;

        [Header("Render Effect")]
        [Tooltip("Assign the CRT renderer feature here to disable it before leaving the scene.")]
        [SerializeField] public ScriptableRendererFeature crtFeature;  // ← MADE PUBLIC

        [Header("Blackout Overlay")]
        [Tooltip("Full-screen dark Canvas to enable before disabling CRT (e.g., a Canvas with a full-screen black Image).")]
        [SerializeField] private Canvas blackoutCanvas;

        [Tooltip("Wait one EndOfFrame after enabling the blackout so it's guaranteed to be on-screen before disabling CRT.")]
        [SerializeField] private bool waitEndOfFrameBeforeDisablingCRT = true;


        /// <summary>Returns true if we are allowed to change scene under current conditions.</summary>
        public bool CanChangeScene()
        {
            if (!requireDroneStatusPositive) return true;

            var tm = TimeManager.Instance;
            if (tm == null)
            {
                Debug.LogWarning("[DroneProgram] TimeManager.Instance not found; blocking scene change because 'requireDroneStatusPositive' is enabled.");
                return false;
            }

            if (!tm.DRONESTATUS)
            {
                Debug.Log("[DroneProgram] Scene change blocked: DRONESTATUS is false.");
                return false;
            }

            return true;
        }

        public void ChangeScene()
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning("[DroneProgram] No scene name set!");
                return;
            }

            // Gate on drone status if required
            if (!CanChangeScene()) return;

            // Run the blackout + switch sequence as a coroutine to guarantee draw order.
            StartCoroutine(DoBlackoutThenSwitch());
        }

        private IEnumerator DoBlackoutThenSwitch()
        {
            // 1) Enable blackout canvas (covers the screen so disabling CRT isn't visible)
            if (blackoutCanvas != null)
            {
                // Ensure the GameObject is active and Canvas is enabled
                if (!blackoutCanvas.gameObject.activeSelf) blackoutCanvas.gameObject.SetActive(true);
                if (!blackoutCanvas.enabled) blackoutCanvas.enabled = true;
            }
            else
            {
                Debug.LogWarning("[DroneProgram] No blackoutCanvas assigned. Proceeding without blackout overlay.");
            }

            // 2) Optionally wait for end of frame so the blackout is definitely presented before we flip the effect
            if (waitEndOfFrameBeforeDisablingCRT)
                yield return new WaitForEndOfFrame();

            // 3) Disable CRT after blackout is shown
            if (crtFeature != null)
            {
                crtFeature.SetActive(false);
                Debug.Log("[DroneProgram] CRT effect disabled after enabling blackout.");
            }

            // 4) Ensure temporal save is flushed before we switch scenes
            if (callTemporalSave)
                EncryptionBank.TemporalSaveNow();

            // 5) Try the loading screen first; fall back to direct load if needed
            try
            {
                LoadingScreen.Load(sceneName);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[DroneProgram] LoadingScreen.Load failed ({ex.Message}). Falling back to SceneManager.LoadScene.");
                SceneManager.LoadScene(sceneName);
            }
        }
    }
}
