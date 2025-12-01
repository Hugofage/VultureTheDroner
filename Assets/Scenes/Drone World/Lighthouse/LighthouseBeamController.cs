using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class LighthouseBeamController : MonoBehaviour
{
    [Header("Assign (auto-fills if empty)")]
    public Light spot;                 // Spot Light under this head (type = Spot)
    public MeshFilter coneMesh;        // MeshFilter on the cone
    public Renderer coneRenderer;      // Renderer on the cone
    [Tooltip("Camera that renders your LOW-RES retro RT. If null, uses Camera.main.")]
    public Camera targetCamera;

    [Header("Sweep")]
    [Range(0f, 20f)] public float rpm = 3f;
    public bool rotateInEditMode = false;

    [Header("Beam Length (visible)")]
    [Tooltip("You don't need map-wide. 120–250 m usually looks 'infinite' in fog.")]
    public float desiredLength = 150f;

    [Header("Auto Clamp (optional)")]
    public bool clampToGeometry = true;
    public LayerMask geometryMask = ~0;
    public float geometryMargin = 0.5f;

    public bool clampToFog = true;
    [Range(0.005f, 0.1f)] public float fogVisibility = 0.02f; // 2% transmittance

    [Header("Option 2: Min on-screen pixel width (anti-pop)")]
    public bool enforceMinPixelWidth = true;
    [Tooltip("Minimum on-screen width at any sampled point along the beam, in pixels.")]
    [Range(0.5f, 4f)] public float minPixelWidth = 1.5f;
    [Tooltip("How fast we approach the new widen factor (higher = snappier).")]
    [Range(1f, 30f)] public float widenSmoothing = 10f;
    [Tooltip("Hard cap on widen factor (safety).")]
    [Range(1f, 6f)] public float maxWidenFactor = 3f;
    [Tooltip("Deadband around the threshold to reduce oscillation.")]
    [Range(0f, 0.5f)] public float hysteresisPx = 0.15f;
    [Tooltip("Reduces color intensity when widened to keep brightness steady.")]
    public bool energyCompensate = true;

    // Internals
    MaterialPropertyBlock _mpb;
    Color _baseBeamColor = Color.white;
    bool _haveBaseColor = false;
    float _currentWidenFactor = 1f;

    void OnValidate()
    {
        desiredLength = Mathf.Max(0.5f, desiredLength);
        geometryMargin = Mathf.Max(0f, geometryMargin);
        minPixelWidth = Mathf.Max(0.25f, minPixelWidth);
        maxWidenFactor = Mathf.Max(1f, maxWidenFactor);
        widenSmoothing = Mathf.Max(1f, widenSmoothing);
    }

    void TryAutoAssign()
    {
        if (!spot)
        {
            var l = GetComponentInChildren<Light>(true);
            if (l && l.type == LightType.Spot) spot = l;
        }
        if (!coneMesh) coneMesh = GetComponentInChildren<MeshFilter>(true);
        if (!coneRenderer) coneRenderer = coneMesh ? coneMesh.GetComponent<Renderer>() : null;
        if (!targetCamera) targetCamera = Camera.main;

        _mpb ??= new MaterialPropertyBlock();

        if (coneRenderer && !_haveBaseColor)
        {
            var mat = coneRenderer.sharedMaterial;
            if (mat && mat.HasProperty("_BeamColor"))
            {
                _baseBeamColor = mat.GetColor("_BeamColor");
                _haveBaseColor = true;
            }
        }
    }

    void Update()
    {
        TryAutoAssign();
        if (!spot || spot.type != LightType.Spot || !coneMesh || !coneRenderer) return;

        // Optional rotation (sweep)
        if (Application.isPlaying || rotateInEditMode)
            transform.Rotate(Vector3.up, rpm * 6f * Time.deltaTime, Space.World);

        // Base target length
        float L = Mathf.Max(0.5f, desiredLength);

        // Clamp to geometry
        Vector3 tipWS = GetTipWorldPos(out var axisWS);
        if (clampToGeometry)
        {
            if (Physics.Raycast(tipWS, axisWS, out var hit, L, geometryMask, QueryTriggerInteraction.Ignore))
                L = Mathf.Max(0.5f, hit.distance - geometryMargin);
        }

        // Clamp to fog visibility
        if (clampToFog && RenderSettings.fog)
        {
            float fogLimit = EstimateFogVisibilityDistance(RenderSettings.fogMode,
                                                           RenderSettings.fogDensity,
                                                           RenderSettings.fogStartDistance,
                                                           RenderSettings.fogEndDistance,
                                                           fogVisibility);
            if (fogLimit > 0f) L = Mathf.Min(L, fogLimit);
        }

        // Spot-angle based end radius
        float endRadius = L * Mathf.Tan(0.5f * spot.spotAngle * Mathf.Deg2Rad);

        // --- Option 2: ensure min on-screen pixel width ---
        float widenFactor = 1f;
        if (enforceMinPixelWidth && targetCamera)
        {
            widenFactor = ComputeMinPixelWidenFactor(targetCamera, tipWS, axisWS, L, endRadius, minPixelWidth, hysteresisPx);
            widenFactor = Mathf.Min(widenFactor, maxWidenFactor);

            // smooth towards target widen
            float dt = Application.isPlaying ? Time.deltaTime : 0.016f;
            float s = 1f - Mathf.Exp(-widenSmoothing * dt); // exponential smoothing
            _currentWidenFactor = Mathf.Lerp(_currentWidenFactor, widenFactor, s);
        }
        else
        {
            _currentWidenFactor = 1f;
        }

        endRadius *= _currentWidenFactor;

        // Scale the cone so local Z = L and XY radius = endRadius
        var mesh = coneMesh.sharedMesh; if (!mesh) return;
        var b = mesh.bounds; // local (unscaled)
        float origLen = Mathf.Max(b.size.z, 1e-4f);
        float origRad = Mathf.Max(Mathf.Max(b.size.x, b.size.y) * 0.5f, 1e-4f);

        float scaleZ = L / origLen;
        float scaleXY = endRadius / origRad;

        var t = coneMesh.transform;
        t.localRotation = Quaternion.identity; // aligned with head
        t.localScale = new Vector3(scaleXY, scaleXY, scaleZ);

        // Shift so the tip sits at the parent's origin
        var tipLocal = GetTipLocal(mesh);
        Vector3 tipScaledLocal = new Vector3(tipLocal.x * scaleXY, tipLocal.y * scaleXY, tipLocal.z * scaleZ);
        t.localPosition = -tipScaledLocal;

        // Push params to shader (world-space shader)
        float radiusPerMeter = Mathf.Tan(0.5f * spot.spotAngle * Mathf.Deg2Rad) * _currentWidenFactor;

        coneRenderer.GetPropertyBlock(_mpb);
        _mpb.SetVector("_TipWS", tipWS);
        _mpb.SetVector("_AxisDirWS", axisWS);
        _mpb.SetFloat("_RadiusPerMeter", radiusPerMeter);
        _mpb.SetFloat("_ConeLength", L);

        // Optional brightness compensation so widening doesn't just get brighter
        if (_haveBaseColor)
        {
            float intensityScale = energyCompensate ? (1f / _currentWidenFactor) : 1f;
            _mpb.SetColor("_BeamColor", _baseBeamColor * intensityScale);
        }

        coneRenderer.SetPropertyBlock(_mpb);
    }

    // --- screen-space measuring ---

    float ComputeMinPixelWidenFactor(Camera cam, Vector3 tipWS, Vector3 axisWS, float L, float endRadius, float minPx, float hysteresis)
    {
        // Sample a few points along the beam (quarter points + end).
        float[] sFractions = { 0.25f, 0.5f, 0.75f, 1.0f };
        float minObservedPx = float.PositiveInfinity;

        // Lateral direction perpendicular to axis & view (fallback to world up)
        Vector3 lateral = Vector3.Cross(axisWS, cam.transform.forward);
        if (lateral.sqrMagnitude < 1e-6f) lateral = Vector3.Cross(axisWS, Vector3.up);
        lateral.Normalize();

        foreach (float s in sFractions)
        {
            float z = L * s;
            float radiusAtZ = endRadius * s; // linear along cone
            Vector3 pWS = tipWS + axisWS * z;

            Vector3 scCenter = cam.WorldToScreenPoint(pWS);
            Vector3 scSide = cam.WorldToScreenPoint(pWS + lateral * radiusAtZ);

            // If behind camera, skip this sample
            if (scCenter.z <= 0f || scSide.z <= 0f) continue;

            float px = (scSide - scCenter).magnitude;
            if (px < minObservedPx) minObservedPx = px;
        }

        if (!float.IsFinite(minObservedPx)) return 1f;

        // Hysteresis: only widen if clearly below threshold; otherwise relax toward 1
        float target = 1f;
        if (minObservedPx < (minPx - hysteresis))
        {
            target = Mathf.Clamp(minPx / Mathf.Max(1e-4f, minObservedPx), 1f, maxWidenFactor);
        }
        else if (minObservedPx > (minPx + hysteresis))
        {
            target = 1f; // let smoothing bring it down
        }
        else
        {
            // within deadband: keep current factor (handled by smoothing outside)
            target = _currentWidenFactor;
        }

        return target;
    }

    // --- mesh helpers (robust to pivot/orientation) ---

    struct EndInfo { public float z; public Vector3 avg; public float avgRadius; }

    Vector3 GetTipWorldPos(out Vector3 axisDirWS)
    {
        var mesh = coneMesh.sharedMesh;
        var t = coneMesh.transform;
        if (!mesh) { axisDirWS = t.forward; return t.position; }

        var verts = mesh.vertices;
        if (verts == null || verts.Length == 0) { axisDirWS = t.forward; return t.position; }

        float minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;
        foreach (var p in verts) { if (p.z < minZ) minZ = p.z; if (p.z > maxZ) maxZ = p.z; }
        float eps = Mathf.Max(1e-4f, 0.002f * (maxZ - minZ));

        var endMin = GatherEnd(verts, minZ, eps);
        var endMax = GatherEnd(verts, maxZ, eps);

        bool tipIsMin = endMin.avgRadius <= endMax.avgRadius;
        axisDirWS = (tipIsMin ? t.forward : -t.forward).normalized;

        Vector3 tipLocal = tipIsMin ? new Vector3(endMin.avg.x, endMin.avg.y, endMin.z)
                                    : new Vector3(endMax.avg.x, endMax.avg.y, endMax.z);

        return t.TransformPoint(tipLocal);
    }

    Vector3 GetTipLocal(Mesh mesh)
    {
        var verts = mesh.vertices;
        float minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;
        foreach (var p in verts) { if (p.z < minZ) minZ = p.z; if (p.z > maxZ) maxZ = p.z; }
        float eps = Mathf.Max(1e-4f, 0.002f * (maxZ - minZ));

        var endMin = GatherEnd(verts, minZ, eps);
        var endMax = GatherEnd(verts, maxZ, eps);
        bool tipIsMin = endMin.avgRadius <= endMax.avgRadius;
        return tipIsMin ? new Vector3(endMin.avg.x, endMin.avg.y, endMin.z)
                        : new Vector3(endMax.avg.x, endMax.avg.y, endMax.z);
    }

    static EndInfo GatherEnd(IList<Vector3> verts, float targetZ, float eps)
    {
        Vector3 sum = Vector3.zero;
        float sumR = 0f;
        int count = 0;
        for (int i = 0; i < verts.Count; i++)
        {
            var p = verts[i];
            if (Mathf.Abs(p.z - targetZ) <= eps)
            {
                sum += p;
                sumR += new Vector2(p.x, p.y).magnitude;
                count++;
            }
        }
        if (count == 0) return new EndInfo { z = targetZ, avg = Vector3.zero, avgRadius = float.MaxValue };
        var avg = sum / count;
        return new EndInfo { z = targetZ, avg = avg, avgRadius = sumR / count };
    }

    // Visibility distance where transmittance ~ 'visibility'
    static float EstimateFogVisibilityDistance(FogMode mode, float density, float start, float end, float visibility)
    {
        visibility = Mathf.Clamp(visibility, 0.001f, 0.5f);
        switch (mode)
        {
            case FogMode.Linear: return end > 0f ? end : Mathf.Infinity;
            case FogMode.Exponential: return density > 1e-6f ? Mathf.Log(1f / visibility) / density : Mathf.Infinity;
            case FogMode.ExponentialSquared: return density > 1e-6f ? Mathf.Sqrt(Mathf.Log(1f / visibility)) / density : Mathf.Infinity;
            default: return Mathf.Infinity;
        }
    }
}
