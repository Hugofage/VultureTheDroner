using UnityEngine;

public class WeightedTextureAnimator : MonoBehaviour
{
    public Texture[] textures;
    public Material targetMaterial;
    public float frameRate = 5f;

    int currentFrame;
    float timer;

    void Update()
    {
        if (textures == null || textures.Length == 0 || targetMaterial == null) return;

        timer += Time.deltaTime;
        if (timer >= 1f / frameRate)
        {
            timer = 0f;
            currentFrame = (currentFrame + 1) % textures.Length;
            targetMaterial.mainTexture = textures[currentFrame];
        }
    }
}
