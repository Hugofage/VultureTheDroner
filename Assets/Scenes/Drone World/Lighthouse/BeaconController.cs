using UnityEngine;

[ExecuteAlways]
public class BeaconController : MonoBehaviour
{
    [Header("Assign (auto-fills if empty)")]
    public Renderer beaconRenderer;               // Renderer using BeaconPulse shader
    [Tooltip("Camera that renders your LOW-RES pixel RT (the Game camera).")]
    public Camera targetCamera;

    [Header("Billboard")]
    public bool faceCamera = true;

    [Header("ALWAYS THE SAME ON-SCREEN SIZE")]
    [Tooltip("Desired ON-SCREEN RADIUS in RT pixels at pulse MID.")]
    [Range(1f, 64f)] public float targetPixelRadius = 8f;
    [Tooltip("Snap to whole pixels for rock-solid stability.")]
    public bool quantizeToWholePixels = true;
    [Range(0.25f, 4f)] public float quantizeStepPx = 1.0f; // 1 px steps

    [Header("Anti-flicker floor")]
    [Range(0.25f, 8f)] public float minPixelRadius = 2.0f; // keep <= targetPixelRadius
    public bool energyCompensate = true;

    [Header("Make it BIG (world cap)")]
    [Tooltip("Safety cap for extremely far distances (meters). Set very high if you truly don't care.")]
    public float maxWorldRadiusMeters = 100f;

    [Header("Optional point light (nearby illumination)")]
    public Light pointLight;
    public float pointLightBase = 2f;
    public float pointLightPulseAmp = 3f;
    public float pointLightRangeMeters = 20f;

    MaterialPropertyBlock _mpb;

    // Shader property IDs
    static readonly int _CenterWSID = Shader.PropertyToID("_CenterWS");
    static readonly int _OuterRadiusMetersID = Shader.PropertyToID("_OuterRadiusMeters");
    static readonly int _ViewMppSlopeID = Shader.PropertyToID("_ViewMppSlope");
    static readonly int _MinPixelRadiusPxID = Shader.PropertyToID("_MinPixelRadiusPx");
    static readonly int _EnergyCompID = Shader.PropertyToID("_EnergyComp");
    static readonly int _QuantizeOnID = Shader.PropertyToID("_QuantizeOn");
    static readonly int _QuantizeStepPxID = Shader.PropertyToID("_QuantizeStepPx");
    static readonly int _PulseSpeedHzID = Shader.PropertyToID("_PulseSpeedHz");
    static readonly int _PulseCurveID = Shader.PropertyToID("_PulseCurve");
    static readonly int _RadiusPulseMinMulID = Shader.PropertyToID("_RadiusPulseMinMul");
    static readonly int _RadiusPulseMaxMulID = Shader.PropertyToID("_RadiusPulseMaxMul");
    static readonly int _IntensityPulseMinMulID = Shader.PropertyToID("_IntensityPulseMinMul");
    static readonly int _IntensityPulseMaxMulID = Shader.PropertyToID("_IntensityPulseMaxMul");

    // Cached pulse max radius multiplier (to size mesh big enough)
    float _radiusPulseMaxMulCached = 1.45f;

    void TryAutoAssign()
    {
        if (!beaconRenderer) beaconRenderer = GetComponentInChildren<Renderer>(true);
        if (!targetCamera) targetCamera = Camera.main;
        if (_mpb == null) _mpb = new MaterialPropertyBlock();

        // read max pulse mul from material (if available)
        var mat = beaconRenderer ? beaconRenderer.sharedMaterial : null;
        if (mat)
        {
            if (mat.HasProperty(_RadiusPulseMaxMulID))
                _radiusPulseMaxMulCached = Mathf.Max(0.01f, mat.GetFloat(_RadiusPulseMaxMulID));
        }
    }

