using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class BillboardFlipbookPhi : MonoBehaviour
{
    // --- Billboard: EXACT same logic as your working BombBillboard ---
    private Camera MainCamera;

    void Start()
    {
        // identical: capture Camera.main once at start
        MainCamera = Camera.main;

        // flipbook: set initial sprite
        sr = GetComponent<SpriteRenderer>();
        if (frames != null && frames.Count > 0)
            sr.sprite = frames[0];

        if (playOnStart)
            Play();
    }

    void Update()
    {
        // identical: only LookAt if we have a camera
        if (MainCamera)
        {
            transform.LookAt(MainCamera.transform);
        }
    }
    // ----------------------------------------------------------------

    [Header("Flipbook Frames")]
    [Tooltip("Sprites will be played from first to last, then stop on the last.")]
    public List<Sprite> frames = new List<Sprite>();

    [Header("Timing (φ-exponential)")]
    [Tooltip("Base duration for the first frame (seconds).")]
    [Min(0.001f)] public float baseFrameSeconds = 0.08f;
    [Tooltip("Global playback speed multiplier ( >1 = faster, <1 = slower ).")]
    [Min(0.01f)] public float speedMultiplier = 1f;
    [Tooltip("If true, each next frame is base/φ^n (accelerates). If false, base*φ^n (slows).")]
    public bool accelerateWithPhi = true;
    [Tooltip("Extra exponent scaling: duration_n = base * φ^(sign * n * exponentScale).")]
    [Min(0f)] public float exponentScale = 1f;

    [Header("Control")]
    public bool playOnStart = true;
    public bool holdLastFrame = true;

    [Header("Debug")]
    public bool debugLogs = false;

    private const float PHI = 1.61803398875f;
    private SpriteRenderer sr;
    private Coroutine runCo;
    private bool finished;

    public void Play()
    {
        if (runCo != null) StopCoroutine(runCo);
        finished = false;
        runCo = StartCoroutine(AnimateOnce());
    }

    private IEnumerator AnimateOnce()
    {
        if (frames == null || frames.Count == 0)
            yield break;

        // Normalize timing inputs
        float baseDur = Mathf.Max(0.001f, baseFrameSeconds) / Mathf.Max(0.01f, speedMultiplier);
        float sign = accelerateWithPhi ? -1f : 1f;  // accelerate => divide by φ^n
        float k = Mathf.Max(0f, exponentScale);

        for (int i = 0; i < frames.Count; i++)
        {
            sr.sprite = frames[i];

            bool isLast = (i == frames.Count - 1);
            if (isLast)
                break;

            // duration_i = base * φ^(sign * i * k)
            double exponent = sign * i * k;
            float dur = baseDur * Mathf.Pow(PHI, (float)exponent);

            if (debugLogs) Debug.Log($"[FlipbookΦ] frame {i}/{frames.Count - 1}  dur={dur:F4}s");

            yield return new WaitForSeconds(dur);
        }

        if (holdLastFrame)
            sr.sprite = frames[frames.Count - 1];

        finished = true;
        runCo = null;
    }

    // Optional helper to jump straight to last frame
    public void SnapToLast()
    {
        if (frames != null && frames.Count > 0)
            sr.sprite = frames[frames.Count - 1];

        finished = true;
        if (runCo != null) StopCoroutine(runCo);
        runCo = null;
    }
}
