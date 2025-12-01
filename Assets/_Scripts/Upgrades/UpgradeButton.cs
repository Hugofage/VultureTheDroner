using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace DRONER.Upgrades
{
    public class UpgradeButton : MonoBehaviour
    {
        [Header("Upgrade")]
        public string upgradeId;

        [Header("Single Text Mode (recommended)")]
        public bool useSingleText = true;
        public UniversalText singleText;

        [Header("Optional Separate Texts (ignored in single mode)")]
        public UniversalText titleText;
        public UniversalText priceText;
        public UniversalText statusText;
        public UniversalText actionText;

        private UpgradeManager mgr;

        private void Awake()
        {
            mgr = UpgradeManager.Instance;

            if (useSingleText)
            {
                singleText.TryAutoFind(transform);
            }
            else
            {
                titleText.TryAutoFind(transform);
                priceText.TryAutoFind(transform);
                statusText.TryAutoFind(transform);
                actionText.TryAutoFind(transform);
            }
        }

        private void OnEnable()
        {
            RefreshUI();
        }

        public void TriggerUpgrade()
        {
            if (mgr == null)
                mgr = UpgradeManager.Instance;

            if (mgr == null)
            {
                Debug.LogError("[UpgradeButton] UpgradeManager.Instance missing!");
                return;
            }

            mgr.OnBuyOrToggle(upgradeId);
            RefreshUI();
        }

        public void RefreshUI()
        {
            if (mgr == null)
                mgr = UpgradeManager.Instance;

            if (mgr == null || string.IsNullOrEmpty(upgradeId))
                return;

            var name = mgr.GetDisplayName(upgradeId);
            var purchased = mgr.IsPurchased(upgradeId);
            var enabled = mgr.IsEnabled(upgradeId);
            var cost = mgr.GetCost(upgradeId);

            //-----------------------------------------------------
            // SINGLE TEXT MODE (one text object)
            //-----------------------------------------------------
            if (useSingleText && singleText.HasAny)
            {
                string output;

                if (!purchased)
                {
                    // Not purchased → show Buy option
                    output =
                        name + "\n" +
                        "Price: " + CodeBank.FormatMoney(cost) + "\n" +
                        "Buy";
                }
                else
                {
                    // Purchased → only show Enable/Disable
                    string action = enabled ? "Disable" : "Enable";

                    output =
                        name + "\n" +
                        action;     // ONLY show one action line
                }

                singleText.Set(output);
                return;
            }

            //-----------------------------------------------------
            // MULTI TEXT MODE (fallback)
            //-----------------------------------------------------
            titleText.Set(name);

            if (!purchased)
            {
                priceText.Set("Price: " + CodeBank.FormatMoney(cost));
                statusText.Set("");
                actionText.Set("Buy");
            }
            else
            {
                // Purchased → only Enable/Disable
                priceText.Set("");
                statusText.Set("");
                actionText.Set(enabled ? "Disable" : "Enable");
            }
        }
    }

    // -----------------------------------------------------
    // Universal Text Handler (TMP, Legacy Text, TextMesh)
    // -----------------------------------------------------
    [System.Serializable]
    public class UniversalText
    {
        public TMP_Text tmp;
        public UnityEngine.UI.Text legacy;
        public TextMesh mesh;

        public bool HasAny =>
            tmp != null || legacy != null || mesh != null;

        public void Set(string value)
        {
            if (tmp) tmp.text = value;
            if (legacy) legacy.text = value;
            if (mesh) mesh.text = value;
        }

        public void TryAutoFind(Transform root)
        {
            if (HasAny) return;

            tmp = root.GetComponentInChildren<TMP_Text>(true);
            if (tmp) return;

            legacy = root.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (legacy) return;

            mesh = root.GetComponentInChildren<TextMesh>(true);
        }
    }
}
