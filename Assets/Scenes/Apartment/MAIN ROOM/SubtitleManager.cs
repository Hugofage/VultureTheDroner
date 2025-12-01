using System.Collections.Generic;
using UnityEngine;
using TMPro;

[System.Serializable]
public class SubtitleLine
{
    public float startTime;
    public float endTime;
    public string text;
}

public class SubtitleManager : MonoBehaviour
{
    public AudioSource audioSource;
    public TMP_Text subtitleText;
    public List<SubtitleLine> subtitles = new List<SubtitleLine>();
    public AudioClip subtitleClip; // Clip that should show subtitles

    private int currentSubtitleIndex = 0;

    void Start()
    {
        ResetSubtitles();
    }

    void Update()
    {
        if (audioSource == null || subtitleText == null || subtitles.Count == 0)
            return;

        // Check if the current clip is the one we want subtitles for
        if (audioSource.clip != subtitleClip)
        {
            subtitleText.text = "";
            return;
        }

        float time = audioSource.time;

        if (currentSubtitleIndex < subtitles.Count)
        {
            SubtitleLine line = subtitles[currentSubtitleIndex];

            if (time >= line.startTime && time <= line.endTime)
            {
                // Debug to show when subtitles are being displayed
                if (subtitleText.text != line.text) // To avoid repetitive logs
                {
                    Debug.Log("Showing subtitle: " + line.text);
                }
                subtitleText.text = line.text;
            }
            else if (time > line.endTime)
            {
                subtitleText.text = "";
                currentSubtitleIndex++;
            }
        }
    }

    public void ResetSubtitles()
    {
        currentSubtitleIndex = 0;
        subtitleText.text = "";
    }

    // This method allows us to set the clip manually when the button is pressed
    public void SetAudioClip(AudioClip newClip)
    {
        subtitleClip = newClip;  // Update the subtitle clip
        audioSource.clip = newClip;  // Set the new clip in the AudioSource
        audioSource.Play();  // Play the clip immediately

        // Debug to show when the audio clip starts playing
        Debug.Log("Playing audio clip: " + newClip.name);

        ResetSubtitles();  // Reset subtitles for the new clip
    }
}
