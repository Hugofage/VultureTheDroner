using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class SpriteImageAnimator : MonoBehaviour
{
    [Header("Animation Frames")]
    [Tooltip("Sprites to cycle through in order")]
    public Sprite[] frames;

    [Tooltip("Seconds each frame is displayed")]
    public float frameDuration = 0.1f;

    [Header("Target UI Image")]
    public Image targetImage;

    [Header("Loop Sound (Optional)")]
    [Tooltip("Play this sound every time the animation loops back to the first frame")]
    public AudioClip loopSound;
    public AudioSource audioSource;

    private int currentIndex = 0;
    private float timer = 0f;

    private void Reset()
    {
        // Auto-assign components if on same GameObject
        if (targetImage == null)
            targetImage = GetComponent<Image>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0 || targetImage == null)
            return;

        timer += Time.deltaTime;
        if (timer >= frameDuration)
        {
            timer -= frameDuration;
            currentIndex++;

            // If we’ve reached the end, loop back and play sound if assigned
            if (currentIndex >= frames.Length)
            {
                currentIndex = 0;
                PlayLoopSound();
            }

            targetImage.sprite = frames[currentIndex];
        }
    }

    private void PlayLoopSound()
    {
        if (audioSource != null && loopSound != null)
        {
            // Stop any currently playing sound to avoid overlap
            audioSource.Stop();
            audioSource.clip = loopSound;
            audioSource.Play();
        }
    }

    /// <summary>
    /// Resets the animation to the first frame.
    /// </summary>
    public void ResetAnimation()
    {
        currentIndex = 0;
        timer = 0f;
        if (frames.Length > 0 && targetImage != null)
            targetImage.sprite = frames[0];
    }
}
