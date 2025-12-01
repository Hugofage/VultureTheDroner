using UnityEngine;

namespace float_oat.Desktop90
{
    [RequireComponent(typeof(Canvas), typeof(RectTransform))]
    public class ActionMenuController : MonoBehaviour
    {
        [Tooltip("The RectTransform of the button that toggles this menu")]
        [SerializeField] private RectTransform ActionMenuButtonRectTransform = default;

        private Canvas _menuCanvas;
        private RectTransform _menuRect;

        void Start()
        {
            _menuCanvas = GetComponent<Canvas>();
            if (_menuCanvas == null)
            {
                Debug.LogException(new MissingComponentException(
                    "ActionMenuController needs to be attached to a Canvas"), this);
            }

            _menuRect = GetComponent<RectTransform>();
            if (_menuRect == null)
            {
                Debug.LogException(new MissingComponentException(
                    "ActionMenuController needs to be attached to a RectTransform"), this);
            }

            if (ActionMenuButtonRectTransform == null)
            {
                Debug.LogException(new MissingReferenceException(
                    "ActionMenuController needs a reference to the action menu button"), this);
            }
        }

        void Update()
        {
            if (_menuCanvas.enabled && Input.GetMouseButtonDown(0))
            {
                bool overMenu = ContainsScreenPoint(_menuRect, Input.mousePosition);
                bool overButton = ActionMenuButtonRectTransform != null &&
                                  ContainsScreenPoint(ActionMenuButtonRectTransform, Input.mousePosition);

                if (!overMenu && !overButton)
                {
                    Hide();
                }
            }
        }

        // Use the correct event camera for whichever canvas the RectTransform is on.
        private bool ContainsScreenPoint(RectTransform rt, Vector2 screenPos)
        {
            var canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            }
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, cam);
        }

        public void ToggleShowing()
        {
            _menuCanvas.enabled = !_menuCanvas.enabled;
        }

        public void Hide()
        {
            _menuCanvas.enabled = false;
        }
    }
}
