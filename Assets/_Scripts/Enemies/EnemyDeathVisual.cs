using System;
using System.Collections;
using UnityEngine;
using DRONER.Managers;

/// <summary>
/// Plays death visuals and now also:
/// - Exposes IsDead + OnDeath event
/// - Optional flashlight blink for 30s, then off
/// - Removes the dead enemy when the day advances
/// </summary>
public class EnemyDeathVisual : MonoBehaviour
{
    [Header("Targets")]
    public SpriteRenderer spriteRenderer; // auto-fills from children if left empty

    [Header("Dead Animation")]
    public Sprite[] deathFrames;           // assign frames from the spritesheet
    public float frameDuration = 0.1f;     // seconds per frame

    [Header("Dead Look (applied after animation ends)")]
    public Sprite deadSprite;              // final static sprite
    public bool applyTint = true;
    public Color tintColor = new Color(0.6f, 0.6f, 0.6f, 1f);

    [Header("Optional Pose")]
    public bool tiltOnDeath = false;
    public Vector3 addLocalEuler = new Vector3(0f, 0f, 20f);

    [Header("Flashlight (optional)")]
    public Light flashlight;
    public float flashlightBlinkSeconds = 30f;
    public float flashlightBlinkHz = 6f; // on/off per second

    public bool IsDead { get; private set; }
    public event Action OnDeath;

    private bool animPlaying = false;

    private void OnEnable()
    {
        var tm = TimeManager.Instance;
        if (tm != null) tm.OnDayChanged += HandleDayChanged;
    }

    private void OnDisable()
    {
        var tm = TimeManager.Instance;
        if (tm != null) tm.OnDayChanged -= HandleDayChanged;
    }

    public void Apply()
    {
        if (IsDead) return;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        IsDead = true;
        OnDeath?.Invoke();

        if (spriteRenderer != null && !animPlaying)
        {
            if (deathFrames != null && deathFrames.Length > 0)
                StartCoroutine(PlayDeathAnimation());
            else if (deadSprite != null)
                spriteRenderer.sprite = deadSprite;
            else
                Debug.LogWarning("EnemyDeathVisual: No death frames or dead sprite assigned!");

            if (applyTint) spriteRenderer.color = tintColor;
            if (tiltOnDeath) transform.localRotation *= Quaternion.Euler(addLocalEuler);
        }

        if (flashlight != null) StartCoroutine(BlinkAndShutOff());
    }

    private IEnumerator PlayDeathAnimation()
    {
        animPlaying = true;
        for (int i = 0; i < deathFrames.Length; i++)
        {
            spriteRenderer.sprite = deathFrames[i];
            yield return new WaitForSeconds(frameDuration);
        }
        if (deadSprite != null) spriteRenderer.sprite = deadSprite;
        animPlaying = false;
    }

    private IEnumerator BlinkAndShutOff()
    {
        float t = 0f;
        bool on = true;
        float interval = 1f / Mathf.Max(0.1f, flashlightBlinkHz);
        while (t < flashlightBlinkSeconds)
        {
            on = !on;
            if (flashlight != null) flashlight.enabled = on;
            t += interval;
            yield return new WaitForSeconds(interval);
        }
        if (flashlight != null) flashlight.enabled = false;
    }

    private void HandleDayChanged()
    {
        // Day advanced → dead enemies should disappear
        if (IsDead)
        {
            Destroy(gameObject);
        }
    }
}
