using UnityEngine;
using UnityEngine.UI;
using System.IO;

namespace DRONER.UI
{
    public class MapDrawingSystem : MonoBehaviour
    {
        [Header("Drawing Settings")]
        public RawImage mapCanvas;
        public int textureWidth = 1024;
        public int textureHeight = 1024;
        public int brushSize = 10;
        public Color[] brushColors;
        public int currentColorIndex = 0;
        
        [Header("UI Elements")]
        public Button clearButton;
        public Button saveButton;
        public Button loadButton;
        public Slider brushSizeSlider;
        public RectTransform colorPalette;
        
        [Header("Save Settings")]
        public string saveFileName = "map_drawing.png";
        
        // Private variables
        private Texture2D drawTexture;
        private Vector2 lastDrawPosition;
        private bool isDrawing = false;
        private string savePath;
        
        private void Awake()
        {
            // Initialize texture
            drawTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
            drawTexture.filterMode = FilterMode.Bilinear;
            mapCanvas.texture = drawTexture;
            
            // Determine save path
            savePath = Path.Combine(Application.persistentDataPath, saveFileName);
            
            // Set up clear canvas event
            if (clearButton != null)
            {
                clearButton.onClick.AddListener(ClearCanvas);
            }
            
            // Set up save button
            if (saveButton != null)
            {
                saveButton.onClick.AddListener(SaveDrawing);
            }
            
            // Set up load button
            if (loadButton != null)
            {
                loadButton.onClick.AddListener(LoadDrawing);
            }
            
            // Set up brush size slider
            if (brushSizeSlider != null)
            {
                brushSizeSlider.onValueChanged.AddListener(ChangeBrushSize);
                brushSizeSlider.value = brushSize;
            }
            
            // Setup color palette buttons
            SetupColorPalette();
            
            // Clear canvas initially
            ClearCanvas();
            
            // Try to load existing drawing
            LoadDrawing();
        }
        
        private void SetupColorPalette()
        {
            if (colorPalette == null || brushColors == null || brushColors.Length == 0) return;
            
            // Create color buttons
            for (int i = 0; i < brushColors.Length; i++)
            {
                int colorIndex = i; // Capture for lambda
                Button colorButton = colorPalette.GetChild(i).GetComponent<Button>();
                
                if (colorButton != null)
                {
                    // Set button color
                    colorButton.GetComponent<Image>().color = brushColors[i];
                    
                    // Add click listener
                    colorButton.onClick.AddListener(() => SelectColor(colorIndex));
                }
            }
        }
        
        private void Update()
        {
            if (Input.GetMouseButtonDown(0))
            {
                BeginDraw();
            }
            else if (Input.GetMouseButton(0) && isDrawing)
            {
                ContinueDraw();
            }
            else if (Input.GetMouseButtonUp(0) && isDrawing)
            {
                EndDraw();
            }
        }
        
        private void BeginDraw()
        {
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapCanvas.rectTransform, 
                Input.mousePosition, 
                null, 
                out localPos
            );
            
            // Check if click is within the map
            if (!mapCanvas.rectTransform.rect.Contains(localPos)) 
                return;
                
            isDrawing = true;
            DrawAtPosition(localPos);
            lastDrawPosition = localPos;
        }
        
        private void ContinueDraw()
        {
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapCanvas.rectTransform, 
                Input.mousePosition, 
                null, 
                out localPos
            );
            
            // Check if mouse is within the map
            if (!mapCanvas.rectTransform.rect.Contains(localPos)) 
                return;
                
