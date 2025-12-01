using UnityEngine;

public class PulseGlow : MonoBehaviour
{
    public Material targetMaterial;
    public Color colorA = Color.white;    // First color
    public Color colorB = Color.blue;      // Second color
    public float pulseSpeed = 2f;

    private float pulseTimer = 0f;

    void Start()
    {
        // Ensure the timer starts from a non-zero value to avoid initial delay.
        pulseTimer = Random.Range(0f, 1f);  // Optional: You can randomize it, or simply set it to 0.
    }

    void Update()
    {
        if (targetMaterial != null)
        {
            pulseTimer += Time.deltaTime * pulseSpeed;

            // Ping-pong between 0 and 1
            float t = Mathf.PingPong(pulseTimer, 1f);

            // Smoothly interpolate between the two colors
            Color finalColor = Color.Lerp(colorA, colorB, t);

            targetMaterial.SetColor("_EmissionColor", finalColor);

            // Update emission for real-time lighting (optional)
            Renderer rend = GetComponent<Renderer>();
            if (rend != null)
            {
                DynamicGI.SetEmissive(rend, finalColor);
            }
        }
    }
}
