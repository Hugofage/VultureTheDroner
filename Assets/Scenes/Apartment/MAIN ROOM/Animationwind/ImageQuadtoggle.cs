using System.Collections;
using UnityEngine;

namespace DRONER.UI
{
    public class SpriteQuadToggle2D_SpritesOnly : MonoBehaviour
    {
        [Header("Base (Original) SpriteRenderer")]
        [SerializeField] private SpriteRenderer baseRenderer;
        [SerializeField] private Sprite originalSprite;

        [Header("Sprites (assets only)")]
        [SerializeField] private Sprite[] sprites = new Sprite[4];

        [Tooltip("Which sprite should be shown when OPEN. 0-based index (default 3 = the 4th sprite).")]
        [SerializeField] private int openSpriteIndex = 3;

        [Header("Pressable GameObject (click logic unchanged)")]
        [SerializeField] private GameObject pressableObject;

        [Header("Animation (no fade)")]
        [SerializeField] private float animationDuration = 0.35f;
        [SerializeField] private AnimationCurve animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [Tooltip("Final settle scale when OPEN (single image).")]
        [SerializeField] private float singleEmphasisScale = 1.05f;
        [Tooltip("Optional overshoot on the FINAL sprite swap when opening (set to 1 to disable).")]
        [SerializeField] private float popScale = 1.02f;

