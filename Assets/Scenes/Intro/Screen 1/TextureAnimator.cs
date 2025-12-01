using UnityEngine;
using UnityEngine.UI; // Make sure to include this namespace

public class TextureAnimator : MonoBehaviour
{
    public Sprite[] frames; // Array of sprites (frames)
    public float framesPerSecond = 10f; // Frames per second

    private Image _image; // Reference to the Image component

    void Start()
    {
        // Get the Image component attached to this GameObject
        _image = GetComponent<Image>();
    }

    void Update()
    {
        // Calculate the index of the current frame
        int index = (int)(Time.time * framesPerSecond) % frames.Length;

        // Set the sprite of the Image component to the current frame
        _image.sprite = frames[index];
    }
}