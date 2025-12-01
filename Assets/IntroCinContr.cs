using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections;

public class IntroCinematicController : MonoBehaviour
{
    [Header("Components")]
    public VideoPlayer videoPlayer;
    public AudioSource menuMusic;
    public CanvasGroup fadeOverlay;

    [Header("Skip UI")]
    public Image skipBall;                // Radial fill image
    public float holdTime = 1.0f;         // How long to hold to skip
    public float drainSpeedMultiplier = 2f;

    private float holdProgress = 0f;

    private bool videoHasEnded = false;
    private bool skipTriggered = false;

    private void Start()
    {
        menuMusic.volume = 0f;
        videoPlayer.loopPointReached += OnVideoFinished;
        skipBall.fillAmount = 0f;
        fadeOverlay.alpha = 0f;
    }

    private void Update()
    {
        if (!videoHasEnded)
            HandleHoldToSkip();

        if (videoHasEnded && !skipTriggered)
        {
            skipTriggered = true;
            StartCoroutine(WaitForBeatAndTransition());
        }
    }

    private void HandleHoldToSkip()
    {
        bool anyKeyHeld = Input.anyKey;

        if (anyKeyHeld)
        {
            // Fill up while holding
            holdProgress += Time.deltaTime / holdTime;
            holdProgress = Mathf.Clamp01(holdProgress);
        }
        else
        {
            // Drain faster when not holding
            holdProgress -= Time.deltaTime / holdTime * drainSpeedMultiplier;
            holdProgress = Mathf.Clamp01(holdProgress);
        }

        skipBall.fillAmount = holdProgress;

        if (holdProgress >= 1f)
        {
            videoHasEnded = true; // Trigger skip
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        videoHasEnded = true;
    }

    private IEnumerator WaitForBeatAndTransition()
    {
        // Wait for perfect beat moment
        while (!BeatTracker.Instance.IsOnBeat(0.05f))
            yield return null;

        // Fade out the video
        yield return StartCoroutine(FadeOutVideo());

        // Start music on beat
        menuMusic.Play();
        yield return StartCoroutine(FadeInMusic());

        // Hide video and skip UI
        videoPlayer.gameObject.SetActive(false);
        skipBall.gameObject.SetActive(false);
    }

    private IEnumerator FadeOutVideo()
    {
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime;
            fadeOverlay.alpha = t;
            yield return null;
        }
        fadeOverlay.alpha = 1f;
    }

    private IEnumerator FadeInMusic()
    {
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime;
            menuMusic.volume = t;
            yield return null;
        }
        menuMusic.volume = 1f;
    }
}