    void Update()
    {
        TryAutoAssign();
        if (!beaconRenderer || !targetCamera) return;

        // 1) Billboard so the quad faces the camera (the disc stays circular)
        if (faceCamera)
        {
            Vector3 toCam = targetCamera.transform.position - transform.position;
            if (toCam.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.LookRotation(toCam, targetCamera.transform.up);
        }

        // 2) Camera vertical meters-per-pixel per meter
        float viewMppSlope = 2f * Mathf.Tan(0.5f * targetCamera.fieldOfView * Mathf.Deg2Rad)
                             / Mathf.Max(1, targetCamera.pixelHeight);

        // 3) Depth along camera forward
        float zView = Mathf.Max(0.01f, Vector3.Dot(transform.position - targetCamera.transform.position,
                                                   targetCamera.transform.forward));

        // 4) Base radius in meters for the desired on-screen size at MID pulse
        float mppHere = viewMppSlope * zView;                  // meters per pixel here
        float baseRadiusMeters = targetPixelRadius * mppHere;  // mid-pulse size

        if (quantizeToWholePixels)
        {
            float stepM = Mathf.Max(0.25f, quantizeStepPx) * mppHere;
            baseRadiusMeters = Mathf.Ceil(baseRadiusMeters / stepM) * stepM; // snap up
        }

        baseRadiusMeters = Mathf.Min(baseRadiusMeters, maxWorldRadiusMeters);

        // 5) Push parameters to the material
        beaconRenderer.GetPropertyBlock(_mpb);
        _mpb.SetVector(_CenterWSID, transform.position);
        _mpb.SetFloat(_OuterRadiusMetersID, Mathf.Max(0.01f, baseRadiusMeters));
        _mpb.SetFloat(_ViewMppSlopeID, viewMppSlope);
        _mpb.SetFloat(_MinPixelRadiusPxID, Mathf.Min(minPixelRadius, targetPixelRadius));
        _mpb.SetFloat(_EnergyCompID, energyCompensate ? 1f : 0f);
        _mpb.SetFloat(_QuantizeOnID, quantizeToWholePixels ? 1f : 0f);
        _mpb.SetFloat(_QuantizeStepPxID, Mathf.Max(0.25f, quantizeStepPx));
        beaconRenderer.SetPropertyBlock(_mpb);

        // 6) Scale the quad so it fully covers the LARGEST radius this frame
        // Unity Quad is 1x1 with half-size 0.5 => width in meters = localScale.x
        // We want: half-width >= max(rNominal * pulseMax, rMinPixel)
        float rNominalMax = baseRadiusMeters * _radiusPulseMaxMulCached;
        float rPixelFloor = (Mathf.Max(minPixelRadius, targetPixelRadius)) * mppHere; // worst-case this frame
        float rDraw = Mathf.Max(rNominalMax, rPixelFloor) * 1.1f; // margin
        float s = Mathf.Max(0.02f, rDraw * 2f);
        var t = beaconRenderer.transform;
        t.localScale = new Vector3(s, s, s);

        // 7) Optional: a real point light for nearby illumination
        if (pointLight && beaconRenderer.sharedMaterial)
        {
            var mat = beaconRenderer.sharedMaterial;
            float hz = mat.HasProperty(_PulseSpeedHzID) ? mat.GetFloat(_PulseSpeedHzID) : 1f;
            float curve = mat.HasProperty(_PulseCurveID) ? mat.GetFloat(_PulseCurveID) : 1.6f;
            float imn = mat.HasProperty(_IntensityPulseMinMulID) ? mat.GetFloat(_IntensityPulseMinMulID) : 1f;
            float imx = mat.HasProperty(_IntensityPulseMaxMulID) ? mat.GetFloat(_IntensityPulseMaxMulID) : 1.25f;

            float sPulse = 0.5f + 0.5f * Mathf.Sin(6.2831853f * hz * Time.time);
            sPulse = Mathf.Pow(sPulse, curve);
            float iMul = Mathf.Lerp(imn, imx, sPulse);

            pointLight.color = Color.red;
            pointLight.range = pointLightRangeMeters;
            pointLight.intensity = pointLightBase + iMul * pointLightPulseAmp;
            pointLight.transform.position = transform.position;
        }
    }
}
