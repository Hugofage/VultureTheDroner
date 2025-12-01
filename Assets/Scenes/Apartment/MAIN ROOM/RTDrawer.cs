using UnityEngine;

public class RTDrawer : MonoBehaviour
{
    public RenderTexture targetRT;
    public Material brushMaterial;
    public int brushSize = 32;

    private Vector2 previousUV;

    void Update()
    {
        if (!Input.GetMouseButton(0)) return;

        RaycastHit hit;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out hit))
        {
            Vector2 uv = hit.textureCoord;
            previousUV = uv;

            DrawAtUV(uv);
        }
    }

    void DrawAtUV(Vector2 uv)
    {
        RenderTexture.active = targetRT;

        GL.PushMatrix();
        GL.LoadPixelMatrix(0, targetRT.width, targetRT.height, 0);

        Vector2 pixelPos = new Vector2(uv.x * targetRT.width, (1 - uv.y) * targetRT.height);

        Graphics.DrawTexture(
            new Rect(pixelPos.x - brushSize / 2, pixelPos.y - brushSize / 2, brushSize, brushSize),
            brushMaterial.mainTexture,
            brushMaterial
        );

        GL.PopMatrix();
        RenderTexture.active = null;
    }
}
