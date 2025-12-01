using UnityEngine;
using System;

public class BeatTracker : MonoBehaviour
{
    public static BeatTracker Instance { get; private set; }

    [Header("Beat Settings")]
    public float BPM = 120f;
    public bool autoStartWithAudio = true;
    public AudioSource audioSource;

    [Header("Debug")]
    public bool debugBeats = false;

    public static event Action OnBeat;             // Fired every beat
    public static event Action<int> OnBeatCount;    // Sends beat index

    private double beatInterval;      // Seconds per beat
    private double nextBeatDSPTime;   // Next beat in DSP clock
    private int beatCount = 0;
    private bool isTracking = false;

    private void Awake()
    {
        // Singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CalculateBeatInterval();
    }

    private void Start()
    {
        if (autoStartWithAudio && audioSource != null)
        {
            StartTracking(audioSource.time);
        }
    }

    private void Update()
    {
        if (!isTracking) return;

        double dspTime = AudioSettings.dspTime;

        // Check if we've passed the next beat
        if (dspTime >= nextBeatDSPTime)
        {
            TriggerBeat();

            // Schedule next beat
            nextBeatDSPTime += beatInterval;
        }
    }

    // -------------------------------------------------------
    //                  Public API
    // -------------------------------------------------------

    public void StartTracking(float audioStartTimeSeconds = 0f)
    {
        isTracking = true;

        double dspStart = AudioSettings.dspTime - audioStartTimeSeconds;
        nextBeatDSPTime = dspStart + beatInterval;

        beatCount = 0;
    }

    public void StopTracking()
    {
        isTracking = false;
    }

    public int GetBeatNumber() => beatCount;

    public float GetBeatProgress()
    {
        double dspTime = AudioSettings.dspTime;
        double timeSinceBeat = dspTime - (nextBeatDSPTime - beatInterval);
        return Mathf.Clamp01((float)(timeSinceBeat / beatInterval));
    }

    public bool IsOnBeat(float tolerance = 0.05f)
    {
        float progress = GetBeatProgress();
        return progress <= tolerance || progress >= 1f - tolerance;
    }

    public void SetBPM(float newBPM)
    {
        BPM = newBPM;
        CalculateBeatInterval();
    }

    // -------------------------------------------------------
    //                  Internals
    // -------------------------------------------------------

    private void CalculateBeatInterval()
    {
        beatInterval = 60.0 / BPM;
    }

    private void TriggerBeat()
    {
        beatCount++;

        OnBeat?.Invoke();
        OnBeatCount?.Invoke(beatCount);

        if (debugBeats)
            Debug.Log("Beat: " + beatCount);
    }
}