        [Header("SFX (optional)")]
        [Tooltip("If assigned, will use PlayOneShot on this source; otherwise uses PlayClipAtPoint.")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Plays when going from original (0) to open (…→3).")]
        [SerializeField] private AudioClip sfxOpen;
        [Tooltip("Plays when going from open (3) back to original (0).")]
        [SerializeField] private AudioClip sfxClose;
        [Range(0f, 1f)]
        [SerializeField] private float sfxVolume = 1f;

        [Header("Light Control (optional)")]
        [SerializeField] private Light toggleLight;         // Assign your Directional Light here (optional)
        [SerializeField] private float closedIntensity = 0f;
        [SerializeField] private float openIntensity = 1f;

        [Header("Persistence (per day)")]
        [SerializeField] private bool dayScoped = true;
        [SerializeField] private string saveSlot = "Save1";
        [SerializeField] private string saveKeyOverride = "SpriteQuad";

        [Header("Startup")]
        [SerializeField] private bool defaultStartOnOneImage = true;

        [Header("Debug")]
        [SerializeField] private bool verboseLogging = false;

        public string State => isFourShown ? "closed" : "open";
        public bool IsClosed => isFourShown;

        private bool isAnimating = false;
        private bool isFourShown = false;

        // Size normalization cache
        private Vector2 originalSpriteSizeLocal = Vector2.one;
        private Vector3 baselineLocalScale = Vector3.one;

        private string Key => (dayScoped ? $"D{CurrentDay}::" : "") + $"{saveSlot}::SpriteQuad::{KeyBase}";
        private string KeyBase => string.IsNullOrEmpty(saveKeyOverride) ? gameObject.name : saveKeyOverride;
        private string ModeKey => Key + "_four";

        private int CurrentDay =>
            DRONER.Managers.TimeManager.Instance != null
                ? DRONER.Managers.TimeManager.Instance.CurrentDay
                : PlayerPrefs.GetInt(saveSlot + "_SavedDay", 1);

        private void Awake()
        {
            if (!baseRenderer)
            {
                Debug.LogWarning("[SpriteQuadToggle2D_SpritesOnly] Missing baseRenderer.");
                enabled = false;
                return;
            }

            if (originalSprite) baseRenderer.sprite = originalSprite;

            // Cache baseline using original sprite
            baselineLocalScale = baseRenderer.transform.localScale;
            originalSpriteSizeLocal = GetSpriteSizeLocal(originalSprite, defaultValue: Vector2.one);

            // Clamp open index
            if (sprites == null || sprites.Length == 0) openSpriteIndex = 0;
            else openSpriteIndex = Mathf.Clamp(openSpriteIndex, 0, sprites.Length - 1);

            // Load persisted mode: 1 = closed (original), 0 = open (alt)
            isFourShown = PlayerPrefs.GetInt(ModeKey, defaultStartOnOneImage ? 0 : 1) == 1;

            if (verboseLogging)
                Debug.Log($"[SpriteQuadToggle2D_SpritesOnly] Loaded state: {(isFourShown ? "closed" : "open")}");

            ApplyInstant(isFourShown);
        }

        private void OnDisable() => Save();

        // ---------- Click logic UNCHANGED ----------
        private void OnMouseDown()
        {
            if (pressableObject == null) return;
            if (gameObject == pressableObject || IsChildOf(gameObject, pressableObject))
            {
                Toggle();
            }
        }

        private bool IsChildOf(GameObject parent, GameObject target)
        {
            if (parent == target) return true;
            foreach (Transform child in parent.transform)
                if (IsChildOf(child.gameObject, target)) return true;
            return false;
        }
        // ------------------------------------------

        public void Toggle()
        {
            if (isAnimating) return;

            bool nextState = !isFourShown;
            if (verboseLogging)
                Debug.Log($"[SpriteQuadToggle2D_SpritesOnly] Switching to {(nextState ? "closed (original)" : $"open (sprites[{openSpriteIndex}])")}");

            SetFourShown(nextState, animated: true);
        }

        public void SetFourShown(bool showFour, bool animated = true)
        {
            if (isFourShown == showFour && !animated) return;
            isFourShown = showFour;
            Save();

            if (animated) StartCoroutine(Co_AnimateFlipbook(showFour));
            else ApplyInstant(showFour);
        }

        public void SetOriginal(Sprite newSprite)
        {
            originalSprite = newSprite;
            if (isFourShown && baseRenderer) // visible immediately only when closed
            {
                baseRenderer.sprite = newSprite;
                NormalizeScaleForSprite(newSprite, 1f);
            }

            baselineLocalScale = baseRenderer.transform.localScale;
            originalSpriteSizeLocal = GetSpriteSizeLocal(originalSprite, defaultValue: Vector2.one);
        }

        private void Save()
        {
            PlayerPrefs.SetInt(ModeKey, isFourShown ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ApplyInstant(bool showFour)
        {
            if (!baseRenderer) return;

            Sprite target = GetFinalSprite(showFour);
            baseRenderer.sprite = target;

            // No fades; just normalize and settle
            float settle = showFour ? 1f : singleEmphasisScale;
            NormalizeScaleForSprite(target, settle);

            // Snap light to final intensity
            SetLightFraction(showFour ? 0f : 1f);
        }

        /// <summary>
        /// Flipbook (no fade):
        /// Opening:   1 -> 2 -> final(openIndex), then settle (plays sfxOpen)
        /// Closing:   2 -> 1 -> original,      then settle (plays sfxClose)
        /// Also performs light stepping in thirds:
        ///   Close: 1 -> 0.66 -> 0.33 -> 0
        ///   Open:  0 -> 0.33 -> 0.66 -> 1
        /// </summary>
        private IEnumerator Co_AnimateFlipbook(bool toFour)
        {
            if (!baseRenderer) yield break;
            isAnimating = true;

            // Play direction-specific SFX immediately
            if (toFour) PlaySfx(sfxClose); else PlaySfx(sfxOpen);

            int last = (sprites != null ? sprites.Length - 1 : -1);
            int i2 = Mathf.Clamp(openSpriteIndex - 1, 0, Mathf.Max(0, last)); // "element 2"
            int i1 = Mathf.Clamp(openSpriteIndex - 2, 0, Mathf.Max(0, last)); // "element 1"

            // Timing: quick frames (20% each), final settle (60%)
            float quick = animationDuration * 0.2f;
            float settle = Mathf.Max(0f, animationDuration - 2f * quick);

            // --- LIGHT: first step at start ---
            // Closing: start at 0.66; Opening: start at 0.33
            if (toggleLight)
            {
                float startFrac = toFour ? 2f / 3f : 1f / 3f;
                SetLightFraction(startFrac);
            }

            if (!toFour)
            {
                // OPENING: element 1 -> element 2 -> final(openSpriteIndex)
                yield return ShowQuick(SafeSprite(i1), quick);

                // --- LIGHT: second step (0.66 when opening) ---
                if (toggleLight) SetLightFraction(2f / 3f);

                yield return ShowQuick(SafeSprite(i2), quick);

                // Final: open sprite with tiny pop then settle
                Sprite finalOpen = SafeSprite(openSpriteIndex) ?? originalSprite ?? baseRenderer.sprite;

                // --- LIGHT: third step to full open (1.0) ---
                if (toggleLight) SetLightFraction(1f);

                yield return ShowFinal(finalOpen, settle, openState: true);
            }
            else
            {
                // CLOSING: element 2 -> element 1 -> original
                yield return ShowQuick(SafeSprite(i2), quick);

                // --- LIGHT: second step (0.33 when closing) ---
                if (toggleLight) SetLightFraction(1f / 3f);

                yield return ShowQuick(SafeSprite(i1), quick);

                // --- LIGHT: third step to fully closed (0.0) ---
                if (toggleLight) SetLightFraction(0f);

                Sprite finalClosed = originalSprite ?? baseRenderer.sprite;
                yield return ShowFinal(finalClosed, settle, openState: false);
            }

            isAnimating = false;

            // --- local helpers ---
            Sprite SafeSprite(int idx)
            {
                if (sprites == null || idx < 0 || idx >= sprites.Length) return null;
                return sprites[idx];
            }

            IEnumerator ShowQuick(Sprite s, float hold)
            {
                if (s != null)
                {
                    baseRenderer.sprite = s;
                    // normalize instantly (no fade)
                    NormalizeScaleForSprite(s, 1f); // interim frames at baseline size
                }
                if (hold > 0f) yield return new WaitForSecondsRealtime(hold);
            }

            IEnumerator ShowFinal(Sprite s, float settleTime, bool openState)
            {
                // Set sprite and start from (optional) overshoot, then ease to settled scale
                baseRenderer.sprite = s;

                Vector3 normalized = GetNormalizedScaleForSprite(s);
                Vector3 start = openState ? normalized * Mathf.Max(popScale, 1f) : normalized; // tiny pop only when opening
                Vector3 end = normalized * (openState ? singleEmphasisScale : 1f);

                // Jump to start
                baseRenderer.transform.localScale = start;

                if (settleTime <= 0f)
                {
                    baseRenderer.transform.localScale = end;
                    yield break;
                }

                float t = 0f;
                while (t < settleTime)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / settleTime);
                    float e = animationCurve != null ? animationCurve.Evaluate(k) : k;
                    baseRenderer.transform.localScale = Vector3.LerpUnclamped(start, end, e);
                    yield return null;
                }

                baseRenderer.transform.localScale = end;
            }
        }

        // ---------- SFX helpers ----------
        private void PlaySfx(AudioClip clip)
        {
            if (!clip) return;

            if (audioSource != null)
            {
                audioSource.PlayOneShot(clip, sfxVolume);
            }
            else
            {
                var pos = baseRenderer ? baseRenderer.transform.position : transform.position;
                AudioSource.PlayClipAtPoint(clip, pos, sfxVolume);
            }
        }

        // ---------- Light helpers ----------
        /// <summary>
        /// Sets light intensity by fraction between closed and open intensities.
        /// 0 -> closedIntensity, 1 -> openIntensity.
        /// </summary>
        private void SetLightFraction(float fraction01)
        {
            if (!toggleLight) return;
            float v = Mathf.Lerp(closedIntensity, openIntensity, Mathf.Clamp01(fraction01));
            toggleLight.intensity = v;
        }

        // ---------- Size normalization helpers ----------
        private static Vector2 GetSpriteSizeLocal(Sprite s, Vector2 defaultValue)
        {
            if (!s) return defaultValue;
            var sz = s.bounds.size;
            if (sz.x <= 0f || sz.y <= 0f) return defaultValue;
            return new Vector2(sz.x, sz.y);
        }

        private Vector3 GetNormalizedScaleForSprite(Sprite sprite)
        {
            Vector2 newSize = GetSpriteSizeLocal(sprite, defaultValue: originalSpriteSizeLocal);
            float fx = SafeRatio(originalSpriteSizeLocal.x * baselineLocalScale.x, newSize.x);
            float fy = SafeRatio(originalSpriteSizeLocal.y * baselineLocalScale.y, newSize.y);
            return new Vector3(fx, fy, baselineLocalScale.z);
        }

        private void NormalizeScaleForSprite(Sprite sprite, float settledMultiplier)
        {
            baseRenderer.transform.localScale = GetNormalizedScaleForSprite(sprite) * settledMultiplier;
        }

        private static float SafeRatio(float a, float b) => (b != 0f) ? (a / b) : 1f;

        private Sprite GetFinalSprite(bool toFour)
        {
            if (toFour) return originalSprite ? originalSprite : baseRenderer.sprite;
            if (sprites != null && sprites.Length > 0)
            {
                int idx = Mathf.Clamp(openSpriteIndex, 0, sprites.Length - 1);
                var s = sprites[idx];
                if (s) return s;
            }
            return originalSprite ? originalSprite : baseRenderer.sprite;
        }
    }
}
