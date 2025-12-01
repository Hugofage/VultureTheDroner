using UnityEngine;
using UnityEngine.SceneManagement;

namespace DRONER.Managers
{
    /// <summary>
    /// Manages game saves with a single save slot system and auto-saving on day change
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }
        
        [Header("Save Settings")]
        [Tooltip("The fixed save slot to use (just one slot as requested)")]
        public string saveSlotKey = "Save1";
        
        [Header("Scene References")]
        [Tooltip("Main menu scene name")]
        public string mainMenuScene = "MainMenu";
        
        [Tooltip("Scene to load when starting a new game")]
        public string introScene = "Intro";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        
        private void OnEnable()
        {
            if (TimeManager.Instance != null)
            {
                // Subscribe to new parameterless OnDayChanged
                TimeManager.Instance.OnDayChanged += OnDayChanged;
            }
        }
        
        private void OnDisable()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnDayChanged -= OnDayChanged;
            }
        }
        
        /// <summary>
        /// Auto-save handler when day changes
        /// </summary>
        private void OnDayChanged()
        {
            // Get current day from TimeManager
            int day = TimeManager.Instance.CurrentDay;
            SaveGame();
            Debug.Log($"Game auto-saved on day {day}");
        }
        
        public void SaveGame()
        {
            string currentSceneName = SceneManager.GetActiveScene().name;
            PlayerPrefs.SetString(saveSlotKey + "_LastScene", currentSceneName);
            PlayerPrefs.Save();
        }
        
        public void LoadGame()
        {
            if (PlayerPrefs.HasKey(saveSlotKey + "_SavedDay"))
            {
                string sceneToLoad = PlayerPrefs.GetString(saveSlotKey + "_LastScene", introScene);
                SceneManager.LoadScene(sceneToLoad);
            }
            else
            {
                Debug.LogWarning("No save data found!");
                SceneManager.LoadScene(introScene);
            }
        }
        
        public void StartNewGame()
        {
            ClearSaveData();
            SceneManager.LoadScene(introScene);
        }

        public void StartNewGame(string slot) => StartNewGame();
        public void LoadGame(string slot) => LoadGame();
        
        public void ReturnToMainMenu()
        {
            SaveGame();
            SceneManager.LoadScene(mainMenuScene);
        }
        
        public void ClearSaveData()
        {
            PlayerPrefs.DeleteKey(saveSlotKey + "_SavedDay");
            PlayerPrefs.DeleteKey(saveSlotKey + "_SavedMinute");
            PlayerPrefs.DeleteKey(saveSlotKey + "_LastScene");
            PlayerPrefs.DeleteKey(saveSlotKey + "_PlayerPosX");
            PlayerPrefs.DeleteKey(saveSlotKey + "_PlayerPosY");
            PlayerPrefs.DeleteKey(saveSlotKey + "_PlayerPosZ");
            PlayerPrefs.DeleteKey(saveSlotKey + "_PlayerRotX");
            PlayerPrefs.DeleteKey(saveSlotKey + "_PlayerRotY");
            PlayerPrefs.DeleteKey(saveSlotKey + "_PlayerRotZ");
            
            PlayerPrefs.Save();
        }
    }
}
