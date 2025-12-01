using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SceneSwitcher : MonoBehaviour
{
    public GameObject mainCanvas; // Reference to the main canvas
    public GameObject secondCanvas; // Reference to the second canvas
    public Image blackOverlay; // Reference to the black overlay image

    void Start()
    {
        // Ensure the second canvas is initially inactive
        secondCanvas.SetActive(false);
        // Ensure the black overlay is fully transparent at the start
        Color overlayColor = blackOverlay.color;
        overlayColor.a = 0;
        blackOverlay.color = overlayColor;
    }

    public void OnButtonClick()
    {
        StartCoroutine(FadeToBlackAndSwitch());
    }

    private IEnumerator FadeToBlackAndSwitch()
    {
        // Fade to black
        yield return StartCoroutine(Fade(1)); // Fade to black (alpha = 1)

        // Hide the main canvas
        mainCanvas.SetActive(false);

        // Show the second canvas
        secondCanvas.SetActive(true);

        // Fade back from black
        yield return StartCoroutine(Fade(0)); // Fade back to transparent (alpha = 0)
    }

    private IEnumerator Fade(float targetAlpha)
    {
        float duration = 1f; // Duration of the fade
        float startAlpha = blackOverlay.color.a;
        float time = 0;

        while (time < duration)
        {
            time += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, time / duration);
            Color overlayColor = blackOverlay.color;
            overlayColor.a = alpha;
            blackOverlay.color = overlayColor;
            yield return null; // Wait for the next frame
        }

        // Ensure the final alpha is set
        Color finalColor = blackOverlay.color;
        finalColor.a = targetAlpha;
        blackOverlay.color = finalColor;
    }
}