using UnityEngine;

public class PlaySoundOnSpawn : MonoBehaviour
{
    public AudioClip spawnClip;
    public AudioSource audioSource; // Optional: assign in Inspector

    void Start()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (spawnClip != null && audioSource != null)
        {
            audioSource.clip = spawnClip;  // Explicitly assign the clip
            audioSource.Play();  // Play the clip
        }
        else
        {
            Debug.LogWarning("Missing AudioSource or spawnClip on " + gameObject.name);
        }
    }
}
