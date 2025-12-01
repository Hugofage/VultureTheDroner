using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class CinematicController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private string nextSceneName = "GameScene";
    [SerializeField] private Image skipHoldCircle;

    [Header("Skip Settings")]
    [SerializeField] private KeyCode skipKey = KeyCode.Space;
    [SerializeField, Tooltip("Seconds you must hold the key to skip")]
    private float holdToSkipSeconds = 1.2f;
    [SerializeField, Tooltip("Seconds before skipping is allowed")]
    private float unskippableSeconds = 0f;

    private float holdTimer = 0f;
    private float elapsed = 0f;
    private bool canSkip = false;
    private bool isLoading = false;

    private void Awake()
    {
        // Make sure we have a video player
        if (!videoPlayer)
            videoPlayer = FindObjectOfType<VideoPlayer>();

        if (videoPlayer)
            videoPlayer.loopPointReached += OnVideoFinished;

        if (skipHoldCircle)
        {
            skipHoldCircle.fillAmount = 0f;
            skipHoldCircle.enabled = false;
        }
    }

    private void Update()
    {
        if (isLoading) return;

        elapsed += Time.deltaTime;
        canSkip = elapsed >= unskippableSeconds;

        if (canSkip && Input.GetKey(skipKey))
        {
            holdTimer += Time.deltaTime;

            if (skipHoldCircle)
            {
                skipHoldCircle.enabled = true;
                skipHoldCircle.fillAmount = Mathf.Clamp01(holdTimer / holdToSkipSeconds);
            }

            if (holdTimer >= holdToSkipSeconds)
            {
                SkipCinematic();
            }
        }
        else
        {
            if (skipHoldCircle && skipHoldCircle.enabled)
            {
                skipHoldCircle.fillAmount = 0f;
                skipHoldCircle.enabled = false;
            }
            holdTimer = 0f;
        }
    }

    private void OnDestroy()
    {
        if (videoPlayer)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        LoadNextScene();
    }

    private void SkipCinematic()
    {
        LoadNextScene();
    }

    private void LoadNextScene()
    {
        if (isLoading) return;
        isLoading = true;

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogWarning("CinematicController: nextSceneName is not set!");
        }
    }
}
