using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class CanvasClickSound : MonoBehaviour
{
    public AudioSource audioSource; // Drag an AudioSource here in the Inspector

    void Update()
    {
        // Only trigger on left mouse click (or first tap)
        if (Input.GetMouseButtonDown(0))
        {
            // Check if the Canvas is active
            if (gameObject.activeInHierarchy)
            {
                audioSource.Play();
            }
        }
    }
}
