using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using static UnityEngine.Rendering.PostProcessing.HistogramMonitor;

namespace DRONER.Managers
{
    /// <summary>
    /// Persistent AudioManager that binds scene-local AudioSources/UI by tag.
    /// No inspector scene references are used; everything is (re)attached per scene.
    /// Ensures no clip loops and enforces time-of-day sync for radio/ambient.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources (bound at runtime via tags)")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource radioSource; // persistent (tagged)

        [Header("Audio Mixer (optional)")]
        [SerializeField] private AudioMixer audioMixer;

        [Header("Radio Settings")]
        [SerializeField] private TMP_Text subtitleDisplay;
        [SerializeField] private RadioChannel[] radioChannels;
        [SerializeField] private AudioClip fallbackRadioTrack;

        [Header("Radio Replay Guard (unused if no looping)")]
        [Tooltip("Original cutoff logic kept for compatibility; clips never loop now.")]
        [SerializeField] private float radioNoReplayCutoffMinutes = 8f;

        // Per-day ban list: once a radio clip finishes (or is expired today), it's banned for the rest of the day
        private HashSet<string> radioBannedTracksForToday = new HashSet<string>();
        private int bannedTracksDayIndex = int.MinValue;
        private Coroutine radioFirstPassGuard = null;

        // NEW: Hard end + replay lock
        private Coroutine radioEndGuard;
        private int radioPlayVersion = 0;
        private const double RADIO_EPS = 0.01; // small epsilon to avoid wrap at end

        [Header("Tag Names (used to bind per scene)")]
        [SerializeField] private string musicTag = "MusicSource";
        [SerializeField] private string ambientTag = "AmbientSource";
        [SerializeField] private string sfxTag = "SFXSource";
        [SerializeField] private string radioTag = "RadioSource";
        [SerializeField] private string subtitleTag = "SubtitleText";

        [Header("Ambience Controls")]
        [Tooltip("Exact scene names where ambience should NOT play.")]
        [SerializeField] private string[] ambienceDisabledScenes;

        [Tooltip("If true, ambience starts at the in-game 'time of day' position (like radio).")]
        [SerializeField] private bool syncAmbientToDay = true;

        // Volume parameter names in the AudioMixer
        private const string MASTER_VOLUME_PARAM = "MasterVolume";
        private const string MUSIC_VOLUME_PARAM = "MusicVolume";
        private const string SFX_VOLUME_PARAM = "SFXVolume";
        private const string AMBIENT_VOLUME_PARAM = "AmbientVolume";
        private const string RADIO_VOLUME_PARAM = "RadioVolume";

        // PlayerPrefs keys
        private const string MASTER_VOLUME_KEY = "MasterVolume";
        private const string MUSIC_VOLUME_KEY = "MusicVolume";
        private const string SFX_VOLUME_KEY = "SFXVolume";
        private const string AMBIENT_VOLUME_KEY = "AmbientVolume";
        private const string RADIO_VOLUME_KEY = "RadioVolume";

        // Persist selected radio channel name
        private const string RADIO_CHANNEL_PREF = "AudioManager.CurrentRadioChannel";

        // Radio state
        private int currentRadioChannel = -1;
        private bool isFallbackActive = false;
        private SubtitleData activeSubtitle;

        [Header("Preload")]
        [SerializeField] private bool autoPreloadRadio = true;
        private int lastPreloadedDay = int.MinValue;
        private Coroutine preloadRoutine;

        public bool HasRadioSource => radioSource != null;

        // Prevent double starting ambience within a single scene load cycle
        private int ambientSceneLoadVersion = 0; // increments each scene load
        private int ambientStartedVersion = -1;  // remembers last start version

        private void Awake()
        {
            // Singleton (persistent)
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            SceneManager.sceneLoaded += OnSceneLoaded;

            LoadVolumeSettings();
            LoadAllSubtitles();

            // Initial bind for the starting scene
            ClearBoundReferences();
            RebindSceneReferencesByTag();
            StartCoroutine(RebindNextFrame()); // catch late spawns

            // Restore last selected channel (if any)
            if (PlayerPrefs.HasKey(RADIO_CHANNEL_PREF))
            {
                string savedChannel = PlayerPrefs.GetString(RADIO_CHANNEL_PREF);
                if (!string.IsNullOrEmpty(savedChannel))
                    SetRadioChannel(savedChannel);
            }

            // Ensure no leftover ambient sources are playing, then start ours if allowed
            StopOtherAmbientSources(ambientSource);
            StartAmbientIfAllowed();

            // Warm up radio clips for the current day (after TimeManager init)
            StartCoroutine(PreloadOnBoot());
        }

