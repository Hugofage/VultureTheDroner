using UnityEngine;
using UnityEngine.UI; // For UI elements
using System.Collections; // For IEnumerator

public class CanvasFade : MonoBehaviour
{
    public Image fadeImage; // Reference to the black Image
    public float fadeDuration = 2f; // Duration of the fade
    private bool hasFadedIn = false; // Flag to check if it has faded in

    private void Start()
    {
        // Ensure the fade image is fully opaque at the start
        Color color = fadeImage.color;
        color.a = 1f; // Fully opaque
        fadeImage.color = color;

        // Start the fade-in coroutine if it hasn't faded in yet
        if (!hasFadedIn)
        {
            StartCoroutine(FadeIn());
        }
    }

    private IEnumerator FadeIn()
    {
        float time = 0f;

        // Fade from black to transparent
        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, time / fadeDuration);
            Color color = fadeImage.color;
            color.a = alpha;
            fadeImage.color = color;
            yield return null; // Wait for the next frame
        }

        // Ensure the fade image is fully transparent at the end
        Color finalColor = fadeImage.color;
        finalColor.a = 0f;
        fadeImage.color = finalColor;

        // Deactivate the fade image after fading
        fadeImage.gameObject.SetActive(false); // Deactivate the GameObject

        // Set the flag to true to prevent fading again
        hasFadedIn = true;
    }
}