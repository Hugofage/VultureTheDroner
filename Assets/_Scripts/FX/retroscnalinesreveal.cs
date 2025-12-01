using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class retroscnalinesreveal : MonoBehaviour
{
    [Header("Listen To")]
    [SerializeField] private CodeRedemptionUI source;

    [Header("Image Pool")]
    [SerializeField] private bool useResourcesFolder = true;
    [SerializeField] private string resourcesFolder = "RevealImages"; // under Assets/Resources
    [SerializeField] private List<Sprite> imagePool = new List<Sprite>();

    [Header("Output (single text object)")]
    [SerializeField] private Image targetImage;
    [SerializeField] private TextMeshProUGUI targetText;
    [SerializeField] private string successMessage = "ACCESS GRANTED";

    [Header("People Data (single TextAsset with sections)")]
    [SerializeField] private TextAsset peopleDataText; // INI-like sections

    [Header("SFX")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip successSfx;
    [SerializeField] private AudioClip perLineTickSfx; // optional

    [Header("Scanline Reveal Settings")]
    [SerializeField, Range(1, 32)] private int lineHeight = 2;
    [SerializeField] private float lineInterval = 0.01f;
    [SerializeField] private bool clearOnStart = true;

    private Texture2D _workTex;
    private Sprite _workingSprite;
    private bool _isRevealing;

    // Lists populated from the single text file
    private readonly List<string> _names = new List<string>();
    private readonly List<string> _ranks = new List<string>();
    private readonly List<string> _dobs = new List<string>();
    private readonly List<string> _cities = new List<string>();

    // ✅ enum must be at class scope (NOT inside a method)
    private enum Section { None, Names, Ranks, DatesOfBirth, Cities }

    private void Reset()
    {
#if UNITY_2023_1_OR_NEWER
        if (!source) source = FindFirstObjectByType<CodeRedemptionUI>();
        if (!targetImage) targetImage = FindFirstObjectByType<Image>();
        if (!targetText) targetText = FindFirstObjectByType<TextMeshProUGUI>();
        if (!audioSource) audioSource = FindFirstObjectByType<AudioSource>();
#else
        if (!source) source = FindObjectOfType<CodeRedemptionUI>();
        if (!targetImage) targetImage = FindObjectOfType<Image>();
        if (!targetText) targetText = FindObjectOfType<TextMeshProUGUI>();
        if (!audioSource) audioSource = FindObjectOfType<AudioSource>();
#endif
    }

    private void OnEnable()
    {
        if (clearOnStart)
        {
            if (targetImage) targetImage.sprite = null;
            if (targetText) targetText.text = string.Empty;
        }

        EnsurePoolsLoaded();

        if (source) source.onRedeemSuccess.AddListener(HandleSuccess);
        else Debug.LogWarning("[retroscnalinesreveal] No CodeRedemptionUI source assigned.");
    }

    private void OnDisable()
    {
        if (source) source.onRedeemSuccess.RemoveListener(HandleSuccess);
    }

    private void EnsurePoolsLoaded()
    {
        // Images
        if (useResourcesFolder)
        {
            var loaded = Resources.LoadAll<Sprite>(resourcesFolder);
            if (loaded != null && loaded.Length > 0) imagePool = new List<Sprite>(loaded);
            else Debug.LogWarning("[retroscnalinesreveal] No sprites found in Resources/" + resourcesFolder + ".");
        }

        // People data (one file with sections)
        _names.Clear(); _ranks.Clear(); _dobs.Clear(); _cities.Clear();

        if (peopleDataText && !string.IsNullOrEmpty(peopleDataText.text))
        {
            ParseSectionedLists(peopleDataText.text,
                out var names, out var ranks, out var dobs, out var cities);

            _names.AddRange(names);
            _ranks.AddRange(ranks);
            _dobs.AddRange(dobs);
            _cities.AddRange(cities);
        }
        else
        {
            Debug.LogWarning("[retroscnalinesreveal] No people data TextAsset assigned or it's empty.");
        }
    }

    // Parse an INI-like blob into 4 lists
    private static void ParseSectionedLists(
        string blob,
        out List<string> names,
        out List<string> ranks,
        out List<string> dobs,
        out List<string> cities)
    {
        names = new List<string>();
        ranks = new List<string>();
        dobs = new List<string>();
        cities = new List<string>();

        Section current = Section.None;

        var lines = blob.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (string.IsNullOrEmpty(line)) continue;

            // allow ; or # comments
            if (line.StartsWith(";") || line.StartsWith("#")) continue;

            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                var header = line.Substring(1, line.Length - 2).Trim();
                current = header switch
                {
                    "Names" => Section.Names,
                    "Ranks" => Section.Ranks,
                    "DatesOfBirth" => Section.DatesOfBirth,
                    "Cities" => Section.Cities,
                    _ => Section.None
                };
                continue;
            }

            // content line
            switch (current)
            {
                case Section.Names: names.Add(line); break;
                case Section.Ranks: ranks.Add(line); break;
                case Section.DatesOfBirth: dobs.Add(line); break;
                case Section.Cities: cities.Add(line); break;
            }
        }
    }

    // Hook this in the Inspector: CodeRedemptionUI.onRedeemSuccess -> HandleSuccess
    public void HandleSuccess(int payout)
    {
        if (_isRevealing) return;
        StartCoroutine(SuccessSequence(payout));
    }

    private IEnumerator SuccessSequence(int payout)
    {
        _isRevealing = true;

        // Build the full single text output
        string profile = BuildRandomProfileString();

        if (targetText)
        {
            var msg = string.IsNullOrEmpty(successMessage)
                ? ("+" + payout)
                : (successMessage + "  +" + payout);

            targetText.text = string.IsNullOrEmpty(profile) ? msg : (profile + "\n\n" + msg);
        }

        // Pick random image
        Sprite chosen = null;
        if (imagePool != null && imagePool.Count > 0)
            chosen = imagePool[UnityEngine.Random.Range(0, imagePool.Count)];

        if (targetImage && chosen)
            yield return StartCoroutine(RevealImageTopToBottom(chosen));
        else if (!chosen)
            Debug.LogWarning("[retroscnalinesreveal] No image available to reveal.");

        // ✅ Play success AFTER the image has fully drawn (or immediately if there was nothing to reveal)
        if (audioSource && successSfx) audioSource.PlayOneShot(successSfx);

        _isRevealing = false;
    }

    private string BuildRandomProfileString()
    {
        if (_names.Count == 0 && _ranks.Count == 0 && _dobs.Count == 0 && _cities.Count == 0)
            return string.Empty;

        string name = _names.Count > 0 ? _names[UnityEngine.Random.Range(0, _names.Count)] : "—";
        string rank = _ranks.Count > 0 ? _ranks[UnityEngine.Random.Range(0, _ranks.Count)] : "—";
        string dob = _dobs.Count > 0 ? _dobs[UnityEngine.Random.Range(0, _dobs.Count)] : "—";
        string city = _cities.Count > 0 ? _cities[UnityEngine.Random.Range(0, _cities.Count)] : "—";

        return $"<b>{name}</b>\nRank: {rank}\nDOB: {dob}\nCity: {city}";
    }

    private IEnumerator RevealImageTopToBottom(Sprite sourceSprite)
    {
        Texture2D srcTex = sourceSprite.texture;
        if (srcTex == null)
        {
            Debug.LogWarning("[retroscnalinesreveal] No source texture on sprite.");
            yield break;
        }

        Rect sr = sourceSprite.rect;
        int w = Mathf.RoundToInt(sr.width);
        int h = Mathf.RoundToInt(sr.height);
        int ox = Mathf.RoundToInt(sr.x);
        int oy = Mathf.RoundToInt(sr.y);

        if (_workTex != null) { Destroy(_workTex); _workTex = null; }
        _workTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        _workTex.wrapMode = TextureWrapMode.Clamp;
        _workTex.filterMode = srcTex.filterMode;

        var clear = new Color32[w * h];
        for (int i = 0; i < clear.Length; i++) clear[i] = new Color32(0, 0, 0, 0);
        _workTex.SetPixels32(clear);
        _workTex.Apply(false);

        if (_workingSprite != null) { Destroy(_workingSprite); _workingSprite = null; }
        _workingSprite = Sprite.Create(_workTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), sourceSprite.pixelsPerUnit);
        targetImage.sprite = _workingSprite;
        targetImage.preserveAspect = true;
        if (targetImage.color.a < 1f) targetImage.color = new Color(targetImage.color.r, targetImage.color.g, targetImage.color.b, 1f);

        int y = h - 1; // start at top
        while (y >= 0)
        {
            int chunkHeight = Mathf.Min(lineHeight, y + 1);
            int copyY = oy + y - (chunkHeight - 1);

            Color[] strip;
            try
            {
                strip = srcTex.GetPixels(ox, copyY, w, chunkHeight);
            }
            catch (UnityException e)
            {
                Debug.LogError("[retroscnalinesreveal] Texture must be Read/Write Enabled in import settings.\n" + e.Message);
                yield break;
            }

            _workTex.SetPixels(0, y - (chunkHeight - 1), w, chunkHeight, strip);
            _workTex.Apply(false);

            if (audioSource && perLineTickSfx) audioSource.PlayOneShot(perLineTickSfx, 0.2f);

            y -= chunkHeight;
            if (lineInterval > 0f) yield return new WaitForSeconds(lineInterval);
            else yield return null;
        }
    }
}