        private void OnDestroy()
        {
            if (Instance == this)
                SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Rebind scene-local references; keep persistent radioSource intact
            ClearBoundReferences();
            RebindSceneReferencesByTag();

            // version bump so ambience doesn’t start twice for this scene load
            ambientSceneLoadVersion++;

            // Stop other ambient sources first to prevent overlaps
            if (IsAmbienceDisabledForScene(scene.name))
            {
                StopOtherAmbientSources(null);  // stop all ambient sources in excluded scenes
                SafeStopAmbient();
            }
            else
            {
                StopOtherAmbientSources(ambientSource); // keep just the one we bound
            }

            StartCoroutine(RebindNextFrame()); // bind again next frame
            StartAmbientIfAllowed(); // start (or not) based on scene rules
        }

        private IEnumerator RebindNextFrame()
        {
            yield return null;
            RebindSceneReferencesByTag();

            // In case a Play-On-Awake AmbientSource spawned this frame, stop all but the bound one
            StopOtherAmbientSources(ambientSource);

            StartAmbientIfAllowed();
        }

        private void ClearBoundReferences()
        {
            musicSource = null;
            ambientSource = null;
            sfxSource = null;
            subtitleDisplay = null;

            // Leave radioSource alone if already bound to the persistent object
            if (radioSource != null && radioSource.gameObject.scene.name == "DontDestroyOnLoad")
                return;

            radioSource = null;
        }

        private void RebindSceneReferencesByTag()
        {
            TryBind(ref musicSource, musicTag, "[AudioManager] Bound musicSource to");
            TryBind(ref ambientSource, ambientTag, "[AudioManager] Bound ambientSource to");
            TryBind(ref sfxSource, sfxTag, "[AudioManager] Bound sfxSource to");

            if (radioSource == null) // only bind if not already persistent
                TryBind(ref radioSource, radioTag, "[AudioManager] Bound radioSource to");

            // TMP_Text binding
            var subGO = FindWithTagSafe(subtitleTag);
            if (subGO != null)
            {
                var tmp = subGO.GetComponent<TMP_Text>() ?? subGO.GetComponentInChildren<TMP_Text>(true);
                if (tmp != null)
                {
                    subtitleDisplay = tmp;
                    Debug.Log($"[AudioManager] Bound subtitleDisplay to {tmp.gameObject.name}");
                }
            }

            // Helpful logs (non-fatal)
            if (musicSource == null) Debug.LogWarning("[AudioManager] musicSource not found by tag (ok if unused in this scene).");
            if (ambientSource == null) Debug.LogWarning("[AudioManager] ambientSource not found by tag (ok if unused in this scene).");
            if (sfxSource == null) Debug.LogWarning("[AudioManager] sfxSource not found by tag (ok if unused in this scene).");
            if (radioSource == null) Debug.LogWarning("[AudioManager] radioSource not found by tag (radio disabled/persistent not found).");
            if (subtitleDisplay == null) Debug.LogWarning("[AudioManager] subtitleDisplay not found by tag.");
        }

        private GameObject FindWithTagSafe(string tagName)
        {
            if (string.IsNullOrEmpty(tagName)) return null;
            try { return GameObject.FindWithTag(tagName); }
            catch { return null; } // tag might not exist in Tag Manager yet
        }

        private void TryBind(ref AudioSource field, string tagName, string logPrefix)
        {
            var go = FindWithTagSafe(tagName);
            if (go != null)
            {
                var src = go.GetComponent<AudioSource>() ?? go.GetComponentInChildren<AudioSource>(true);
                if (src != null)
                {
                    field = src;
                    Debug.Log($"{logPrefix} {src.gameObject.name}");
                }
            }
        }

        private bool EnsureRadioSourceBound()
        {
            if (radioSource != null) return true;

            var go = FindWithTagSafe(radioTag);
            if (go != null)
            {
                var src = go.GetComponent<AudioSource>() ?? go.GetComponentInChildren<AudioSource>(true);
                if (src != null)
                {
                    radioSource = src;
                    Debug.Log($"[AudioManager] (Ensure) Bound radioSource to {src.gameObject.name}");
                    return true;
                }
            }

            Debug.LogWarning("[AudioManager] (Ensure) Could not bind radioSource. Is a tagged object active with an AudioSource?");
            return false;
        }

