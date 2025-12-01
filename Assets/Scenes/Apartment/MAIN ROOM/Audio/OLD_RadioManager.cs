using UnityEngine;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public class OLD_SubtitleData
{
    public float startTime;
    public float endTime;
    public string text;
    public string hexColor = "#FFFFFF";
}

[System.Serializable]
public class OLD_ChannelDay
{
    public AudioClip track;
    public TextAsset subtitleJson;
    [HideInInspector] public List<OLD_SubtitleData> subtitles;
}

[System.Serializable]
public class OLD_RadioChannel
{
    public string name;
    public OLD_ChannelDay[] days; // Index = day number
}

public class OLD_RadioManager : MonoBehaviour
{
    [Header("Configuration")]
    public OLD_RadioChannel[] channels;
    public AudioSource audioSource;
    public TMP_Text subtitleDisplay;
    public OLD_TimeTracker timeTracker;
    public OLD_DayCounter dayCounter;

    [Header("Fallback Track")]
    public AudioClip fallbackTrack;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private int _currentChannel = -1;
    private bool _isFallbackActive = false;

    private OLD_SubtitleData activeSubtitle;

    public int currentChannel
    {
        get => _currentChannel;
        private set
        {
            if (value != _currentChannel && value >= 0 && value < channels.Length)
            {
                _currentChannel = value;
                if (showDebugLogs) Debug.Log($"[RadioManager] Channel changed to {_currentChannel} ({channels[_currentChannel].name})");
                PlayCurrentTrack();
            }
        }
    }

    void Start()
    {
        if (!ValidateComponents())
        {
            enabled = false;
            return;
        }

        LoadAllSubtitles();

        _currentChannel = -1;
        if (showDebugLogs) Debug.Log("[RadioManager] Waiting for PositionRadioController to select a channel.");
    }

    bool ValidateComponents()
    {
        bool valid = true;
        if (audioSource == null)
        {
            Debug.LogError("AudioSource missing!", this);
            valid = false;
        }
        if (timeTracker == null)
        {
            Debug.LogError("TimeTracker missing!", this);
            valid = false;
        }
        if (dayCounter == null)
        {
            Debug.LogError("DayCounter missing!", this);
            valid = false;
        }
        if (channels == null || channels.Length == 0)
        {
            Debug.LogError("No channels configured!", this);
            valid = false;
        }
        return valid;
    }

    void LoadAllSubtitles()
    {
        foreach (var channel in channels)
        {
            if (channel.days == null) continue;
            foreach (var day in channel.days)
            {
                if (day?.subtitleJson != null)
                {
                    try
                    {
                        day.subtitles = JsonUtility.FromJson<OLD_SubtitleList>(day.subtitleJson.text).subtitles;
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"Failed to load subtitles: {e.Message}", this);
                    }
                }
            }
        }
    }

    void Update()
    {
        if (_isFallbackActive) return;  // Skip subtitle updates on fallback
        if (_currentChannel < 0 || !audioSource.isPlaying) return;

        UpdateSubtitles();
    }

    void UpdateSubtitles()
    {
        var day = channels[_currentChannel].days[Mathf.Clamp(dayCounter.currentDay, 0, channels[_currentChannel].days.Length - 1)];
        if (day.subtitles == null) return;

        float currentTime = timeTracker.currentTime;
        foreach (var sub in day.subtitles)
        {
            if (currentTime >= sub.startTime && currentTime <= sub.endTime)
            {
                if (activeSubtitle != sub) ShowSubtitle(sub);
                return;
            }
        }
        if (activeSubtitle != null) ClearSubtitle();
    }

    void ShowSubtitle(OLD_SubtitleData sub)
    {
        if (subtitleDisplay == null) return;
        subtitleDisplay.text = sub.text;
        if (ColorUtility.TryParseHtmlString(sub.hexColor, out Color color))
        {
            subtitleDisplay.color = color;
        }
        activeSubtitle = sub;
    }

    void ClearSubtitle()
    {
        if (subtitleDisplay != null) subtitleDisplay.text = "";
        activeSubtitle = null;
    }

    void PlayCurrentTrack()
    {
        if (_currentChannel < 0) return;

        var day = channels[_currentChannel].days[Mathf.Clamp(dayCounter.currentDay, 0, channels[_currentChannel].days.Length - 1)];
        if (day.track == null)
        {
            Debug.LogWarning($"No audio track for channel '{channels[_currentChannel].name}'", this);
            return;
        }

        _isFallbackActive = false;
        audioSource.clip = day.track;
        audioSource.time = timeTracker.currentTime % day.track.length;
        audioSource.loop = true;
        audioSource.Play();

        if (showDebugLogs)
        {
            Debug.Log($"[RadioManager] Now playing: {channels[_currentChannel].name} -> {day.track.name} (Day {dayCounter.currentDay})", this);
        }
    }

    public void SetChannelByName(string channelName)
    {
        _isFallbackActive = false;

        for (int i = 0; i < channels.Length; i++)
        {
            if (channels[i].name == channelName)
            {
                currentChannel = i;
                return;
            }
        }

        if (showDebugLogs)
            Debug.LogWarning($"[RadioManager] No channel found with name '{channelName}'", this);
    }

    public void PlayFallbackTrack()
    {
        if (fallbackTrack == null) return;

        if (!_isFallbackActive)
        {
            _isFallbackActive = true;
            _currentChannel = -1;
            ClearSubtitle();
            audioSource.clip = fallbackTrack;
            audioSource.loop = true;
            audioSource.Play();

            if (showDebugLogs)
                Debug.Log("[RadioManager] Playing fallback track.");
        }
    }
}

[System.Serializable]
public class OLD_SubtitleList
{
    public List<OLD_SubtitleData> subtitles;
}
