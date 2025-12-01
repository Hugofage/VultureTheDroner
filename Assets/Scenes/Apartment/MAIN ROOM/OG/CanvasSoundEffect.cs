using UnityEngine;

public class CanvasSoundEffect : MonoBehaviour
{
    public AudioClip soundEffect;  // The sound to be played
    private AudioSource audioSource;

    void Start()
    {
        // Ensure there's an AudioSource on the Canvas
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    void OnEnable()
    {
        // Play the sound when the Canvas is enabled
        if (soundEffect != null && audioSource != null)
        {
            audioSource.PlayOneShot(soundEffect);
        }
    }
}
