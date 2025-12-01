using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace float_oat.Desktop90
{
    [RequireComponent(typeof(RectTransform))]
    public class BlackjackWindowButton : MonoBehaviour, IBeginDragHandler, IDragHandler, IPointerClickHandler
    {
        // ===== Background (same as original) =====
        [Header("Background graphic")]
        [SerializeField] private Graphic TargetGraphic = default;
        [SerializeField] private Color NormalColor = new Color(0f, 0f, 0f, 0f);
        [SerializeField] private Color SingleClickedColor = Color.blue;

        // ===== Interaction (same as original, but tunable) =====
        [Header("Interaction")]
        [SerializeField] private bool Draggable = true;
        [SerializeField] private bool RequiresDoubleClick = true;

        [Tooltip("Invoked when activated (on double-click if RequiresDoubleClick, otherwise single-click). " +
                 "Hook your window-open logic here if you like.")]
        [SerializeField] private UnityEvent OnActivate = default;

        // ===== Window & Blackjack integration (new) =====
        [Header("Window & Blackjack")]
        [Tooltip("Window root to watch for open/close (activeInHierarchy).")]
        [SerializeField] private Transform WindowRoot;

        [Tooltip("Start blackjack automatically after the window is open.")]
        [SerializeField] private bool StartBlackjackAfterOpen = true;

        [Tooltip("If window is already open when you click, start immediately.")]
        [SerializeField] private bool StartIfAlreadyOpen = true;

        [Tooltip("Stop (reset) blackjack when the window closes.")]
        [SerializeField] private bool StopBlackjackOnClose = true;

        [Tooltip("Time to wait for the window to become active before giving up (seconds).")]
        [Min(0f)][SerializeField] private float OpenDetectTimeout = 2f;

        [Tooltip("Optional: bring the window to front on activate (SetAsLastSibling).")]
        [SerializeField] private bool BringWindowToFront = true;

        [Tooltip("Reference to your BlackjackMinigame (for StartBlackjack).")]
        [SerializeField] private BlackjackMinigame BlackjackMinigame;

        [Tooltip("Use StartBlackjack() as a safe 'reset' when stopping.")]
        [SerializeField] private bool UseResetAsStop = true;

        [Header("Extra hooks (optional)")]
        public UnityEvent OnBlackjackStarted;
        public UnityEvent OnBlackjackStopped;

        // ===== Internals (kept from original) =====
        private bool isSelected = false;
        private RectTransform RectTransform;
        private Vector3 mouseOffset;

        // Cache canvas & event camera (so outside-click test works in Screen Space - Camera/World)
        private Canvas _canvas;
        private Camera _uiCam;

        // Track window state to detect close
        private bool _lastWindowActive = false;

        private void Start()
        {
            RectTransform = GetComponent<RectTransform>();
            if (RectTransform == null)
                Debug.LogException(new MissingComponentException("Desktop icon must have a RectTransform"), this);

            _canvas = GetComponentInParent<Canvas>();
            _uiCam = _canvas != null ? _canvas.worldCamera : null; // null is fine for Overlay

            _lastWindowActive = IsWindowActive();
        }

        private void Update()
        {
            // Original: click outside to unselect
            if (isSelected && Input.GetMouseButtonDown(0))
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(RectTransform, Input.mousePosition, _uiCam))
                {
                    Unselect();
                }
            }

            // NEW: detect window closed → stop blackjack if desired
            if (StopBlackjackOnClose)
            {
                bool nowActive = IsWindowActive();
                if (_lastWindowActive && !nowActive)
                {
                    DoStopBlackjack();
                }
                _lastWindowActive = nowActive;
            }
        }

        // ======== Original drag behavior ========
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

        // ======== Original click logic (select → activate) ========
        public void OnPointerClick(PointerEventData eventData)
        {
            // If already selected (or single-click mode), run action
            if (isSelected || !RequiresDoubleClick)
            {
                Activate();
                Unselect();
            }
            else
            {
                Select();
            }
        }

        private void Activate()
        {
            // Bring window to front (optional)
            if (BringWindowToFront && WindowRoot != null && WindowRoot.parent != null)
                WindowRoot.SetAsLastSibling();

            // Let your existing hook run (e.g., open the window)
            OnActivate?.Invoke();

            // Auto-start blackjack when window is open
            if (StartBlackjackAfterOpen)
            {
                if (IsWindowActive())
                {
                    if (StartIfAlreadyOpen) DoStartBlackjack();
                }
                else
                {
                    // Wait a bit for the window to activate
                    StopAllCoroutines();
                    StartCoroutine(WaitForWindowOpenThenStart());
                }
            }
        }

        // ======== Selection visuals (original) ========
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

        // ======== Window/Blackjack helpers (new) ========
        private bool IsWindowActive()
        {
            return WindowRoot != null && WindowRoot.gameObject.activeInHierarchy;
        }

        private System.Collections.IEnumerator WaitForWindowOpenThenStart()
        {
            float t = 0f;
            while (t < OpenDetectTimeout)
            {
                if (IsWindowActive())
                {
                    DoStartBlackjack();
                    _lastWindowActive = true; // update baseline for close detection
                    yield break;
                }
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            // Timed out quietly (window never became active)
        }

        private void DoStartBlackjack()
        {
            if (BlackjackMinigame != null)
            {
                BlackjackMinigame.StartBlackjack();
                OnBlackjackStarted?.Invoke();
            }
        }

        private void DoStopBlackjack()
        {
            if (!UseResetAsStop) { OnBlackjackStopped?.Invoke(); return; }

            if (BlackjackMinigame != null)
            {
                // Reset to a safe idle state
                BlackjackMinigame.StartBlackjack();
            }
            OnBlackjackStopped?.Invoke();
        }

        // ======== Optional: expose window callbacks if your window system can call them ========
        public void OnWindowOpened()
        {
            if (StartBlackjackAfterOpen) DoStartBlackjack();
            _lastWindowActive = true;
        }

        public void OnWindowClosed()
        {
            if (StopBlackjackOnClose) DoStopBlackjack();
            _lastWindowActive = false;
        }
    }
}
