using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Image))]
public class EncryptionBarUI : MonoBehaviour
{
    [System.Serializable]
    public struct ThresholdSprite
    {
        [Range(0, 100)] public int minPercent; // Show this sprite when % >= minPercent
        public Sprite sprite;
    }

    [Header("Target")]
    [Tooltip("UI Image whose sprite will change. Defaults to this GameObject's Image.")]
    public Image targetImage;

    [Header("Sprites by % Full (highest first)")]
    [Tooltip("Example: 100→full, 80→80%, 60→60%, 40→40%, 20→20%, 0→empty")]
    public List<ThresholdSprite> thresholds = new List<ThresholdSprite>();

    [Tooltip("Used if no threshold matches or sprite missing.")]
    public Sprite fallbackSprite;

    [Header("Behavior")]
    [Tooltip("Hide the image if EncryptionBank isn't found yet.")]
    public bool hideWhenNoBank = false;

    [Tooltip("How often to re-check for EncryptionBank if missing (seconds).")]
    public float findBankPollSeconds = 1f;

    private float _nextPollTime;
    private bool _subscribed;

    void Reset()
    {
        targetImage = GetComponent<Image>();
    }

    void OnEnable()
    {
        if (!targetImage) targetImage = GetComponent<Image>();
        TrySubscribe();
        ForceRefresh(); // draw immediately if bank exists
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        Unsubscribe();
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Update()
    {
        // If bank wasn't there yet, periodically try again
        if (!_subscribed && Time.unscaledTime >= _nextPollTime)
        {
            _nextPollTime = Time.unscaledTime + findBankPollSeconds;
            TrySubscribe();
            if (_subscribed) ForceRefresh();
        }

        if (hideWhenNoBank && !HasBank())
        {
            if (targetImage) targetImage.enabled = false;
        }
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        // Bank is DontDestroyOnLoad, but if scene changed early, resubscribe/refresh
        if (!_subscribed) TrySubscribe();
        ForceRefresh();
    }

    private void TrySubscribe()
    {
        if (_subscribed) return;
        if (!HasBank()) return;

        EncryptionBank.Instance.Changed += OnBankChanged;
        EncryptionBank.Instance.Depleted += OnBankDepleted;
        _subscribed = true;
        if (targetImage) targetImage.enabled = true;
        SortThresholdsDescending();
    }

    private void Unsubscribe()
    {
        if (_subscribed && HasBank())
        {
            EncryptionBank.Instance.Changed -= OnBankChanged;
            EncryptionBank.Instance.Depleted -= OnBankDepleted;
        }
        _subscribed = false;
    }

    private static bool HasBank() => EncryptionBank.Instance != null;

    private void OnBankChanged(int currentValue)
    {
        int max = HasBank() ? EncryptionBank.Instance.Max : 100;
        UpdateSprite(currentValue, max);
    }

    private void OnBankDepleted()
    {
        int max = HasBank() ? EncryptionBank.Instance.Max : 100;
        UpdateSprite(0, max);
    }

    private void ForceRefresh()
    {
        if (!HasBank()) return;
        UpdateSprite(EncryptionBank.Instance.Current, EncryptionBank.Instance.Max);
    }

    private void UpdateSprite(int current, int max)
    {
        if (!targetImage) return;

        int percent = max > 0 ? Mathf.RoundToInt((current * 100f) / max) : 0;

        // pick first sprite where percent >= minPercent
        Sprite chosen = fallbackSprite;
        for (int i = 0; i < thresholds.Count; i++)
        {
            var t = thresholds[i];
            if (t.sprite != null && percent >= t.minPercent)
            {
                chosen = t.sprite;
                break;
            }
        }

        if (chosen != null) targetImage.sprite = chosen;
    }

    private void SortThresholdsDescending()
    {
        thresholds.Sort((a, b) => b.minPercent.CompareTo(a.minPercent));
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!targetImage) targetImage = GetComponent<Image>();
        SortThresholdsDescending();
    }
#endif
}
