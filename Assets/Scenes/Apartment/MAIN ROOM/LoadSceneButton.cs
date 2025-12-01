using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class LoadSceneButton : MonoBehaviour
{
    // Public variable to set the scene name in the Inspector
    public string sceneName;

    // Reference to the Canvas that contains the black RawImage
    public GameObject blackScreenCanvas;

    // Reference to the RawImage used for fading
    public RawImage blackScreenImage;

    // Duration of the fade
    public float fadeDuration = 1f;

    // This method can be called by buttons to switch to the specified scene
    public void SwitchToScene()
    {
        StartCoroutine(FadeAndSwitch());
    }

    private IEnumerator FadeAndSwitch()
    {
        // Enable the canvas
        blackScreenCanvas.SetActive(true);

        // Start fade to black
        Color color = blackScreenImage.color;
        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            color.a = Mathf.Clamp01(t / fadeDuration);
            blackScreenImage.color = color;
            yield return null;
        }

        // Load the scene
        SceneManager.LoadScene(sceneName);
    }
}
