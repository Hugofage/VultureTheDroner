using UnityEngine;
using UnityEngine.SceneManagement;

public class OLD_NewGameHandler : MonoBehaviour
{
    public string saveSlot = "Save1"; // Set in Inspector
    public string newSceneName = "GameScene"; // Set in Inspector

    public void StartNewGame()
    {
        // Save which slot to use in the next scene
        PlayerPrefs.SetString("CurrentSaveSlot", saveSlot);

        // Clear saved data for this slot
        PlayerPrefs.DeleteKey(saveSlot + "_SavedDay");
        PlayerPrefs.DeleteKey(saveSlot + "_SavedMinute");
        PlayerPrefs.DeleteKey(saveSlot + "_SavedPlayerPosX");
        PlayerPrefs.DeleteKey(saveSlot + "_SavedPlayerPosY");
        PlayerPrefs.DeleteKey(saveSlot + "_SavedPlayerPosZ");
        PlayerPrefs.DeleteKey(saveSlot + "_SavedPlayerRotX");
        PlayerPrefs.DeleteKey(saveSlot + "_SavedPlayerRotY");
        PlayerPrefs.DeleteKey(saveSlot + "_SavedPlayerRotZ");
        PlayerPrefs.Save();

        // Load the actual game scene
        SceneManager.LoadScene(newSceneName);
    }
}
