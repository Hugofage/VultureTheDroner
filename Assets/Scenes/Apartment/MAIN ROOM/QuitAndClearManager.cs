using UnityEngine;

public class QuitAndClearManager : MonoBehaviour
{
    void Update()
    {
        // If Escape is pressed
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // If Shift is also held down, delete all saved data
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
                Debug.Log("PlayerPrefs cleared. Quitting application.");
            }
            else
            {
                Debug.Log("Quitting application.");
            }

            Application.Quit();

#if UNITY_EDITOR
            // If you're in the editor, stop playing
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
