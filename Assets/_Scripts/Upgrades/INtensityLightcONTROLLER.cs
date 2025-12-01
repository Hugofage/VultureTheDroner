using UnityEngine;

[RequireComponent(typeof(Light))]
public class LightModifierInstant : MonoBehaviour
{
    [Header("Light Override")]
    public Light targetLight;

    [Tooltip("Intensity to use while this GameObject is active.")]
    public float overrideIntensity = 2f;

    [Tooltip("Color to use while this GameObject is active.")]
    public Color overrideColor = Color.white;

    private float originalIntensity;
    private Color originalColor;
    private bool storedOriginalValues = false;

    private void Awake()
    {
        if (targetLight == null)
            targetLight = GetComponent<Light>();
    }

    private void OnEnable()
    {
        if (targetLight == null)
            return;

        // Store originals once
        if (!storedOriginalValues)
        {
            originalIntensity = targetLight.intensity;
            originalColor = targetLight.color;
            storedOriginalValues = true;
        }

        // Apply overrides immediately
        targetLight.intensity = overrideIntensity;
        targetLight.color = overrideColor;
    }

    private void OnDisable()
    {
        if (!storedOriginalValues || targetLight == null)
            return;

        // Restore originals
        targetLight.intensity = originalIntensity;
        targetLight.color = originalColor;
    }
}
