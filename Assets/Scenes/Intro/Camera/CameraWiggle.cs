using UnityEngine;

public class CameraWiggle : MonoBehaviour
{
    public float wiggleAmount = 0.1f; // Maximum offset for the wiggle
    public float wiggleSpeed = 5f;     // Speed of the wiggle effect

    private Vector3 originalPosition;

    void Start()
    {
        // Store the original position of the camera
        originalPosition = transform.position;
    }

    void Update()
    {
        // Calculate a random offset based on sine wave for smooth movement
        float offsetX = Mathf.Sin(Time.time * wiggleSpeed) * wiggleAmount;
        float offsetY = Mathf.Cos(Time.time * wiggleSpeed) * wiggleAmount;

        // Apply the offset to the original position
        transform.position = originalPosition + new Vector3(offsetX, offsetY, 0);
    }
}