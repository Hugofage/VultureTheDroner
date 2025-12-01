using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class BoundaryLimiterWithSubtitle : MonoBehaviour
{
    [Header("Space")]
    [Tooltip("Clamp in local space (relative to parent) or world space.")]
    public bool useLocalSpace = true;

    [Header("Bounds (XZ)")]
    [Tooltip("Min/Max X.")]
    public Vector2 xLimits = new Vector2(-500f, 500f);
    [Tooltip("Min/Max Z.")]
    public Vector2 zLimits = new Vector2(-500f, 500f);

    [Tooltip("Tiny offset to avoid edge stickiness when sliding along the boundary.")]
    public float edgeMargin = 0.001f;

    [Header("Subtitle UI")]
    [Tooltip("UI Text to write the boundary message to.")]
    public Text subtitleText;

    [Tooltip("Optional CanvasGroup for fade in/out. If omitted, text will just appear.")]
    public CanvasGroup subtitleGroup;

    [Tooltip("Message format. {0} will be replaced with a direction: north/south/east/west.")]
    public string messageFormat = "Boundary reached ({0}).";

    [Tooltip("Seconds to keep the message visible before starting to fade.")]
    public float showSeconds = 1.75f;

    [Tooltip("Seconds it takes to fade the message out.")]
    public float fadeSeconds = 0.2f;

    [Tooltip("Minimum time between messages when repeatedly touching the boundary.")]
    public float messageCooldown = 1.5f;

    private float _nextAllowedMsgTime = 0f;
    private Coroutine _fadeRoutine;

    void LateUpdate()
    {
        Vector3 pos = useLocalSpace ? transform.localPosition : transform.position;
        Vector3 clamped = pos;

        bool hitX = false, hitZ = false;
        string dir = null;

        // X clamp
        if (pos.x < xLimits.x)
        {
            clamped.x = xLimits.x + edgeMargin;
            hitX = true; dir = "west";
        }
        else if (pos.x > xLimits.y)
        {
            clamped.x = xLimits.y - edgeMargin;
            hitX = true; dir = "east";
        }

        // Z clamp
        if (pos.z < zLimits.x)
        {
            clamped.z = zLimits.x + edgeMargin;
            hitZ = true; dir = "south";
        }
        else if (pos.z > zLimits.y)
        {
            clamped.z = zLimits.y - edgeMargin;
            hitZ = true; dir = "north";
        }

        // Apply clamped position
        if (useLocalSpace) transform.localPosition = clamped; else transform.position = clamped;

        // Show subtitle on boundary hit (rate-limited)
        if ((hitX || hitZ) && Time.time >= _nextAllowedMsgTime)
        {
            _nextAllowedMsgTime = Time.time + messageCooldown;
            ShowSubtitle(dir);
        }
    }

    private void ShowSubtitle(string direction)
    {
        if (!subtitleText) return;

        string msg = string.IsNullOrEmpty(direction) ? "Boundary reached." : string.Format(messageFormat, direction);
        subtitleText.text = msg;

        if (subtitleGroup)
        {
            // Reset visibility and restart fade coroutine
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            subtitleGroup.alpha = 1f;
            _fadeRoutine = StartCoroutine(FadeOutRoutine());
        }
    }

    private IEnumerator FadeOutRoutine()
    {
        // Hold visible
        float t = 0f;
        while (t < showSeconds)
        {
            t += Time.deltaTime;
            yield return null;
        }

        // Fade out
        float f = 0f;
        while (f < fadeSeconds)
        {
            f += Time.deltaTime;
            float a = 1f - Mathf.Clamp01(f / fadeSeconds);
            subtitleGroup.alpha = a;
            yield return null;
        }
        subtitleGroup.alpha = 0f;
        _fadeRoutine = null;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        // Draw a wire rectangle at current Y in either local or world space
        Gizmos.color = Color.yellow;

        float y = useLocalSpace ? transform.localPosition.y : transform.position.y;
        Vector3 center = new Vector3((xLimits.x + xLimits.y) * 0.5f, y, (zLimits.x + zLimits.y) * 0.5f);
        Vector3 size = new Vector3((xLimits.y - xLimits.x), 0.1f, (zLimits.y - zLimits.x));

        Matrix4x4 prev = Gizmos.matrix;
        if (useLocalSpace && transform.parent)
            Gizmos.matrix = transform.parent.localToWorldMatrix;

        Gizmos.DrawWireCube(center, size);
        Gizmos.matrix = prev;
    }
#endif
}
