using UnityEngine;

public class RandomAudioPlayerMulti : MonoBehaviour
{
    [Header("Settings")]
    [Range(0f, 1f)]
    [Tooltip("Chance (0 = never, 1 = always) to play the audio when triggered.")]
    public float playChance = 0.25f;

    [Tooltip("Check this if you want the script to try playing automatically at random intervals.")]
    public bool autoPlay = false;

    [Tooltip("Minimum time between auto-play attempts.")]
    public float minInterval = 2f;

    [Tooltip("Maximum time between auto-play attempts.")]
    public float maxInterval = 5f;

    [Header("Audio Clips")]
    [Tooltip("List of clips to randomly choose from.")]
    public AudioClip[] clips;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            Debug.LogWarning($"{name} is missing an AudioSource component!");
        }
    }

    private void Start()
    {
        if (autoPlay)
        {
            StartCoroutine(AutoPlayRoutine());
        }
    }

    /// <summary>
    /// Tries to play one random clip based on playChance.
    /// </summary>
    public void TryPlay()
    {
        if (audioSource == null || clips.Length == 0) return;

        float roll = Random.value; // 0 to 1
        if (roll <= playChance)
        {
            // Pick a random clip
            AudioClip clip = clips[Random.Range(0, clips.Length)];
            audioSource.clip = clip;
            audioSource.Play();
        }
    }

    private System.Collections.IEnumerator AutoPlayRoutine()
    {
        while (true)
        {
            float waitTime = Random.Range(minInterval, maxInterval);
            yield return new WaitForSeconds(waitTime);
            TryPlay();
        }
    }
}
