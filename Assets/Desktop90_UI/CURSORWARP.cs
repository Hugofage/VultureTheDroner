using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if TMP_PRESENT
using TMPro;
#endif

public class WarpedSoftwareCursor : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private RectTransform cursorRect;    // The UI Image's RectTransform
    [SerializeField] private Camera uiCamera;             // The UICamera from the stack
    [SerializeField] private Image cursorImage;           // The UI Image component

    [Header("Cursor Sprites")]
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite textInputSprite;
    [SerializeField] private Sprite disabledSprite;

    [Header("Options")]
    [Tooltip("Hide OS/Unity cursor so only the warped UI cursor is visible.")]
    [SerializeField] private bool hideHardwareCursor = true;

    [Header("Cursor Offset")]
    [Tooltip("Offset to adjust the UI cursor’s position on the screen.")]
    [SerializeField] private Vector2 cursorOffset = Vector2.zero;

    private static readonly List<RaycastResult> s_RaycastResults = new List<RaycastResult>(8);
    private EventSystem _es;

    void Awake()
    {
        _es = EventSystem.current;
        if (uiCamera == null) uiCamera = Camera.main;
        if (hideHardwareCursor)
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    void LateUpdate()
    {
        if (!_es || !cursorRect || !cursorImage) return;

        // Position the UI cursor at the mouse pointer
        var canvasRect = (RectTransform)cursorRect.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, Input.mousePosition, uiCamera, out var local);

        // Apply your custom offset here
        cursorRect.anchoredPosition = local + cursorOffset;

        // UI hover detection (frontmost hit)
        var ped = new PointerEventData(_es) { position = Input.mousePosition };
        s_RaycastResults.Clear();
        _es.RaycastAll(ped, s_RaycastResults);

        GameObject top = s_RaycastResults.Count > 0 ? s_RaycastResults[0].gameObject : null;
        if (!top)
        {
            SetSprite(normalSprite);
            return;
        }

        // If it's a Selectable, choose sprites based on state/type
        var selectable = top.GetComponentInParent<Selectable>();
        if (selectable != null)
        {
            if (!selectable.interactable && disabledSprite != null)
            {
                SetSprite(disabledSprite);
                return;
            }

            // Text input?
            if (textInputSprite != null)
            {
#if TMP_PRESENT
                if (top.GetComponentInParent<TMP_InputField>() != null) { SetSprite(textInputSprite); return; }
#endif
                if (top.GetComponentInParent<InputField>() != null) { SetSprite(textInputSprite); return; }
            }
        }

        // Default
        SetSprite(normalSprite);
    }

    private void SetSprite(Sprite s)
    {
        if (s && cursorImage.sprite != s) cursorImage.sprite = s;
    }
}
