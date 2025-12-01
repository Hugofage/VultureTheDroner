using UnityEngine;
using TMPro;
using UnityEngine.Events;

/// <summary>
/// UI: user enters a code -> Redeem.
/// Emits events so other scripts can react (e.g., show image, play SFX).
/// Requires a CodeBank with TryRedeem(string, out int) and RedeemResult enum.
/// </summary>
public class CodeRedemptionUI : MonoBehaviour
{
    [System.Serializable] public class RedeemSuccessEvent : UnityEvent<int> { } // payout amount

    [Header("References")]
    public TMP_InputField inputField;
    public TMP_Text feedbackText;

    [Header("Behaviour")]
    [SerializeField] private bool redeemOnEnter = true;   // Press Enter to redeem
    [SerializeField] private bool clearOnSuccess = true;  // Clear field after success

    [Header("Events")]
    public RedeemSuccessEvent onRedeemSuccess;
    public UnityEvent onRedeemAlreadyRedeemed;
    public UnityEvent onRedeemInvalid;

    [Header("Debug")]
    [SerializeField] private bool logVerbose = true;

    private void Awake()
    {
        if (!inputField)
        {
            inputField = GetComponentInChildren<TMP_InputField>(true);
            if (logVerbose) Debug.Log("[CodeRedemptionUI] Auto-bound TMP_InputField: " + (inputField ? inputField.name : "NONE"), this);
        }

        if (!feedbackText)
        {
            feedbackText = GetComponentInChildren<TMP_Text>(true);
            if (logVerbose) Debug.Log("[CodeRedemptionUI] Auto-bound TMP_Text: " + (feedbackText ? feedbackText.name : "NONE"), this);
        }
    }

    private void OnEnable()
    {
        if (redeemOnEnter && inputField)
        {
            inputField.onSubmit.AddListener(OnSubmitTMP);
            inputField.onEndEdit.AddListener(OnEndEditTMP);
            if (logVerbose) Debug.Log("[CodeRedemptionUI] Subscribed to TMP_InputField events (onSubmit/onEndEdit). Ensure Line Type = Single Line.", this);
        }
        else if (redeemOnEnter && !inputField)
        {
            Debug.LogWarning("[CodeRedemptionUI] redeemOnEnter enabled but no TMP_InputField assigned/found.", this);
        }
    }

    private void OnDisable()
    {
        if (inputField)
        {
            inputField.onSubmit.RemoveListener(OnSubmitTMP);
            inputField.onEndEdit.RemoveListener(OnEndEditTMP);
        }
    }

    private void OnSubmitTMP(string text)
    {
        if (logVerbose) Debug.Log("[CodeRedemptionUI] onSubmit received (Enter). Text='" + text + "'", this);
        Redeem();
    }

    private void OnEndEditTMP(string text)
    {
        bool looksLikeEnter = !string.IsNullOrEmpty(text) && (text.EndsWith("\n") || text.EndsWith("\r"));
        var safeText = text != null ? text.Replace("\n", "\\n").Replace("\r", "\\r") : "";
        if (logVerbose) Debug.Log("[CodeRedemptionUI] onEndEdit received. Text='" + safeText + "', looksLikeEnter=" + looksLikeEnter, this);
        if (redeemOnEnter && looksLikeEnter) Redeem();
    }

    public void Redeem()
    {
        if (logVerbose) Debug.Log("[CodeRedemptionUI] Redeem() invoked.", this);

        if (!inputField)
        {
            Debug.LogError("[CodeRedemptionUI] No TMP_InputField assigned - cannot redeem.", this);
            if (feedbackText) feedbackText.text = "No input field assigned.";
            return;
        }

        string raw = inputField.text;
        string code = !string.IsNullOrEmpty(raw) ? raw.Trim() : string.Empty;
        if (logVerbose) Debug.Log("[CodeRedemptionUI] Raw='" + (raw ?? "NULL") + "' -> Trimmed='" + code + "'. Length=" + code.Length, this);

        if (string.IsNullOrEmpty(code))
        {
            if (feedbackText) feedbackText.text = "Enter a code.";
            if (logVerbose) Debug.Log("[CodeRedemptionUI] Empty code entered.", this);
            return;
        }

        if (CodeBank.Instance == null)
        {
            Debug.LogError("[CodeRedemptionUI] CodeBank.Instance is NULL - cannot validate code.", this);
            if (feedbackText) feedbackText.text = "System not ready.";
            return;
        }

        int payout;
        var res = CodeBank.Instance.TryRedeem(code, out payout);
        if (logVerbose) Debug.Log("[CodeRedemptionUI] TryRedeem('" + code + "') -> " + res + " (payout=" + payout + ")", this);

        switch (res)
        {
            case CodeBank.RedeemResult.Success:

                // -------------------------------------------------------------
                // UPDATED: Show formatted payout: "12,500 CR"
                // -------------------------------------------------------------
                if (feedbackText)
                    feedbackText.text = "Code accepted. +" + CodeBank.FormatMoney(payout);

                if (clearOnSuccess) inputField.text = string.Empty;
                if (logVerbose) Debug.Log("[CodeRedemptionUI] SUCCESS. Payout=" + payout + ". Field cleared=" + clearOnSuccess + ".", this);
                if (onRedeemSuccess != null) onRedeemSuccess.Invoke(payout);
                break;

            case CodeBank.RedeemResult.AlreadyRedeemed:
                if (feedbackText) feedbackText.text = "Code already used.";
                if (logVerbose) Debug.Log("[CodeRedemptionUI] ALREADY REDEEMED.", this);
                if (onRedeemAlreadyRedeemed != null) onRedeemAlreadyRedeemed.Invoke();
                break;

            default:
                if (feedbackText) feedbackText.text = "Invalid code.";
                if (logVerbose) Debug.Log("[CodeRedemptionUI] INVALID code.", this);
                if (onRedeemInvalid != null) onRedeemInvalid.Invoke();
                break;
        }
    }
}