            // Draw a line between last position and current position
            DrawLine(lastDrawPosition, localPos);
            lastDrawPosition = localPos;
        }
        
        private void EndDraw()
        {
            isDrawing = false;
        }
        
        private void DrawAtPosition(Vector2 localPos)
        {
            // Convert from local rectangle coordinates to texture UV
            Rect rect = mapCanvas.rectTransform.rect;
            float normalizedX = Mathf.InverseLerp(rect.xMin, rect.xMax, localPos.x);
            float normalizedY = Mathf.InverseLerp(rect.yMin, rect.yMax, localPos.y);
            
            // Convert to texture pixel coordinates
            int pixelX = Mathf.RoundToInt(normalizedX * textureWidth);
            int pixelY = Mathf.RoundToInt(normalizedY * textureHeight);
            
            // Draw at pixel
            DrawCircle(pixelX, pixelY, brushSize, GetCurrentBrushColor());
            drawTexture.Apply();
        }
        
        private void DrawLine(Vector2 start, Vector2 end)
        {
            Rect rect = mapCanvas.rectTransform.rect;
            
            // Convert start and end to texture coordinates
            float startNormalizedX = Mathf.InverseLerp(rect.xMin, rect.xMax, start.x);
            float startNormalizedY = Mathf.InverseLerp(rect.yMin, rect.yMax, start.y);
            float endNormalizedX = Mathf.InverseLerp(rect.xMin, rect.xMax, end.x);
            float endNormalizedY = Mathf.InverseLerp(rect.yMin, rect.yMax, end.y);
            
            int startX = Mathf.RoundToInt(startNormalizedX * textureWidth);
            int startY = Mathf.RoundToInt(startNormalizedY * textureHeight);
            int endX = Mathf.RoundToInt(endNormalizedX * textureWidth);
            int endY = Mathf.RoundToInt(endNormalizedY * textureHeight);
            
            // Use Bresenham's line algorithm for smooth lines between points
            DrawBresenhamLine(startX, startY, endX, endY);
            drawTexture.Apply();
        }
        
        private void DrawBresenhamLine(int x0, int y0, int x1, int y1)
        {
            Color brushColor = GetCurrentBrushColor();
            
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            
            while (true)
            {
                DrawCircle(x0, y0, brushSize, brushColor);
                
                if (x0 == x1 && y0 == y1) break;
                
                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }
        
        private void DrawCircle(int centerX, int centerY, int radius, Color color)
        {
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y <= radius * radius)
                    {
                        int pixelX = centerX + x;
                        int pixelY = centerY + y;
                        
                        // Ensure we're within texture bounds
                        if (pixelX >= 0 && pixelX < textureWidth && pixelY >= 0 && pixelY < textureHeight)
                        {
                            // Get existing color for alpha blending
                            Color existingColor = drawTexture.GetPixel(pixelX, pixelY);
                            
                            // Blend based on distance from center for smoother edges
                            float distanceFromCenter = Mathf.Sqrt(x * x + y * y) / radius;
                            float blend = Mathf.SmoothStep(0f, 1f, 1f - distanceFromCenter);
                            
                            // Apply the color with blending
                            Color blendedColor = Color.Lerp(existingColor, color, color.a * blend);
                            drawTexture.SetPixel(pixelX, pixelY, blendedColor);
                        }
                    }
                }
            }
        }
        
        public void ClearCanvas()
        {
            Color clearColor = new Color(1f, 1f, 1f, 0f); // Transparent white
            Color[] clearColors = new Color[textureWidth * textureHeight];
            
            for (int i = 0; i < clearColors.Length; i++)
            {
                clearColors[i] = clearColor;
            }
            
            drawTexture.SetPixels(clearColors);
            drawTexture.Apply();
        }
        
        public void SaveDrawing()
        {
            try
            {
                byte[] pngData = drawTexture.EncodeToPNG();
                File.WriteAllBytes(savePath, pngData);
                Debug.Log($"Drawing saved to: {savePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save drawing: {e.Message}");
            }
        }
        
        public void LoadDrawing()
        {
            if (!File.Exists(savePath)) return;
            
            try
            {
                byte[] fileData = File.ReadAllBytes(savePath);
                Texture2D loadedTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
                
                if (loadedTexture.LoadImage(fileData))
                {
                    // Copy pixels from loaded texture to our drawing texture
                    Color[] pixels = loadedTexture.GetPixels();
                    drawTexture.SetPixels(pixels);
                    drawTexture.Apply();
                    Debug.Log($"Drawing loaded from: {savePath}");
                }
                else
                {
                    Debug.LogWarning("Failed to load drawing image.");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load drawing: {e.Message}");
            }
        }
        
        public void ChangeBrushSize(float size)
        {
            brushSize = Mathf.RoundToInt(size);
        }
        
        public void SelectColor(int colorIndex)
        {
            if (colorIndex >= 0 && colorIndex < brushColors.Length)
            {
                currentColorIndex = colorIndex;
            }
        }
        
        private Color GetCurrentBrushColor()
        {
            if (brushColors != null && brushColors.Length > 0)
            {
                return brushColors[currentColorIndex];
            }
            
            return Color.black;
        }
    }
}
