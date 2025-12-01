using UnityEngine;

namespace DRONER.Managers
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        
        [Header("Game State")]
        public bool gameIsPaused = false;
        public bool isGameOver = false;
        
        [Header("Game Settings")]
        [SerializeField] private GameObject pauseMenuUI;
        [SerializeField] private GameObject gameOverUI;
        
        // Events
        public delegate void GameStateChangedHandler(bool state);
        public event GameStateChangedHandler OnGamePaused;
        public event GameStateChangedHandler OnGameOver;

        private void Awake()
        {
            // Singleton pattern
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // Initialize
            if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
            if (gameOverUI != null) gameOverUI.SetActive(false);
        }
        
        private void Update()
        {
            // Check for pause input
            if (Input.GetKeyDown(KeyCode.Escape) && !isGameOver)
            {
                TogglePause();
            }
        }
        
        public void TogglePause()
        {
            if (isGameOver) return;
            
            if (gameIsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
        
        public void PauseGame()
        {
            if (pauseMenuUI != null) pauseMenuUI.SetActive(true);
            Time.timeScale = 0f;
            gameIsPaused = true;
            
            // Trigger event
            if (OnGamePaused != null) OnGamePaused(true);
        }
        
        public void ResumeGame()
        {
            if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
            Time.timeScale = 1f;
            gameIsPaused = false;
            
            // Trigger event
            if (OnGamePaused != null) OnGamePaused(false);
        }
        
        public void GameOver()
        {
            if (gameOverUI != null) gameOverUI.SetActive(true);
            Time.timeScale = 0f;
            isGameOver = true;
            
            // Trigger event
            if (OnGameOver != null) OnGameOver(true);
        }
        
        public void RestartGame()
        {
            // Reset state
            Time.timeScale = 1f;
            isGameOver = false;
            gameIsPaused = false;
            
            // Hide UIs
            if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
            if (gameOverUI != null) gameOverUI.SetActive(false);
            
            // Use SaveManager to handle game restart
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.StartNewGame();
            }
        }
        
        public void QuitToMainMenu()
        {
            // Reset state
            Time.timeScale = 1f;
            isGameOver = false;
            gameIsPaused = false;
            
            // Use SaveManager to handle return to main menu
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.ReturnToMainMenu();
            }
        }
    }
}