        private void Update()
        {
            // Update radio subtitles if needed; clear when not playing
            if (radioSource != null && radioSource.isPlaying && !isFallbackActive &&
                currentRadioChannel >= 0 && currentRadioChannel < radioChannels.Length)
            {
                UpdateSubtitles();
            }
            else if (activeSubtitle != null && (radioSource == null || !radioSource.isPlaying))
            {
                ClearSubtitle();
            }

            // Auto-preload when the in-game day changes
            if (autoPreloadRadio && TimeManager.Instance != null)
            {
                int cd = TimeManager.Instance.currentDay;
                if (cd != lastPreloadedDay)
                    PreloadRadioForDay(cd);
            }

            // Refresh per-day ban list on day change
            RefreshBanSetForDay();
        }

        private IEnumerator PreloadOnBoot()
        {
            // Let TimeManager spin up if it's created this frame
            yield return null;
            if (!autoPreloadRadio) yield break;

            int day = 0;
            if (TimeManager.Instance != null) day = TimeManager.Instance.currentDay;

            PreloadRadioForDay(day);
        }

        // =========================
        // AMBIENCE
        // =========================

        private bool IsAmbienceDisabledForScene(string sceneName)
        {
            if (ambienceDisabledScenes == null || ambienceDisabledScenes.Length == 0) return false;
            for (int i = 0; i < ambienceDisabledScenes.Length; i++)
            {
                if (!string.IsNullOrEmpty(ambienceDisabledScenes[i]) &&
                    ambienceDisabledScenes[i] == sceneName)
                    return true;
            }
            return false;
        }

        private void SafeStopAmbient()
        {
            if (ambientSource != null && ambientSource.isPlaying)
                ambientSource.Stop();
        }

        // Stops any other Ambient-tagged AudioSources except the one we intend to keep.
        private void StopOtherAmbientSources(AudioSource keep = null)
        {
            if (string.IsNullOrEmpty(ambientTag)) return;

            GameObject[] gos;
            try { gos = GameObject.FindGameObjectsWithTag(ambientTag); }
            catch { return; } // tag might not exist yet

            foreach (var go in gos)
            {
                var src = go.GetComponent<AudioSource>() ?? go.GetComponentInChildren<AudioSource>(true);
                if (src != null && src != keep && src.isPlaying)
                    src.Stop();
            }
        }

