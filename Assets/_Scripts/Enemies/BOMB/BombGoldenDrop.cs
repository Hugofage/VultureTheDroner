using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class BombGoldenDrop : MonoBehaviour
{
    private const float PHI = 1.61803398875f;

    [Header("Golden Ratio Drop (Y only)")]
    [Min(0f)] public float startSpeedY = 2f;
    [Min(0.01f)] public float speedMultiplier = 1f;
    [Min(0f)] public float phiExponentPerSecond = 1f;
    [Min(0.01f)] public float maxSpeedY = 50f;

    [Header("Debug")]
    public bool debugLogs = false;

    private Rigidbody rb;
    private float elapsed;

    void Awake() => rb = GetComponent<Rigidbody>();

    void Start()
    {
        // --- Ignore collision with camera based on tag ---
        GameObject camObj = GameObject.FindGameObjectWithTag("MainCamera");
        if (camObj != null)
        {
            Collider bombCol = GetComponent<Collider>();
            Collider[] camCols = camObj.GetComponentsInChildren<Collider>();

            foreach (var col in camCols)
                Physics.IgnoreCollision(bombCol, col, true);
        }
        // --------------------------------------------------
    }

    void OnEnable()
    {
        rb.isKinematic = false;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        rb.constraints = RigidbodyConstraints.FreezePositionX |
                         RigidbodyConstraints.FreezePositionZ |
                         RigidbodyConstraints.FreezeRotation;

        elapsed = 0f;

        float v0 = Mathf.Max(0f, startSpeedY) * Mathf.Max(0.01f, speedMultiplier);
        rb.linearVelocity = new Vector3(0f, -v0, 0f);
    }

    void FixedUpdate()
    {
        elapsed += Time.fixedDeltaTime;

        float baseSpeed = Mathf.Max(0f, startSpeedY) * Mathf.Max(0.01f, speedMultiplier);
        float speedY = baseSpeed * Mathf.Pow(PHI, phiExponentPerSecond * elapsed);
        speedY = Mathf.Min(speedY, Mathf.Max(0.01f, maxSpeedY));

        rb.linearVelocity = new Vector3(0f, -speedY, 0f);

        if (debugLogs)
            Debug.Log($"[BombGoldenDrop] t={elapsed:F2}s vy={-speedY:F2}");
    }
}
