using UnityEngine;
using UnityEngine.UI;

public class UIDrawer : MonoBehaviour
{
    public RawImage drawImage;
    public int textureWidth = 1024;
    public int textureHeight = 1024;
    public int brushSize = 10;
    public Color brushColor = Color.black;

    private Texture2D drawTexture;

    void Start()
    {
        drawTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.ARGB32, false);
        drawTexture.filterMode = FilterMode.Point;
        ClearTexture();
        drawImage.texture = drawTexture;

        // Ensure RawImage is fully visible
        drawImage.color = Color.white;
    }

    void Update()
    {
        if (!Input.GetMouseButton(0)) return;

        Vector2 localPos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            drawImage.rectTransform,
            Input.mousePosition,
            null,
            out localPos
        );

        Rect rect = drawImage.rectTransform.rect;

        // Normalize to 0-1 UV range
        float uvX = (localPos.x - rect.xMin) / rect.width;
        float uvY = (localPos.y - rect.yMin) / rect.height;

        // Clamp UV range
        uvX = Mathf.Clamp01(uvX);
        uvY = Mathf.Clamp01(uvY);

        // Convert to pixel coordinates
        int px = Mathf.RoundToInt(uvX * textureWidth);
        int py = Mathf.RoundToInt(uvY * textureHeight);

        Debug.Log($"🖱 Drawing at pixel: ({px}, {py})");

        DrawCircle(px, py);
    }

    void DrawCircle(int x, int y)
    {
        for (int i = -brushSize; i <= brushSize; i++)
        {
            for (int j = -brushSize; j <= brushSize; j++)
            {
                if (i * i + j * j <= brushSize * brushSize)
                {
                    int px = x + i;
                    int py = y + j;

                    if (px >= 0 && px < textureWidth && py >= 0 && py < textureHeight)
                    {
                        Color color = brushColor;
                        color.a = 1f; // Force visible
                        drawTexture.SetPixel(px, py, color);
                    }
                }
            }
        }
        drawTexture.Apply();
        Debug.Log("✅ Texture updated");
    }

    void ClearTexture()
    {
        Color[] pixels = new Color[textureWidth * textureHeight];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white; // or Color.gray to see background
        drawTexture.SetPixels(pixels);
        drawTexture.Apply();
    }
}
