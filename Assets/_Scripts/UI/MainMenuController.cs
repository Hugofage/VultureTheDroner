using UnityEngine;
using UnityEngine.SceneManagement;
using DRONER.Managers;

namespace DRONER.UI
{
    /// <summary>
    /// Single-slot main menu:
    /// - New Game: FULL RESET of gameplay (PlayerPrefs.DeleteAll), but keeps audio settings.
    /// - Continue: loads the last scene via LoadingScreen (usually TimeManager's dailyStartScene).
    /// - Settings: stores audio prefs in PlayerPrefs.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene References")]
        [Tooltip("The first scene to load when starting a new game")]
        [SerializeField] private string newGameScene = "Intro";

        [Tooltip("Default scene if no LastScene is found when continuing")]
        [SerializeField] private string continueGameScene = "Apartment";

        [Header("UI References")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Audio")]
        [SerializeField] private AudioSource menuMusic;
        [SerializeField] private AudioSource buttonClickSound;

        // Audio PlayerPrefs keys
        private const string MASTER_VOLUME_KEY = "MasterVolume";
        private const string MUSIC_VOLUME_KEY = "MusicVolume";
        private const string SFX_VOLUME_KEY = "SFXVolume";

        // Single save slot
        private const string SAVE_SLOT_KEY = "Save1";

        private void Start()
        {
            ShowMainMenu();

            // Ensure audio prefs exist
            if (!PlayerPrefs.HasKey(MASTER_VOLUME_KEY)) PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, 1.0f);
            if (!PlayerPrefs.HasKey(MUSIC_VOLUME_KEY)) PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, 1.0f);
            if (!PlayerPrefs.HasKey(SFX_VOLUME_KEY)) PlayerPrefs.SetFloat(SFX_VOLUME_KEY, 1.0f);

            ApplyVolumeSettings();
        }

        #region Menu Navigation

        public void ShowMainMenu()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            PlayClickSound();
        }

        public void ShowSettings()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            PlayClickSound();
        }

        private void PlayClickSound()
        {
            if (buttonClickSound != null) buttonClickSound.Play();
        }

        #endregion

        #region Game Flow

        public void StartNewGame()
        {
            PlayClickSound();

            // -----------------------------------------
            // PRESERVE AUDIO SETTINGS
            // -----------------------------------------
            float masterVol = PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1f);
            float musicVol = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1f);
            float sfxVol = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);

            // -----------------------------------------
            // WIPE ALL GAMEPLAY DATA
            // -----------------------------------------
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            // -----------------------------------------
            // RESTORE AUDIO SETTINGS
            // -----------------------------------------
            PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, masterVol);
            PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, musicVol);
            PlayerPrefs.SetFloat(SFX_VOLUME_KEY, sfxVol);

            // Ensure active slot
            PlayerPrefs.SetString("CurrentSaveSlot", SAVE_SLOT_KEY);

            // Reset runtime-only spawner state
            EnemySpawner.ResetRuntimeLedgerForSlot(SAVE_SLOT_KEY);

            // Reset managers if they exist
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.NewGameReset();

                if (BankManager.Instance != null)
                    BankManager.Instance.ResetForNewGame();

                if (EncryptionBank.Instance != null)
                    EncryptionBank.Instance.ResetToMax();
            }
            else
            {
                // Fallback: reset spawn generation so spawners never reuse old data
                string genKey = SAVE_SLOT_KEY + "_SpawnGen";
                PlayerPrefs.SetInt(genKey, 1);
            }

            PlayerPrefs.Save();

            Debug.Log($"[Menu] StartNewGame → Loading '{newGameScene}' via LoadingScreen");
            LoadingScreen.Load(newGameScene);
        }

        public void ContinueGame()
        {
            PlayClickSound();

            PlayerPrefs.SetString("CurrentSaveSlot", SAVE_SLOT_KEY);

            if (BankManager.Instance != null)
                BankManager.Instance.ReloadFromCurrentSlot(refreshUI: true);

            if (EncryptionBank.Instance != null)
                EncryptionBank.Instance.ResetToMax(); // fallback default

            if (TimeManager.HasSave(SAVE_SLOT_KEY))
            {
                if (TimeManager.Instance != null)
                    TimeManager.Instance.RequestDayBannerOnNextScene();

                string sceneToLoad = TimeManager.GetLastSceneOrDefault(continueGameScene, SAVE_SLOT_KEY);
                Debug.Log($"[Menu] ContinueGame → Loading '{sceneToLoad}' via LoadingScreen");
                LoadingScreen.Load(sceneToLoad);
            }
            else
            {
                Debug.Log("[Menu] ContinueGame → No save found. Starting new game instead.");
                StartNewGame();
            }
        }

        public void QuitGame()
        {
            PlayClickSound();
            PlayerPrefs.Save();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        #endregion

        #region Settings

        public void SetMasterVolume(float volume)
        {
            PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, volume);
            ApplyVolumeSettings();
        }

        public void SetMusicVolume(float volume)
        {
            PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, volume);
            ApplyVolumeSettings();
        }

        public void SetSFXVolume(float volume)
        {
            PlayerPrefs.SetFloat(SFX_VOLUME_KEY, volume);
            ApplyVolumeSettings();
        }

        private void ApplyVolumeSettings()
        {
            float master = PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1.0f);
            float music = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1.0f);
            float sfx = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1.0f);

            if (menuMusic != null) menuMusic.volume = music * master;
            if (buttonClickSound != null) buttonClickSound.volume = sfx * master;

            PlayerPrefs.Save();
        }

        #endregion
    }
}
