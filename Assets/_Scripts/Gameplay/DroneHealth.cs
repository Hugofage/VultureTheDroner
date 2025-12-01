using UnityEngine;
using UnityEngine.UI;
using DRONER.Managers;

namespace DRONER.Gameplay
{
    public class DroneHealth : MonoBehaviour
    {
        [Header("Health Settings")]
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float invulnerabilityTime = 1.5f;

        [Header("Visual Feedback")]
        [SerializeField] private GameObject[] crackOverlays;
        [SerializeField] private Image damageFlashImage;
        [SerializeField] private float flashDuration = 0.2f;
        [SerializeField] private Color flashColor = new Color(1f, 0f, 0f, 0.3f);

        [Header("Audio")]
        [SerializeField] private AudioClip hitSound;
        [SerializeField] private AudioClip[] hitSounds;
        [SerializeField] private AudioClip deathSound;

        [Header("Lives System")]
        [SerializeField] private bool useLives = true;
        [SerializeField] private int startingLives = 3;

        public static System.Action<int> OnLivesChanged;

        private int currentHealth;
        private int currentLives;
        private bool isInvulnerable = false;
        private float invulnerabilityEndTime = 0f;
        private float damageFlashEndTime = 0f;
        private int lastHitIndex = -1;

        public static DroneHealth Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            currentHealth = maxHealth;
            currentLives = startingLives;

            UpdateCrackOverlays();

            if (damageFlashImage != null)
                damageFlashImage.color = Color.clear;

            OnLivesChanged?.Invoke(currentLives);
        }

        private void Update()
        {
            if (isInvulnerable && Time.time >= invulnerabilityEndTime)
                isInvulnerable = false;

            if (damageFlashImage != null &&
                Time.time >= damageFlashEndTime &&
                damageFlashImage.color.a > 0)
                damageFlashImage.color = Color.clear;
        }

        public void TakeDamage(int amount = 1)
        {
            if (isInvulnerable) return;

            currentHealth = Mathf.Max(0, currentHealth - amount);
            ShowDamageEffects();
            OnDroneDamaged?.Invoke(currentHealth);

            if (currentHealth <= 0)
            {
                // consume life
                if (useLives && currentLives > 0)
                {
                    currentLives--;
                    OnLivesChanged?.Invoke(currentLives);
                }

                // Out of lives → shutdown drone
                if (currentLives <= 0)
                {
                    ForceDroneShutdown();
                    return;
                }

                // Hit sound for “destruction”
                if (deathSound != null && AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(deathSound);
            }
            else
            {
                isInvulnerable = true;
                invulnerabilityEndTime = Time.time + invulnerabilityTime;

                if (AudioManager.Instance != null)
                {
                    AudioClip clip = GetRandomHitClip();
                    if (clip != null)
                        AudioManager.Instance.PlaySFX(clip);
                }
            }

            UpdateCrackOverlays();
        }

        private void ShowDamageEffects()
        {
            if (damageFlashImage != null)
            {
                damageFlashImage.color = flashColor;
                damageFlashEndTime = Time.time + flashDuration;
            }
        }

        private void UpdateCrackOverlays()
        {
            if (crackOverlays == null || crackOverlays.Length == 0) return;

            int damageLevel = Mathf.Clamp(maxHealth - currentHealth, 0, crackOverlays.Length);
            for (int i = 0; i < crackOverlays.Length; i++)
            {
                if (crackOverlays[i] != null)
                    crackOverlays[i].SetActive(i < damageLevel);
            }
        }

        /// <summary>
        /// Forces drone shutdown regardless of health/lives.
        /// Called when player dies or TimeManager ends day out-of-zone.
        /// </summary>
        public void ForceDroneShutdown()
        {
            if (TimeManager.Instance != null)
                TimeManager.Instance.SetDroneStatus(false);

            if (DroneOfflineOverlay.Instance != null)
                DroneOfflineOverlay.Instance.PlayOfflineVideo();

            Destroy(gameObject);

            Debug.Log("[DroneHealth] Drone forcibly shut down!");
        }

        private AudioClip GetRandomHitClip()
        {
            if (hitSounds != null && hitSounds.Length > 0)
            {
                if (hitSounds.Length == 1) return hitSounds[0];

                int idx;
                do { idx = Random.Range(0, hitSounds.Length); }
                while (idx == lastHitIndex);

                lastHitIndex = idx;
                return hitSounds[idx];
            }
            return hitSound;
        }

        public delegate void DroneHealthEvent(int healthRemaining);
        public static event DroneHealthEvent OnDroneDamaged;
        public static event DroneHealthEvent OnDroneDestroyed;

        // -------------------------------
        // ADDED METHOD FOR SUPPLIESMANAGER
        // -------------------------------
        public int GetCurrentHealth()
        {
            return currentHealth;
        }
        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

    }
}
