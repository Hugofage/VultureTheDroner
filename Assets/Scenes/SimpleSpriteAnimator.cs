using UnityEngine;

public class SimpleSpriteAnimator : MonoBehaviour
{
    public Sprite[] frames;          // Array of frames from the spritesheet
    public float frameRate = 0.1f;   // Time per frame (seconds)

    private SpriteRenderer spriteRenderer;
    private int currentFrame;
    private float timer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (frames.Length == 0) return;

        timer += Time.deltaTime;

        if (timer >= frameRate)
        {
            timer -= frameRate;
            currentFrame = (currentFrame + 1) % frames.Length; // Loop back to 0
            spriteRenderer.sprite = frames[currentFrame];
        }
    }
}
