using UnityEngine;

public class BillboardEnemyAnimated : MonoBehaviour
{
    [Header("Camera")]
    [Tooltip("If left empty, will auto-bind to Camera.main at runtime.")]
    public Camera mainCamera;
    public bool autoBindMainCamera = true;

    [Header("Renderer")]
    [Tooltip("SpriteRenderer used for this billboard. Auto-fills from children if left null.")]
    public SpriteRenderer spriteRenderer;

    [Header("Animation (Resources)")]
    [Tooltip("Name of the sliced sprite sheet in a Resources/ folder (without extension).")]
    public string spriteSheetName;
    [Tooltip("Seconds per frame.")]
    public float frameRate = 0.15f;
    public bool playOnEnable = true;

    [Header("Facing")]
    [Tooltip("Rotate on ALL axes to face the camera. (If off, you’d only yaw; leave ON for your request.)")]
    public bool rotateAllAxes = true;
    [Tooltip("Some sprites are authored to face -Z; enable to rotate 180° after LookAt if you see the back of the sprite.")]
    public bool invertFacing = false;

    [Header("Overhead Swap")]
    [Range(0f, 90f)]
    [Tooltip("When the camera’s elevation above the enemy exceeds this angle, we swap to the overhead sprite.")]
    public float angleThreshold = 50f;
    public Sprite overheadSprite;

    private Sprite[] animationFrames;
    private int currentFrame;
    private float timer;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);

        LoadFrames();
        EnsureCameraBound();
    }

    void OnEnable()
    {
        EnsureCameraBound();
        if (playOnEnable) { timer = 0f; currentFrame = 0; }
    }

    void LateUpdate()
    {
        EnsureCameraBound();

        if (mainCamera != null)
        {
            Vector3 camPos = mainCamera.transform.position;

            // --- FULL 3-AXIS billboard to face the camera ---
            if (rotateAllAxes)
            {
                // Use the camera's up so roll matches the camera as well.
                transform.LookAt(camPos, mainCamera.transform.up);
            }
            else
            {
                // (not used for your request, but kept for flexibility)
                Vector3 lookPos = new Vector3(camPos.x, transform.position.y, camPos.z);
                transform.LookAt(lookPos, Vector3.up);
            }

            if (invertFacing)
            {
                // Flip 180° around Y to correct facing if needed.
                transform.Rotate(0f, 180f, 0f, Space.Self);
            }

            // --- Overhead logic ---
            float elev = ElevationAngle(transform.position, camPos);
            bool useOverhead = (overheadSprite != null) && (elev >= angleThreshold);
            if (useOverhead)
            {
                if (spriteRenderer != null && spriteRenderer.sprite != overheadSprite)
                    spriteRenderer.sprite = overheadSprite;

                // Skip animation while overhead sprite is active
                return;
            }
        }

        AnimateSprite();
    }

    // ---------- Helpers ----------

    private void EnsureCameraBound()
    {
        if (!autoBindMainCamera) return;
        if (mainCamera == null)
        {
            var cam = Camera.main; // requires your world camera be tagged MainCamera
            if (cam != null) mainCamera = cam;
        }
    }

    private void LoadFrames()
    {
        if (!string.IsNullOrEmpty(spriteSheetName))
        {
            animationFrames = Resources.LoadAll<Sprite>(spriteSheetName);
            currentFrame = 0;
            if (animationFrames != null && animationFrames.Length > 0 && spriteRenderer != null)
                spriteRenderer.sprite = animationFrames[0];
        }
        else
        {
            animationFrames = null;
        }
    }

    private static float ElevationAngle(Vector3 fromWorld, Vector3 toWorld)
    {
        // returns 0..90 degrees above horizontal
        Vector3 d = toWorld - fromWorld;
        float horiz = new Vector2(d.x, d.z).magnitude;
        return Mathf.Atan2(Mathf.Abs(d.y), Mathf.Max(0.0001f, horiz)) * Mathf.Rad2Deg;
    }

    private void AnimateSprite()
    {
        if (spriteRenderer == null) return;
        if (animationFrames == null || animationFrames.Length == 0) return;

        timer += Time.deltaTime;
        if (timer >= frameRate)
        {
            timer = 0f;
            currentFrame = (currentFrame + 1) % animationFrames.Length;
            spriteRenderer.sprite = animationFrames[currentFrame];
        }
    }

    // ---------- Optional public API ----------

    public void SetCamera(Camera cam) { mainCamera = cam; }
    public void SetSpriteSheet(string name) { spriteSheetName = name; LoadFrames(); }
}
