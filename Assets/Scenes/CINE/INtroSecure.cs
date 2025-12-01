using UnityEngine;
using UnityEngine.Video;

public class SafeVideoStart : MonoBehaviour
{
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private AudioSource audioSource; // optional, if you route audio separately

    private void Reset()
    {
        videoPlayer = GetComponent<VideoPlayer>();
        if (!audioSource) audioSource = GetComponent<AudioSource>();
    }

    private void Awake()
    {
        if (!videoPlayer) videoPlayer = GetComponent<VideoPlayer>();

        // Make sure nothing auto-plays during scene load.
        videoPlayer.playOnAwake = false;
        videoPlayer.waitForFirstFrame = true;  // don't output until the first frame is decoded
        videoPlayer.skipOnDrop = false;        // avoid dropping early frames on slow startup

        // If you use URL streaming, set the url before Prepare().
        // videoPlayer.url = ...

        // Begin preparing the video data.
        videoPlayer.Prepare();
        videoPlayer.prepareCompleted += OnPrepared;
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
            videoPlayer.prepareCompleted -= OnPrepared;
    }

    private void OnPrepared(VideoPlayer vp)
    {
        // Ensure we start from the beginning even if time advanced during load.
        if (vp.canSetTime) vp.time = 0d;

        // If audio is via separate AudioSource, start them together.
        if (audioSource && vp.audioOutputMode == VideoAudioOutputMode.AudioSource)
            audioSource.Play();

        vp.Play();
    }
}
