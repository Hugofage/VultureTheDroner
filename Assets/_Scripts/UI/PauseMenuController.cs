using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace DRONER.UI
{
    /// <summary>
    /// Handles the pause menu functionality
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [Header("UI Panels")]
        [SerializeField] private GameObject pauseMenuPanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("UI Elements")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;

        private bool isPaused = false;

        private void Start()
        {
            // Initially hide pause menu
            if (pauseMenuPanel != null)
                pauseMenuPanel.SetActive(false);

            if (settingsPanel != null)
                settingsPanel.SetActive(false);

            // Set up button listeners
            if (resumeButton != null)
                resumeButton.onClick.AddListener(ResumeGame);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(ShowSettings);

            if (mainMenuButton != null)
                mainMenuButton.onClick.AddListener(ReturnToMainMenu);

            if (quitButton != null)
                quitButton.onClick.AddListener(QuitGame);
        }

        private void Update()
        {
            // Toggle pause menu with Escape key
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }
        }

        /// <summary>
        /// Toggles the pause state of the game
        /// </summary>
        public void TogglePause()
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        /// <summary>
        /// Pauses the game and shows the pause menu
        /// </summary>
        public void PauseGame()
        {
            Time.timeScale = 0f;
            isPaused = true;

            if (pauseMenuPanel != null)
                pauseMenuPanel.SetActive(true);

            if (settingsPanel != null)
                settingsPanel.SetActive(false);
        }

        /// <summary>
        /// Resumes the game and hides the pause menu
        /// </summary>
        public void ResumeGame()
        {
            Time.timeScale = 1f;
            isPaused = false;

            if (pauseMenuPanel != null)
                pauseMenuPanel.SetActive(false);

            if (settingsPanel != null)
                settingsPanel.SetActive(false);
        }

        /// <summary>
        /// Shows the settings panel
        /// </summary>
        public void ShowSettings()
        {
            if (settingsPanel != null)
                settingsPanel.SetActive(true);

            if (pauseMenuPanel != null)
                pauseMenuPanel.SetActive(false);
        }

        /// <summary>
        /// Returns to the main menu scene
        /// </summary>
        public void ReturnToMainMenu()
        {
            // Resume time scale
            Time.timeScale = 1f;

            // Save game before exiting
            if (DRONER.Managers.SaveManager.Instance != null)
            {
                DRONER.Managers.SaveManager.Instance.SaveGame();
            }

            // 🔇 Stop ALL currently playing audio (scene + DontDestroyOnLoad, active or inactive)
            StopAllAudioClips();

            // Load main menu scene
            SceneManager.LoadScene("MainMenu");
        }

        /// <summary>
        /// Quits the game
        /// </summary>
        public void QuitGame()
        {
            // Save game before quitting
            if (DRONER.Managers.SaveManager.Instance != null)
            {
                DRONER.Managers.SaveManager.Instance.SaveGame();
            }

            // 🔇 Stop ALL currently playing audio before quitting
            StopAllAudioClips();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
        }

        /// <summary>
        /// Stops every playing AudioSource in all loaded scenes,
        /// including objects in DontDestroyOnLoad (e.g., persistent radio).
        /// Also forces loop=false to prevent immediate re-loop triggers.
        /// </summary>
        private static void StopAllAudioClips()
        {
            // Try to stop via AudioManager first (if you later add a dedicated API)
            // DRONER.Managers.AudioManager.Instance?.StopAllAudio(includingRadio: true);

            var sources = Object.FindObjectsOfType<AudioSource>(includeInactive: true);
            foreach (var src in sources)
            {
                if (src == null) continue;
                // Ensure nothing keeps looping
                src.loop = false;
                if (src.isPlaying) src.Stop();
            }
        }
    }
}
