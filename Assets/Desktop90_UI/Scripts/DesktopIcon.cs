using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace float_oat.Desktop90
{
    [RequireComponent(typeof(RectTransform))]
    public class DesktopIcon : MonoBehaviour, IBeginDragHandler, IDragHandler, IPointerClickHandler
    {
        [Header("Background graphic")]
        [SerializeField] private Graphic TargetGraphic = default;
        [SerializeField] private Color NormalColor = new Color(0f, 0f, 0f, 0f);
        [SerializeField] private Color SingleClickedColor = Color.blue;

        [Header("Interaction")]
        [SerializeField] private bool Draggable = true;
        [SerializeField] private bool RequiresDoubleClick = true;
        [SerializeField] private UnityEvent OnDoubleClick = default;

        private bool isSelected = false;
        private RectTransform RectTransform;
        private Vector3 mouseOffset;

        // NEW: cache canvas & camera
        private Canvas _canvas;
        private Camera _uiCam;

        void Start()
        {
            RectTransform = GetComponent<RectTransform>();
            if (RectTransform == null)
                Debug.LogException(new MissingComponentException("Desktop icon must have a RectTransform"), this);

            _canvas = GetComponentInParent<Canvas>();
            _uiCam = _canvas != null ? _canvas.worldCamera : null; // null is fine for Overlay
        }

        void Update()
        {
            if (!isSelected) return;

            if (Input.GetMouseButtonDown(0))
            {
                // IMPORTANT: pass the event camera in Screen Space - Camera / World
                if (!RectTransformUtility.RectangleContainsScreenPoint(RectTransform, Input.mousePosition, _uiCam))
                {
                    Unselect();
                }
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            mouseOffset = RectTransform.position - Input.mousePosition;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Draggable)
            {
                Unselect();
                RectTransform.position = Input.mousePosition + mouseOffset;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // If already selected (or single-click mode), run action
            if (isSelected || !RequiresDoubleClick)
            {
                OnDoubleClick.Invoke();
                Unselect();
            }
            else
            {
                Select();
            }
        }

        private void Select()
        {
            isSelected = true;
            if (TargetGraphic != null) TargetGraphic.color = SingleClickedColor;
        }

        private void Unselect()
        {
            isSelected = false;
            if (TargetGraphic != null) TargetGraphic.color = NormalColor;
        }
    }
}