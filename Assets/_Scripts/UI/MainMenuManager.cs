using UnityEngine;
using UnityEngine.SceneManagement;

namespace DRONER.UI
{
    public class MainMenuManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject newGamePanel;
        [SerializeField] private GameObject loadGamePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject creditsPanel;
        
        [Header("Save Slots")]
        [SerializeField] private string[] saveSlots = new string[] { "Save1", "Save2", "Save3" };
        
        private GameObject currentActivePanel;
        
        private void Start()
        {
            // Set initial panel
            currentActivePanel = mainMenuPanel;
            ShowPanel(mainMenuPanel);
        }
        
        #region Panel Navigation
        
        public void ShowMainMenu()
        {
            ShowPanel(mainMenuPanel);
        }
        
        public void ShowNewGame()
        {
            ShowPanel(newGamePanel);
        }
        
        public void ShowLoadGame()
        {
            ShowPanel(loadGamePanel);
            UpdateLoadGameSlots();
        }
        
        public void ShowSettings()
        {
            ShowPanel(settingsPanel);
        }
        
        public void ShowCredits()
        {
            ShowPanel(creditsPanel);
        }
        
        private void ShowPanel(GameObject panelToShow)
        {
            // Hide current panel
            if (currentActivePanel != null)
            {
                currentActivePanel.SetActive(false);
            }
            
            // Show new panel
            if (panelToShow != null)
            {
                panelToShow.SetActive(true);
                currentActivePanel = panelToShow;
            }
        }
        
        #endregion
        
        #region Game Management
        
        public void StartNewGame(int slotIndex = 0)
        {
            if (slotIndex >= 0 && slotIndex < saveSlots.Length)
            {
                // Use SaveManager if available
                if (DRONER.Managers.SaveManager.Instance != null)
                {
                    DRONER.Managers.SaveManager.Instance.StartNewGame(saveSlots[slotIndex]);
                }
                else
                {
                    // Fallback implementation
                    PlayerPrefs.SetString("CurrentSaveSlot", saveSlots[slotIndex]);
                    
                    // Clear save data
                    PlayerPrefs.DeleteKey(saveSlots[slotIndex] + "_SavedDay");
                    PlayerPrefs.DeleteKey(saveSlots[slotIndex] + "_SavedMinute");
                    PlayerPrefs.Save();
                    
                    // Load new game scene directly 
                    SceneManager.LoadScene("Intro");
                }
            }
        }
        
        public void LoadGame(int slotIndex = 0)
        {
            if (slotIndex >= 0 && slotIndex < saveSlots.Length)
            {
                // Use SaveManager if available
                if (DRONER.Managers.SaveManager.Instance != null)
                {
                    DRONER.Managers.SaveManager.Instance.LoadGame(saveSlots[slotIndex]);
                }
                else
                {
                    // Fallback implementation
                    PlayerPrefs.SetString("CurrentSaveSlot", saveSlots[slotIndex]);
                    PlayerPrefs.Save();
                    
                    // Load the game scene
                    SceneManager.LoadScene("Apartment");
                }
            }
        }
        
        private void UpdateLoadGameSlots()
        {
            // This would update UI elements to show save slot data
            // Implementation depends on your UI setup
        }
        
        public void QuitGame()
        {
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
        
        #endregion
    }
}
