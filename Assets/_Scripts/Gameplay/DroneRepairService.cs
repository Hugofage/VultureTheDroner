using UnityEngine;
using UnityEngine.UI;
using DRONER.Managers;

public class DroneRepairButton : MonoBehaviour
{
    public int repairCost = 500;
    public Button repairButton;

    private void Start()
    {
        if (repairButton != null)
            repairButton.onClick.AddListener(OnRepairClicked);
    }

    private void Update()
    {
        if (repairButton == null) return;

        repairButton.interactable =
            TimeManager.Instance != null &&
            BankManager.Instance != null &&
            !TimeManager.Instance.DRONESTATUS &&
            BankManager.Instance.Balance >= repairCost;
    }

    private void OnRepairClicked()
    {
        if (TimeManager.Instance == null || BankManager.Instance == null) return;

        if (!TimeManager.Instance.DRONESTATUS &&
            BankManager.Instance.Balance >= repairCost)
        {
            if (BankManager.Instance.Withdraw(repairCost))
            {
                TimeManager.Instance.SetDroneStatus(true);

                DroneOfflineOverlay.Instance?.ResetOverlayActivation();

                Debug.Log($"[DroneRepairButton] Drone repaired for {repairCost} credits.");
            }
        }
    }
}
