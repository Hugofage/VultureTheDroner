using UnityEngine;
using UnityEngine.UI;

namespace DRONER.UI 
{
    /// <summary>
    /// Handles the settings panel UI and functionality
    /// </summary>
    public class SettingsPanel : MonoBehaviour 
    {
        [Header("UI Elements")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider; 
        [SerializeField] private Slider sfxVolumeSlider;
        
        [Header("Optional")]
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Dropdown resolutionDropdown;
        [SerializeField] private Button backButton;
        
        // Volume setting keys
        private const string MASTER_VOLUME_KEY = "MasterVolume";
        private const string MUSIC_VOLUME_KEY = "MusicVolume";
        private const string SFX_VOLUME_KEY = "SFXVolume";
        
        private void OnEnable()
        {
            // Load current settings when panel is shown
            LoadSettings();
        }
        
        private void Start()
        {
            // Set up UI listeners
            if (masterVolumeSlider != null)
                masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
                
            if (musicVolumeSlider != null)
                musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
                
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);
                
            if (fullscreenToggle != null)
                fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
                
            if (resolutionDropdown != null)
                resolutionDropdown.onValueChanged.AddListener(SetResolution);
                
            if (backButton != null)
                backButton.onClick.AddListener(SaveAndExit);
                
            // Initialize with current settings
            LoadSettings();
        }
        
        /// <summary>
        /// Loads current settings from PlayerPrefs and applies to UI
        /// </summary>
        private void LoadSettings()
        {
            // Volume settings
            if (masterVolumeSlider != null)
                masterVolumeSlider.value = PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1.0f);
                
            if (musicVolumeSlider != null)
                musicVolumeSlider.value = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1.0f);
                
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.value = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1.0f);
                
            // Fullscreen setting
            if (fullscreenToggle != null)
                fullscreenToggle.isOn = Screen.fullScreen;
                
            // Resolution setting could be implemented here
        }
        
        /// <summary>
        /// Sets the master volume
        /// </summary>
        public void SetMasterVolume(float volume)
        {
            PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, volume);
            
            // If we have AudioManager, use it
            if (DRONER.Managers.AudioManager.Instance != null)
            {
                DRONER.Managers.AudioManager.Instance.SetMasterVolume(volume);
            }
        }
        
        /// <summary>
        /// Sets the music volume
        /// </summary>
        public void SetMusicVolume(float volume)
        {
            PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, volume);
            
            // If we have AudioManager, use it
            if (DRONER.Managers.AudioManager.Instance != null)
            {
                DRONER.Managers.AudioManager.Instance.SetMusicVolume(volume);
            }
        }
        
        /// <summary>
        /// Sets the SFX volume
        /// </summary>
        public void SetSFXVolume(float volume)
        {
            PlayerPrefs.SetFloat(SFX_VOLUME_KEY, volume);
            
            // If we have AudioManager, use it
            if (DRONER.Managers.AudioManager.Instance != null)
            {
                DRONER.Managers.AudioManager.Instance.SetSFXVolume(volume);
            }
        }
        
        /// <summary>
        /// Toggles fullscreen mode
        /// </summary>
        public void SetFullscreen(bool isFullscreen)
        {
            Screen.fullScreen = isFullscreen;
        }
        
        /// <summary>
        /// Sets the game resolution
        /// </summary>
        public void SetResolution(int resolutionIndex)
        {
            // Example resolutions - you would populate these with actual options
            Resolution[] resolutions = Screen.resolutions;
            if (resolutionIndex >= 0 && resolutionIndex < resolutions.Length)
            {
                Resolution resolution = resolutions[resolutionIndex];
                Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);
            }
        }
        
        /// <summary>
        /// Saves current settings and exits the panel
        /// </summary>
        public void SaveAndExit()
        {
            // Save all PlayerPrefs
            PlayerPrefs.Save();
            
            // Hide this panel (assumes parent will handle showing the main menu)
            gameObject.SetActive(false);
        }
    }
}
