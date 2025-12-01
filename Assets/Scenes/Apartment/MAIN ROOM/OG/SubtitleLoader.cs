using System.Collections.Generic;
using UnityEngine;

public class SubtitleLoader : MonoBehaviour
{
    public TextAsset subtitleFile; // Assign the .json file in the Inspector
    public SubtitleManager subtitleManager;

    [System.Serializable]
    private class SubtitleListWrapper
    {
        public List<SubtitleLine> subtitles;
    }

    void Start()
    {
        if (subtitleFile == null || subtitleManager == null)
        {
            Debug.LogError("SubtitleLoader: Missing subtitle file or manager reference.");
            return;
        }

        LoadSubtitles();
    }

    void LoadSubtitles()
    {
        SubtitleListWrapper wrapper = JsonUtility.FromJson<SubtitleListWrapper>("{\"subtitles\":" + subtitleFile.text + "}");

        if (wrapper != null)
        {
            subtitleManager.subtitles = wrapper.subtitles;
            subtitleManager.ResetSubtitles();

            Debug.Log("Subtitles loaded successfully!");
        }
        else
        {
            Debug.LogError("SubtitleLoader: Failed to parse subtitle JSON.");
        }
    }

}