        private void StartAmbientIfAllowed()
        {
            // Guard: ensure we only attempt to start once per scene load cycle
            if (ambientStartedVersion == ambientSceneLoadVersion) return;

            var activeScene = SceneManager.GetActiveScene().name;
            if (IsAmbienceDisabledForScene(activeScene))
            {
                Debug.Log($"[AudioManager] Ambience disabled for scene '{activeScene}'.");
                SafeStopAmbient();
                ambientStartedVersion = ambientSceneLoadVersion;
                return;
            }

            if (ambientSource == null)
            {
                // Nothing to do; will try again if a tagged source appears later this frame
                return;
            }

            var clip = ambientSource.clip;
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] ambientSource has no clip assigned.");
                ambientStartedVersion = ambientSceneLoadVersion;
                return;
            }

            // Prevent double-play/restart of the same track
            if (ambientSource.isPlaying && ambientSource.clip == clip)
            {
                Debug.Log("[AudioManager] Ambience already playing correct track, skipping restart.");
                ambientStartedVersion = ambientSceneLoadVersion;
                return;
            }

            // If we want to sync but TimeManager isn't ready yet, delay one frame
            if (syncAmbientToDay && TimeManager.Instance == null)
            {
                StartCoroutine(DelayedAmbientStart());
                ambientStartedVersion = ambientSceneLoadVersion; // mark to avoid duplicate starts this cycle
                return;
            }

            // Sync to in-game 'time of day'
            if (syncAmbientToDay && clip.length > 0f)
            {
                float currentDaySeconds = GetCurrentDaySecondsSafe();
                ambientSource.time = Mathf.Clamp(currentDaySeconds, 0f, Mathf.Max(0f, clip.length - 0.0001f));
            }

            ambientSource.loop = false; // enforce no-loop
            ambientSource.Play();

            ambientStartedVersion = ambientSceneLoadVersion;
            Debug.Log($"[AudioManager] Ambience started at {ambientSource.time:0.00}s (scene '{activeScene}'), no-loop.");
        }

        private IEnumerator DelayedAmbientStart()
        {
            // Wait one frame so TimeManager likely exists
            yield return null;

            // Allow a fresh attempt even if same scene-load cycle
            ambientStartedVersion = -1;
            StartAmbientIfAllowed();
        }

        // =========================
        // RADIO
        // =========================

        #region Radio

        public void SetRadioChannel(string channelName)
        {
            if (!EnsureRadioSourceBound()) return;
            isFallbackActive = false;

            for (int i = 0; i < radioChannels.Length; i++)
            {
                if (radioChannels[i].name == channelName)
                {
                    currentRadioChannel = i;

                    // Persist choice
                    PlayerPrefs.SetString(RADIO_CHANNEL_PREF, channelName);
                    PlayerPrefs.Save();

                    PlayCurrentRadioChannel();
                    return;
                }
            }

            Debug.LogWarning($"[AudioManager] No radio channel found with name '{channelName}'");
            PlayFallbackRadioTrack();
        }

        private void PlayCurrentRadioChannel()
        {
            if (!EnsureRadioSourceBound())
            {
                Debug.LogError("[AudioManager] Missing radio source (after ensure).");
                return;
            }
            if (currentRadioChannel < 0 || currentRadioChannel >= radioChannels.Length)
            {
                Debug.LogError("[AudioManager] Invalid radio channel index.");
                return; // do nothing
            }

            var channel = radioChannels[currentRadioChannel];

            if (channel.days == null || channel.days.Length == 0)
            {
                Debug.LogWarning($"[AudioManager] Channel '{channel.name}' has no days configured.");
                // Do nothing: keep current playback if any
                return;
            }

            int currentDay = 0;
            if (TimeManager.Instance != null)
                currentDay = TimeManager.Instance.currentDay;

            if (currentDay < 0 || currentDay >= channel.days.Length)
            {
                Debug.LogWarning($"[AudioManager] Channel '{channel.name}' has no content for Day {currentDay}.");
                // Do nothing: keep current playback if any
                return;
            }

            var day = channel.days[currentDay];
            if (day == null || day.track == null)
            {
                Debug.LogWarning($"[AudioManager] Channel '{channel.name}' Day {currentDay} has no audio track.");
                // Do nothing: keep current playback if any
                return;
            }

            var clip = day.track;

            // If the correct clip is already playing, don’t restart
            if (radioSource.clip == clip && radioSource.isPlaying)
            {
                Debug.Log("[AudioManager] Radio already playing correct track, skipping restart.");
                return;
            }

            // Respect today's bans
            if (IsTrackBannedToday(clip, channel.name))
            {
                Debug.Log($"[AudioManager] Track '{clip.name}' on Channel '{channel.name}' is banned for today. Skipping.");
                return;
            }

            // Preload-aware start
            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();

            if (clip.loadState == AudioDataLoadState.Loading)
            {
                if (preloadRoutine != null) StopCoroutine(preloadRoutine);
                preloadRoutine = StartCoroutine(PlayRadioWhenLoaded(clip, channel.name));
                return;
            }

            // Only play if today's current second is still within the clip's duration (no modulo)
            float startOffset;
            if (!IsRadioWindowOpen(clip, out startOffset, channel))

            {
                Debug.Log($"[AudioManager] Radio '{channel.name}' expired for today at {GetCurrentDaySecondsSafe():0.00}s >= {clip.length:0.00}s. Not playing.");
                ClearRadioSourceClip();
                radioBannedTracksForToday.Add(GetTrackKey(clip, channel.name));
                return;
            }

            StartRadioClipNow(clip, channel.name, startOffset);
        }

        private IEnumerator PlayRadioWhenLoaded(AudioClip clip, string channelName)
        {
            float timeout = 3f;
            float t = 0f;

            while (clip != null && clip.loadState == AudioDataLoadState.Loading && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (clip == null) yield break;

            float startOffset;
            if (!IsRadioWindowOpen(clip, out startOffset, radioChannels[currentRadioChannel]))
            {
                Debug.Log($"[AudioManager] (Loaded) '{channelName}' expired for today; not playing.");
                ClearRadioSourceClip();
                radioBannedTracksForToday.Add(GetTrackKey(clip, channelName));
                yield break;
            }


            StartRadioClipNow(clip, channelName, startOffset);
        }

        private void StartRadioClipNow(AudioClip clip, string channelName, float startOffset)
        {
            if (!EnsureRadioSourceBound()) return;

            var channel = radioChannels[currentRadioChannel];

            if (radioFirstPassGuard != null) { StopCoroutine(radioFirstPassGuard); radioFirstPassGuard = null; }
            if (radioEndGuard != null) { StopCoroutine(radioEndGuard); radioEndGuard = null; }

            radioSource.Stop();
            radioSource.clip = clip;

            float clipLen = Mathf.Max(0f, clip.length);
            startOffset = Mathf.Clamp(startOffset, 0f, clipLen - 0.0001f);
            radioSource.time = startOffset;

            // ===========================================
            // LOOPING CHANNEL LOGIC   (NEW)
            // ===========================================
            if (channel.alwaysLoop)
            {
                radioSource.loop = true;
                radioSource.Play();
                Debug.Log($"[AudioManager] Looping channel '{channelName}' from {startOffset:0.00}s.");
                return;
            }

            // ===========================================
            // NON-LOOPING ORIGINAL LOGIC
            // ===========================================
            radioSource.loop = false;
            radioSource.Play();

            double now = AudioSettings.dspTime;
            double remaining = Mathf.Max(0f, clipLen - startOffset);
            radioSource.SetScheduledEndTime(now + remaining - RADIO_EPS);

            int version = ++radioPlayVersion;
            radioEndGuard = StartCoroutine(ClearRadioWhenEnded(clip, channelName, version));

            Debug.Log($"[AudioManager] One-shot radio '{channelName}' started @ {startOffset:0.00}s.");
        }


        public void PlayFallbackRadioTrack()
        {
            if (!EnsureRadioSourceBound())
            {
                Debug.LogError("[AudioManager] No radio source assigned (after ensure)!");
                return;
            }
            if (fallbackRadioTrack == null)
            {
                Debug.LogError("[AudioManager] No fallback radio track assigned!");
                return;
            }

            if (isFallbackActive && radioSource.clip == fallbackRadioTrack && radioSource.isPlaying)
                return;

            // Cancel any pending guard
            if (radioFirstPassGuard != null)
            {
                StopCoroutine(radioFirstPassGuard);
                radioFirstPassGuard = null;
            }
            if (radioEndGuard != null)
            {
                StopCoroutine(radioEndGuard);
                radioEndGuard = null;
            }

            isFallbackActive = true;
            currentRadioChannel = -1;
            ClearSubtitle();

            // Switch to fallback
            if (radioSource.isPlaying) radioSource.Stop();

            radioSource.clip = fallbackRadioTrack;
            radioSource.loop = false; // never loop
            if (radioSource.volume <= 0.01f)
            {
                Debug.LogWarning("[AudioManager] Radio source volume is very low: " + radioSource.volume);
                radioSource.volume = 0.5f;
            }

            radioSource.Play();

            if (!radioSource.isPlaying)
                Debug.LogError("[AudioManager] Failed to play fallback track!");
            else
                Debug.Log("[AudioManager] Playing fallback radio track (no-loop).");
        }

        private IEnumerator ClearRadioWhenEnded(AudioClip clip, string channelName, int startVersion)
        {
            // Wait until scheduled end stops playback, unless a newer start superseded
            while (radioSource != null && radioSource.isPlaying && radioPlayVersion == startVersion)
                yield return null;

            if (radioSource != null && radioPlayVersion == startVersion)
            {
                // Mark this clip as consumed for today to prevent any replay
                radioBannedTracksForToday.Add(GetTrackKey(clip, channelName));

                // Fully clear so later accidental triggers can't resume
                radioSource.Stop();
                radioSource.clip = null;

                Debug.Log($"[AudioManager] Radio '{channelName}' finished {clip.name} for today → cleared & banned for the day.");
            }

            radioEndGuard = null;
        }

        private void UpdateSubtitles()
        {
            if (subtitleDisplay == null || TimeManager.Instance == null) return;
            if (currentRadioChannel < 0 || currentRadioChannel >= radioChannels.Length) return;

            var channel = radioChannels[currentRadioChannel];
            int currentDay = Mathf.Clamp(TimeManager.Instance.currentDay, 0, channel.days.Length - 1);
            var day = channel.days[currentDay];

            if (day.subtitles == null || day.subtitles.Count == 0) return;

            // NEW: looping channels track clip time
            float t = GetRadioPlaybackTime(channel);

            foreach (var sub in day.subtitles)
            {
                if (t >= sub.startTime && t <= sub.endTime)
                {
                    if (activeSubtitle != sub) ShowSubtitle(sub);
                    return;
                }
            }

            if (activeSubtitle != null)
                ClearSubtitle();
        }


        private void ShowSubtitle(SubtitleData sub)
        {
            if (subtitleDisplay == null) return;
            subtitleDisplay.text = sub.text;

            if (ColorUtility.TryParseHtmlString(sub.hexColor, out Color color))
                subtitleDisplay.color = color;

            activeSubtitle = sub;
        }

        private void ClearSubtitle()
        {
            if (subtitleDisplay != null) subtitleDisplay.text = "";
            activeSubtitle = null;
        }

        private void LoadAllSubtitles()
        {
            foreach (var channel in radioChannels)
            {
                if (channel.days == null) continue;

                foreach (var day in channel.days)
                {
                    if (day?.subtitleJson != null)
                    {
                        try
                        {
                            day.subtitles = JsonUtility.FromJson<SubtitleList>(day.subtitleJson.text).subtitles;
                        }
                        catch (System.Exception e)
                        {
                            Debug.LogWarning($"[AudioManager] Failed to load subtitles: {e.Message}");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Preload all channels' clips for the given day so playback starts instantly.
        /// Works for non-streaming clips (LoadAudioData). Streaming clips may no-op.
        /// </summary>
        private void PreloadRadioForDay(int day)
        {
            if (radioChannels == null || radioChannels.Length == 0) return;

            int requests = 0;
            foreach (var ch in radioChannels)
            {
                if (ch?.days == null) continue;
                if (day < 0 || day >= ch.days.Length) continue;

                var clip = ch.days[day]?.track;
                if (clip == null) continue;

                if (clip.loadState == AudioDataLoadState.Unloaded)
                {
                    if (clip.LoadAudioData())
                        requests++;
                }
            }

            lastPreloadedDay = day;
            if (requests > 0)
                Debug.Log($"[AudioManager] Preloading radio clips for Day {day} (requested {requests} loads).");
        }

        #endregion

        #region One-shot & Music

        public void PlaySFX(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                // One-shots never loop by design
                sfxSource.PlayOneShot(clip);
            }
        }

        public void PlayMusic(AudioClip clip, bool loopIgnored = false, float fadeTimeIgnored = 0f)
        {
            if (musicSource == null || clip == null) return;

            // No double-play: don't restart same track if already running
            if (musicSource.isPlaying && musicSource.clip == clip)
            {
                Debug.Log("[AudioManager] Music already playing correct track, skipping restart.");
                return;
            }

            musicSource.clip = clip;
            musicSource.loop = false; // enforce no-loop
            musicSource.Play();
        }

        public void StopMusic(float fadeTimeIgnored = 0f)
        {
            if (musicSource == null) return;
            musicSource.Stop();
        }

        #endregion

        #region Volume

        public void SetMasterVolume(float volume) => SetVolume(MASTER_VOLUME_PARAM, MASTER_VOLUME_KEY, volume);
        public void SetMusicVolume(float volume) { SetVolume(MUSIC_VOLUME_PARAM, MUSIC_VOLUME_KEY, volume); if (musicSource != null) musicSource.volume = volume; }
        public void SetSFXVolume(float volume) { SetVolume(SFX_VOLUME_PARAM, SFX_VOLUME_KEY, volume); if (sfxSource != null) sfxSource.volume = volume; }
        public void SetAmbientVolume(float volume) { SetVolume(AMBIENT_VOLUME_PARAM, AMBIENT_VOLUME_KEY, volume); if (ambientSource != null) ambientSource.volume = volume; }
        public void SetRadioVolume(float volume) { SetVolume(RADIO_VOLUME_PARAM, RADIO_VOLUME_KEY, volume); if (radioSource != null) radioSource.volume = volume; }

        public float GetVolume(string key) => PlayerPrefs.GetFloat(key, 1.0f);

        private void SetVolume(string mixerParam, string prefsKey, float linearVolume)
        {
            linearVolume = Mathf.Clamp01(linearVolume);
            PlayerPrefs.SetFloat(prefsKey, linearVolume);
            PlayerPrefs.Save();

            float dbVolume = linearVolume > 0.0001f ? 20f * Mathf.Log10(linearVolume) : -80f;
            if (audioMixer != null)
                audioMixer.SetFloat(mixerParam, dbVolume);
        }

        private void LoadVolumeSettings()
        {
            SetMasterVolume(PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1.0f));
            SetMusicVolume(PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1.0f));
            SetSFXVolume(PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1.0f));
            SetAmbientVolume(PlayerPrefs.GetFloat(AMBIENT_VOLUME_KEY, 1.0f));
            SetRadioVolume(PlayerPrefs.GetFloat(RADIO_VOLUME_KEY, 1.0f));
        }

        #endregion

        #region Time & Guard Helpers

        private float GetDayProgressSafe()
        {
            var tm = TimeManager.Instance;
            if (tm == null) return 0f;
            float denom = tm.realSecondsPerDay > 0f ? tm.realSecondsPerDay : 1f;
            return Mathf.Clamp01(tm.currentSeconds / denom);
        }

        private float GetRealSecondsPerDaySafe()
        {
            var tm = TimeManager.Instance;
            return tm != null ? Mathf.Max(0f, tm.realSecondsPerDay) : 0f;
        }

        private float GetCurrentDaySecondsSafe()
        {
            return GetDayProgressSafe() * GetRealSecondsPerDaySafe();
        }

        // NEW ============================================
        private float GetRadioPlaybackTime(RadioChannel ch)
        {
            if (ch == null || !ch.alwaysLoop)
                return GetCurrentDaySecondsSafe(); // non-looping channels use day time

            if (radioSource == null || radioSource.clip == null)
                return 0f;

            return radioSource.time; // looping channels use clip time
        }
        // ================================================


        /// <summary>
        /// Returns true if we are still within today's play window for this clip, and out=offset seconds into the clip.
        /// No modulo; if the day time exceeded the clip length, it's expired for today.
        /// </summary>
        private bool IsRadioWindowOpen(AudioClip clip, out float offset, RadioChannel ch = null)
        {
            offset = 0f;
            if (clip == null) return false;

            float len = clip.length;
            if (len <= 0f) return false;

            float daySec = GetCurrentDaySecondsSafe();

            // NEW: looping channels always start; looping handles the rest
            if (ch != null && ch.alwaysLoop)
            {
                offset = Mathf.Clamp(daySec, 0f, len - 0.0001f);
                return true;
            }

            // Original logic
            if (daySec >= len) return false;

            offset = Mathf.Clamp(daySec, 0f, len - 0.0001f);
            return true;
        }


        private void ClearRadioSourceClip()
        {
            if (radioSource == null) return;
            radioSource.Stop();
            radioSource.clip = null;
        }

        private void RefreshBanSetForDay()
        {
            int cd = TimeManager.Instance != null ? TimeManager.Instance.currentDay : -1;
            if (cd != bannedTracksDayIndex)
            {
                radioBannedTracksForToday.Clear();
                bannedTracksDayIndex = cd;

                // NEW: stop looping channels automatically at midnight
                if (radioSource != null && radioSource.loop)
                    radioSource.Stop();

                if (radioFirstPassGuard != null)
                {
                    StopCoroutine(radioFirstPassGuard);
                    radioFirstPassGuard = null;
                }
                if (radioEndGuard != null)
                {
                    StopCoroutine(radioEndGuard);
                    radioEndGuard = null;
                }
                Debug.Log("[AudioManager] New day detected: cleared per-day radio bans.");
            }
        }

        private bool IsTrackBannedToday(AudioClip clip, string channelName)
        {
            RefreshBanSetForDay();
            string key = GetTrackKey(clip, channelName);
            return radioBannedTracksForToday.Contains(key);
        }

        private string GetTrackKey(AudioClip clip, string channelName)
        {
            int day = TimeManager.Instance != null ? TimeManager.Instance.currentDay : -1;
            int id = clip != null ? clip.GetInstanceID() : 0;
            return $"{day}|{channelName}|{id}";
        }

        #endregion

        // ------------------------------------------------------------------
        //                      Spawn-Zone Hazard (Persistent Loop)
        // ------------------------------------------------------------------

        [Header("Spawn-Zone Hazard (Persistent Loop)")]
        [Tooltip("Looped clip that plays while enemies are inside the DailyStartSpawn radius.")]
        [SerializeField] private AudioClip spawnZoneHazardLoop;
        [Range(0f, 1f)][SerializeField] private float spawnZoneVolume = 0.8f;

        private AudioSource hazardSource;               // dedicated, non-spatial, persistent (child of this GO)
        private int hazardRefs = 0;                     // how many squads are requesting the loop
        private Coroutine hazardSimulatedStopRoutine;   // scheduled stop after simulated exit

        /// <summary>True while the hazard loop is currently active.</summary>
        public bool IsHazardActive => hazardSource != null && hazardSource.isPlaying;

        /// <summary>Increment reference and start the persistent loop if not already active.</summary>
        public void RequestSpawnZoneHazardStart()
        {
            hazardRefs++;
            if (!IsHazardActive) StartHazardNow(null, null);
        }

        /// <summary>Decrement reference and stop the loop when it reaches zero.</summary>
        public void RequestSpawnZoneHazardStop()
        {
            hazardRefs = Mathf.Max(0, hazardRefs - 1);
            if (hazardRefs == 0 && IsHazardActive) StopHazardNow();
        }

        /// <summary>
        /// While leaving a scene inside the inner radius, schedule a stop after the predicted exit time.
        /// Safe to call repeatedly; the last call wins.
        /// </summary>
        public void MarkHazardSimulatedExitInSeconds(float secondsFromNow)
        {
            if (!IsHazardActive) return;
            secondsFromNow = Mathf.Clamp(secondsFromNow, 0f, 30f);

            if (hazardSimulatedStopRoutine != null) StopCoroutine(hazardSimulatedStopRoutine);
            hazardSimulatedStopRoutine = StartCoroutine(HazardStopAfterDelay(secondsFromNow));
        }

        /// <summary>Optionally start the loop with an explicit clip/volume override (nulls = use inspector values).</summary>
        public void PlayHazardLoop(AudioClip clipOverride = null, float? volumeOverride = null, bool restartIfSame = false)
        {
            StartHazardNow(clipOverride, volumeOverride, restartIfSame);
            hazardRefs = Mathf.Max(hazardRefs, 1); // ensure at least one ref if called directly
        }

        /// <summary>Force stop immediately (clears any scheduled stop).</summary>
        public void StopHazardLoop()
        {
            hazardRefs = 0;
            StopHazardNow();
        }

        // -------- internals --------

        private void EnsureHazardSource()
        {
            if (hazardSource != null) return;

            var child = new GameObject("HazardLoop (AudioManager)");
            child.transform.SetParent(transform, false);

            hazardSource = child.AddComponent<AudioSource>();
            hazardSource.playOnAwake = false;
            hazardSource.loop = true;
            hazardSource.spatialBlend = 0f; // 2D
            hazardSource.volume = spawnZoneVolume;

            // If you route via mixer groups, you can set outputAudioMixerGroup here (optional).
        }

        private void StartHazardNow(AudioClip clipOverride = null, float? volumeOverride = null, bool restartIfSame = false)
        {
            EnsureHazardSource();

            var clip = clipOverride != null ? clipOverride : spawnZoneHazardLoop;
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] spawnZoneHazardLoop not assigned.");
                return;
            }

            if (hazardSource.isPlaying && hazardSource.clip == clip && !restartIfSame)
                return;

            hazardSource.clip = clip;
            hazardSource.volume = Mathf.Clamp01(volumeOverride.HasValue ? volumeOverride.Value : spawnZoneVolume);
            hazardSource.loop = true;
            hazardSource.Play();
        }

        private void StopHazardNow()
        {
            if (hazardSimulatedStopRoutine != null)
            {
                StopCoroutine(hazardSimulatedStopRoutine);
                hazardSimulatedStopRoutine = null;
            }

            if (hazardSource != null)
            {
                hazardSource.Stop();
                hazardSource.clip = null;
            }
        }

        private IEnumerator HazardStopAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            hazardRefs = 0;
            StopHazardNow();
        }
    }

    #region Radio Classes

    [System.Serializable]
    public class SubtitleData
    {
        public float startTime;
        public float endTime;
        public string text;
        public string hexColor = "#FFFFFF";
    }

    [System.Serializable]
    public class ChannelDay
    {
        public AudioClip track;
        public TextAsset subtitleJson;
        [HideInInspector] public List<SubtitleData> subtitles;
    }

    [System.Serializable]
    public class RadioChannel
    {
        public string name;
        public ChannelDay[] days; // Index = day number

        [Header("Loop Mode")]
        [Tooltip("If enabled, the track for each day on this channel will loop continuously, starting at the time-of-day synced offset.")]
        public bool alwaysLoop = false;
    }


    [System.Serializable]
    public class SubtitleList
    {
        public List<SubtitleData> subtitles;
    }

    #endregion
}
