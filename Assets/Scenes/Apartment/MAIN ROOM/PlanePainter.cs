using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using DRONER.Managers; // TimeManager

/// <summary>
/// UV painter for a mesh with a Collider.
/// - Overlay Mode (recommended): paints into a second transparent material so the base texture remains visible.
/// - Single-Material Mode: clones the base texture into a new paintable Texture2D and draws on it.
/// - RAM cache keeps drawings between scenes in the same run; PNG hits disk only when TimeManager saves.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PlanePainter : MonoBehaviour
{
    [Header("Mode")]
    [Tooltip("If ON (recommended), use a separate transparent overlay material on this Renderer so the base texture remains visible.")]
    [SerializeField] private bool useOverlayMaterial = true;

    [Header("Target Material Slot")]
    [SerializeField] private Renderer targetRenderer = null;
    [SerializeField] private int materialIndex = 0;

    [Header("Texture Property")]
    [Tooltip("Slot to paint into. Built-in: _MainTex | URP Lit: _BaseMap | Unlit/Transparent: _MainTex/_BaseMap")]
    [SerializeField] private string textureProperty = "_MainTex";

    [Header("Texture Settings (when creating a new texture)")]
    [SerializeField] private Vector2Int textureSize = new Vector2Int(1024, 1024);
    [Tooltip("Unique id per paintable object (used in cache + filename).")]
    [SerializeField] private string painterId = "Painter_01";

    [Header("Single-Material Mode")]
    [Tooltip("When NOT using overlay, try to start by cloning the existing texture so the plane doesn't go black.")]
    [SerializeField] private bool cloneExistingTextureOnStart = true;

    [Header("Brush")]
    [Min(1)][SerializeField] private int brushRadius = 10;
    [Range(0f, 1f)][SerializeField] private float brushOpacity = 1f;
    [SerializeField] private Color brushColor = Color.black;

    [Header("Input")]
    [SerializeField] private bool paintWithLeftMouse = true;
    [SerializeField] private bool continuousPaint = true; // hold to paint

    // runtime
    private Texture2D _paintTex;
    private Collider _collider;
    private Camera _cam;

    // slot is provided by TimeManager events (defaults to Save1 until events fire)
    private string _slotId = "Save1";

    // session cache (persist for app run; cleared on app exit)
    private static readonly Dictionary<string, Texture2D> s_Cache = new Dictionary<string, Texture2D>();

    private string SceneName => SceneManager.GetActiveScene().name;
    private string CacheKey => $"{_slotId}__{SceneName}__{painterId}";
    private string DirPath => Path.Combine(Application.persistentDataPath, "PaintLayers", _slotId, SceneName);
    private string FilePath => Path.Combine(DirPath, $"{painterId}.png");

    // ---------------- Unity ----------------
    private void Awake()
    {
        if (!targetRenderer) targetRenderer = GetComponent<Renderer>();
        _collider = GetComponent<Collider>();
        _cam = Camera.main;
    }

    private void OnEnable()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnBeforeDaySave += HandleBeforeDaySave;
            TimeManager.Instance.OnAfterDayLoad += HandleAfterDayLoad;
        }

        EnsureTextureReadyOrLoad();
        ApplyTextureToMaterial();
    }

    private void OnDisable()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnBeforeDaySave -= HandleBeforeDaySave;
            TimeManager.Instance.OnAfterDayLoad -= HandleAfterDayLoad;
        }
    }

    private void Update()
    {
        if (!paintWithLeftMouse) return;

        bool wantsPaint = continuousPaint ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
        if (!wantsPaint) return;

        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out var hit, Mathf.Infinity))
        {
            if (hit.collider == _collider)
                PaintAtUV(hit.textureCoord);
        }
    }

    // ------------- TimeManager integration -------------
    private void HandleBeforeDaySave(string slotFromTM)
    {
        if (!string.IsNullOrEmpty(slotFromTM))
            _slotId = slotFromTM;
        SaveToDisk(); // Only TM-triggered saves hit disk
    }

    private void HandleAfterDayLoad(string slotFromTM)
    {
        if (!string.IsNullOrEmpty(slotFromTM))
            _slotId = slotFromTM;

        EnsureTextureReadyOrLoad();
        ApplyTextureToMaterial();
    }

    // ------------- Public helpers (optional) -------------
    public void SetSlotId(string slotId)
    {
        if (string.IsNullOrEmpty(slotId)) return;
        _slotId = slotId;
        EnsureTextureReadyOrLoad();
        ApplyTextureToMaterial();
    }

    public void ClearForNewGame()
    {
        if (s_Cache.ContainsKey(CacheKey))
            s_Cache.Remove(CacheKey);

        try { if (File.Exists(FilePath)) File.Delete(FilePath); }
        catch (Exception e) { Debug.LogError($"[PlanePainter:{painterId}] ClearForNewGame delete failed: {e}"); }

        CreateStartingTexture(); // fresh (overlay: transparent; single: clone or blank)
        ApplyTextureToMaterial();
    }

    // ---------------- Save / Load ----------------
    private void SaveToDisk()
    {
        if (_paintTex == null) return;
        try
        {
            if (!Directory.Exists(DirPath))
                Directory.CreateDirectory(DirPath);
            File.WriteAllBytes(FilePath, _paintTex.EncodeToPNG());
            s_Cache[CacheKey] = _paintTex; // keep RAM fresh
        }
        catch (Exception e) { Debug.LogError($"[PlanePainter:{painterId}] Save failed: {e}"); }
    }

    private void EnsureTextureReadyOrLoad()
    {
        // 1) RAM cache first
        if (s_Cache.TryGetValue(CacheKey, out var cached) && cached != null)
        {
            _paintTex = cached;
            return;
        }

        // 2) Disk (if TM previously saved)
        if (TryLoadFromDisk(out var diskTex))
        {
            _paintTex = diskTex;
            s_Cache[CacheKey] = _paintTex;
            return;
        }

        // 3) Create starting texture (overlay: transparent; single: try clone base)
        CreateStartingTexture();
        s_Cache[CacheKey] = _paintTex;
    }

    private bool TryLoadFromDisk(out Texture2D loaded)
    {
        loaded = null;
        try
        {
            if (!File.Exists(FilePath)) return false;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(File.ReadAllBytes(FilePath), markNonReadable: false))
            {
                loaded = tex;
                return true;
            }
        }
        catch (Exception e) { Debug.LogError($"[PlanePainter:{painterId}] Load failed: {e}"); }
        return false;
    }

    /// <summary>Create the initial paint texture according to mode.</summary>
    private void CreateStartingTexture()
    {
        // Overlay → start fully transparent so base shows through
        if (useOverlayMaterial)
        {
            _paintTex = NewBlankTex(textureSize.x, textureSize.y, transparent: true);
            return;
        }

        // Single material mode:
        // Attempt to clone the existing material texture so nothing goes black.
        Texture baseTex = GetCurrentMaterialTexture();
        if (cloneExistingTextureOnStart && baseTex != null)
        {
            // Create the paint target with same size as source
            _paintTex = NewBlankTex(baseTex.width, baseTex.height, transparent: false);

            bool copied = false;

            // Try GPU copy first (works even if source isn't readable)
            try
            {
                Graphics.CopyTexture(baseTex, _paintTex);
                copied = true;
            }
            catch
            {
                copied = false;
            }

            if (!copied)
            {
                // Fallback to CPU copy (only if source is a readable Texture2D)
                var base2D = baseTex as Texture2D;
                if (base2D != null)
                {
                    try
                    {
                        var colors = base2D.GetPixels(0, 0, base2D.width, base2D.height);
                        _paintTex.SetPixels(0, 0, base2D.width, base2D.height, colors);
                        _paintTex.Apply();
                        copied = true;
                    }
                    catch
                    {
                        Debug.LogWarning($"[PlanePainter:{painterId}] CPU clone failed (likely not readable). Starting white.");
                        _paintTex = NewBlankTex(textureSize.x, textureSize.y, transparent: false);
                    }
                }
                else
                {
                    Debug.LogWarning($"[PlanePainter:{painterId}] Source texture is not Texture2D; starting white.");
                    _paintTex = NewBlankTex(textureSize.x, textureSize.y, transparent: false);
                }
            }
        }
        else
        {
            // No base or cloning disabled → start opaque white so it's not black
            _paintTex = NewBlankTex(textureSize.x, textureSize.y, transparent: false);
        }
    }

    private Texture2D NewBlankTex(int w, int h, bool transparent)
    {
        var tex = new Texture2D(Mathf.Max(2, w), Mathf.Max(2, h), TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color fill = transparent ? new Color(0, 0, 0, 0) : Color.white;
        var arr = new Color[tex.width * tex.height];
        for (int i = 0; i < arr.Length; i++) arr[i] = fill;
        tex.SetPixels(arr);
        tex.Apply();
        return tex;
    }

    private Texture GetCurrentMaterialTexture()
    {
        if (!targetRenderer) return null;
        var mats = targetRenderer.sharedMaterials; // read-only reference is fine
        if (materialIndex < 0 || materialIndex >= mats.Length) return null;
        var mat = mats[materialIndex];
        return mat ? mat.GetTexture(textureProperty) : null;
    }

    private void ApplyTextureToMaterial()
    {
        if (!targetRenderer) return;

        var mats = targetRenderer.materials; // instance array we can modify
        if (materialIndex < 0 || materialIndex >= mats.Length)
        {
            Debug.LogWarning($"[PlanePainter:{painterId}] materialIndex {materialIndex} out of range.");
            return;
        }

        if (_paintTex == null) EnsureTextureReadyOrLoad();
        mats[materialIndex].SetTexture(textureProperty, _paintTex);
        targetRenderer.materials = mats;
    }

    // ---------------- Painting ----------------
    private void PaintAtUV(Vector2 uv)
    {
        if (_paintTex == null) return;

        int px = Mathf.RoundToInt(uv.x * (_paintTex.width - 1));
        int py = Mathf.RoundToInt(uv.y * (_paintTex.height - 1));

        int r = Mathf.Max(1, brushRadius);
        int rSqr = r * r;

        int x0 = Mathf.Clamp(px - r, 0, _paintTex.width - 1);
        int x1 = Mathf.Clamp(px + r, 0, _paintTex.width - 1);
        int y0 = Mathf.Clamp(py - r, 0, _paintTex.height - 1);
        int y1 = Mathf.Clamp(py + r, 0, _paintTex.height - 1);

        int w = x1 - x0 + 1;
        int h = y1 - y0 + 1;

        Color[] block = _paintTex.GetPixels(x0, y0, w, h);

        float opacity = Mathf.Clamp01(brushOpacity);
        Color src = brushColor; src.a *= opacity;

        for (int by = 0; by < h; by++)
        {
            for (int bx = 0; bx < w; bx++)
            {
                int sx = x0 + bx;
                int sy = y0 + by;

                int dx = sx - px;
                int dy = sy - py;
                if (dx * dx + dy * dy > rSqr) continue;

                int i = by * w + bx;
                Color dst = block[i];

                // Standard alpha blend
                float a = src.a;
                block[i] = new Color(
                    src.r * a + dst.r * (1f - a),
                    src.g * a + dst.g * (1f - a),
                    src.b * a + dst.b * (1f - a),
                    Mathf.Clamp01(dst.a + a * (1f - dst.a))
                );
            }
        }

        _paintTex.SetPixels(x0, y0, w, h, block);
        _paintTex.Apply(false, false);

        s_Cache[CacheKey] = _paintTex;
    }
}
