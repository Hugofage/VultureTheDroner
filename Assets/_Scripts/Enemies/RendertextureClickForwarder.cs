using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class RenderTextureClickForwarder : MonoBehaviour, IPointerClickHandler
{
    [Header("Camera that renders the world into this RawImage")]
    public Camera renderCamera;

    [Header("Raycast options")]
    public LayerMask worldMask = ~0;
    public float maxDistance = 10000f;
    public QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

    [Header("Debug")]
    public bool debugLogs = true;

    private RectTransform _rect;

    void Awake()
    {
        _rect = GetComponent<RectTransform>();
        if (!renderCamera) renderCamera = Camera.main;
        if (debugLogs) Debug.Log($"[RTClick] Awake. renderCamera={(renderCamera ? renderCamera.name : "null")}");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_rect || !renderCamera)
        {
            if (debugLogs) Debug.LogWarning("[RTClick] Missing rect or renderCamera.");
            return;
        }

        // 1) Screen → local space (of the RawImage RectTransform)
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _rect, eventData.position, eventData.pressEventCamera, out local))
        {
            if (debugLogs) Debug.Log("[RTClick] ScreenPointToLocalPointInRectangle failed.");
            return;
        }

        // 2) Local → UV (0..1)
        Rect r = _rect.rect; // note: centered pivot => xMin = -width/2
        float u = Mathf.InverseLerp(r.xMin, r.xMax, local.x);
        float v = Mathf.InverseLerp(r.yMin, r.yMax, local.y);

        if (debugLogs)
            Debug.Log($"[RTClick] screen={eventData.position} local={local} rect=({r.xMin},{r.yMin},{r.width},{r.height}) uv=({u:F3},{v:F3})");

        if (u < 0f || u > 1f || v < 0f || v > 1f)
        {
            if (debugLogs) Debug.Log("[RTClick] Click outside RawImage UV. Ignored.");
            return;
        }

        // 3) UV → ray from the render camera
        Ray ray = renderCamera.ViewportPointToRay(new Vector3(u, v, 0f));
        if (debugLogs)
            Debug.Log($"[RTClick] Ray origin={ray.origin} dir={ray.direction}");

        // 4) Physics raycast in the world
        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, worldMask, triggerInteraction))
        {
            if (debugLogs)
                Debug.Log($"[RTClick] Hit '{hit.collider.name}' (layer={LayerMask.LayerToName(hit.collider.gameObject.layer)}) at {hit.point}");

            // Find LootCodeInteractable on the hit object or its parents
            var click = hit.collider.GetComponentInParent<LootCodeInteractable>();
            if (click != null)
            {
                if (debugLogs) Debug.Log("[RTClick] Found LootCodeInteractable. Invoking OnMouseDown()");
                // Reuse existing click behavior
                click.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                if (debugLogs) Debug.Log("[RTClick] No LootCodeInteractable on hit. (Hit might be world/terrain.)");
            }
        }
        else
        {
            if (debugLogs) Debug.Log("[RTClick] No physics hit.");
        }
    }
}
