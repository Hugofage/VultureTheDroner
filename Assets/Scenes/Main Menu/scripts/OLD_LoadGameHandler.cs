using UnityEngine;
using UnityEngine.SceneManagement;

public class OLD_LoadGameHandler : MonoBehaviour
{
    public string saveSlot = "Save1"; // Set in Inspector
    public string loadSceneName = "GameScene"; // Set in Inspector

    public void LoadGame()
    {
        // Tell TimeManager which save slot to use on load
        PlayerPrefs.SetString("CurrentSaveSlot", saveSlot);
        PlayerPrefs.Save();

        // Load the saved game scene
        SceneManager.LoadScene(loadSceneName);
    }
}
