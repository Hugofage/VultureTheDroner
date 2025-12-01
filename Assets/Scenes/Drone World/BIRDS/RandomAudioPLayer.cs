using UnityEngine;

public class RandomAudioPlayer : MonoBehaviour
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
    /// Tries to play the audio based on the chance.
    /// Call this from other scripts or events.
    /// </summary>
    public void TryPlay()
    {
        if (audioSource == null) return;

        float roll = Random.value; // Random number between 0 and 1
        if (roll <= playChance)
        {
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
