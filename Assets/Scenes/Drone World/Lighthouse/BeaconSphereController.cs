using UnityEngine;

[ExecuteAlways]
public class BeaconSphereController : MonoBehaviour
{
    [Header("Assign")]
    [Tooltip("Camera that renders your LOW-RES RenderTexture (pixelated view).")]
    public Camera targetCamera;
    [Tooltip("Sphere mesh Transform (this object or a child). Scale will be UNIFORM (XYZ).")]
    public Transform sphereTransform;

    [Header("Mode")]
    [Tooltip("ON = exact pixel radius at any distance. OFF = use world size but enforce a min on-screen pixel radius.")]
    public bool lockScreenSize = true;

    [Header("A) LOCKED PIXELS (when lockScreenSize = ON)")]
    [Tooltip("Desired on-screen RADIUS in RT pixels. Supports sub-pixel < 1 px.")]
    [Range(0.25f, 64f)] public float targetPixelRadius = 6f;

    [Header("B) WORLD SIZE + MIN PIXELS (when lockScreenSize = OFF)")]
    [Tooltip("Base world radius (meters) when close to the camera.")]
    public float worldRadiusMeters = 0.3f;
    [Tooltip("Never let the on-screen radius fall below this many pixels.")]
    [Range(0.25f, 32f)] public float minPixelRadius = 6f;

    public enum QuantizeMode { Off, WholePixels, HalfPixels, CustomStep }
    [Header("Stability / Quantization")]
    [Tooltip("Snap size to pixel steps to avoid shimmer on point-filtered RTs.")]
    public QuantizeMode quantize = QuantizeMode.HalfPixels;
    [Tooltip("Custom pixel step when QuantizeMode = CustomStep (e.g., 0.25 = quarter-pixel).")]
    [Range(0.125f, 4f)] public float quantizeStepPx = 1.0f;

    [Header("World Size Limits")]
    [Tooltip("Never shrink below this world radius (meters).")]
    public float minWorldRadiusMeters = 0.001f;
    [Tooltip("Never grow above this world radius (meters).")]
    public float maxWorldRadiusMeters = 200f;

    [Header("Safety")]
    [Tooltip("Store & restore world position each frame to prevent tiny drifts when scaling under complex hierarchies.")]
    public bool keepWorldPosWhileScaling = true;

    void Reset()
    {
        if (!targetCamera) targetCamera = Camera.main;
        if (!sphereTransform) sphereTransform = transform;
    }

    void Update()
    {
        if (!sphereTransform) sphereTransform = transform;
        if (!targetCamera) targetCamera = Camera.main;
        if (!targetCamera) return;

        // Camera vertical meters-per-pixel per meter: 2*tan(FOV/2)/pixelHeight
        float H = Mathf.Max(1, targetCamera.pixelHeight);
        float mppPerMeter = 2f * Mathf.Tan(0.5f * targetCamera.fieldOfView * Mathf.Deg2Rad) / H;

        // Depth along camera forward (meters)
        float zView = Vector3.Dot(sphereTransform.position - targetCamera.transform.position,
                                  targetCamera.transform.forward);
        if (zView <= 0.01f) return; // behind/too close

        float metersPerPixelHere = mppPerMeter * zView;

        // Compute desired world radius (meters)
        float radiusMeters;
        if (lockScreenSize)
        {
            radiusMeters = targetPixelRadius * metersPerPixelHere;
        }
        else
        {
            float pixelFloorMeters = minPixelRadius * metersPerPixelHere;
            radiusMeters = Mathf.Max(worldRadiusMeters, pixelFloorMeters);
        }

        // Quantize to pixel steps for stability in point-filtered RTs
        float stepPx = 0f;
        switch (quantize)
        {
            case QuantizeMode.WholePixels: stepPx = 1f; break;
            case QuantizeMode.HalfPixels: stepPx = 0.5f; break;
            case QuantizeMode.CustomStep: stepPx = Mathf.Max(0.125f, quantizeStepPx); break;
            case QuantizeMode.Off: stepPx = 0f; break;
        }
        if (stepPx > 0f)
        {
            float stepMeters = stepPx * metersPerPixelHere;
            // Snap UP so it never dips below the target pixel size
            radiusMeters = Mathf.Ceil(radiusMeters / stepMeters) * stepMeters;
        }

        // Clamp world radius
        radiusMeters = Mathf.Clamp(radiusMeters, minWorldRadiusMeters, maxWorldRadiusMeters);

        // Apply uniform scale (XYZ) to keep it centered; optionally preserve world position exactly
        Vector3 saveWP = Vector3.zero;
        if (keepWorldPosWhileScaling) saveWP = sphereTransform.position;

        float diameter = radiusMeters * 2f; // Unity sphere scale=1 ≈ 1m diameter
        sphereTransform.localScale = new Vector3(diameter, diameter, diameter);

        if (keepWorldPosWhileScaling)
        {
            sphereTransform.position = saveWP;       // snap back to exact world position
            sphereTransform.localPosition = sphereTransform.localPosition; // keep local offset unchanged
        }
    }
}
