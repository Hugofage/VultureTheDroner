using UnityEngine;
using UnityEngine.Video;

public class VideoBackgroundPlayer : MonoBehaviour
{
    public VideoPlayer videoPlayer;

    void Start()
    {
        // Start preparing the video
        videoPlayer.Prepare();

        // Subscribe to the prepareCompleted event
        videoPlayer.prepareCompleted += OnVideoPrepared;
    }

    void OnVideoPrepared(VideoPlayer vp)
    {
        // Play the video only after it's prepared
        vp.Play();
    }
}
