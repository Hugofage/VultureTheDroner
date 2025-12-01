using UnityEngine;
using UnityEngine.UI;

public class ShopButtonProxy : MonoBehaviour
{
    [Header("Drag your buttons here (recommended)")]
    [SerializeField] private Button buyBombButton;
    [SerializeField] private Button buyFoodButton;

    // If you prefer auto-find by name, set these to match your scene
    [Header("Optional auto-find by name")]
    [SerializeField] private string buyBombButtonName = "BuyBombButton";
    [SerializeField] private string buyFoodButtonName = "BuyFoodButton";

    void Awake() { Rebind(); }
    void OnEnable() { Rebind(); } // handles canvases that start inactive

    void Rebind()
    {
        // Fallback: find by name if not assigned in Inspector
        if (!buyBombButton && !string.IsNullOrEmpty(buyBombButtonName))
            buyBombButton = GameObject.Find(buyBombButtonName)?.GetComponent<Button>();
        if (!buyFoodButton && !string.IsNullOrEmpty(buyFoodButtonName))
            buyFoodButton = GameObject.Find(buyFoodButtonName)?.GetComponent<Button>();

        // Clear any previous runtime listeners and wire to the persistent singleton
        if (buyBombButton)
        {
            buyBombButton.onClick.RemoveAllListeners();              // removes runtime listeners
            buyBombButton.onClick.AddListener(() => BankManager.Instance?.BuyBombUI());
        }

        if (buyFoodButton)
        {
            buyFoodButton.onClick.RemoveAllListeners();              // removes runtime listeners
            buyFoodButton.onClick.AddListener(() => BankManager.Instance?.BuyFoodUI());
        }
    }

    // NEW: Call these from DesktopIcon.OnDoubleClick
    public void OnDesktopBuyBomb()
    {
        BankManager.Instance?.BuyBombUI();
    }

    public void OnDesktopBuyFood()
    {
        BankManager.Instance?.BuyFoodUI();
    }
}
