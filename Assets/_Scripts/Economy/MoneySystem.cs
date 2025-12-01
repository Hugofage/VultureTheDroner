using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace DRONER.Economy
{
    public class MoneySystem : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_InputField codeInputField;
        [SerializeField] private Button submitButton;
        [SerializeField] private TMP_Text moneyDisplay;
        [SerializeField] private TMP_Text feedbackText;
        
        [Header("Money Settings")]
        [SerializeField] private int startingMoney = 100;
        [SerializeField] private int rewardAmount = 250;
        
        [Header("Soldier Code Configuration")]
        [SerializeField] private SoldierCode[] soldierCodes;
        
        // Internal state
        private int currentMoney;
        private HashSet<string> redeemedCodes = new HashSet<string>();
        
        // Singleton instance
        public static MoneySystem Instance { get; private set; }
        
        private void Awake()
        {
            // Singleton pattern
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            Instance = this;
            
            // Initialize money from PlayerPrefs or use starting amount
            currentMoney = PlayerPrefs.GetInt("PlayerMoney", startingMoney);
            
            // Load previously redeemed codes
            LoadRedeemedCodes();
            
            // Setup button event
            if (submitButton != null)
            {
                submitButton.onClick.AddListener(SubmitCode);
            }
            
            // Update UI
            UpdateMoneyDisplay();
        }
        
        private void Start()
        {
            ClearFeedback();
        }
        
        public void SubmitCode()
        {
            if (codeInputField == null) return;
            
            string code = codeInputField.text.Trim().ToUpper();
            
            // Clear the input field
            codeInputField.text = "";
            
            if (string.IsNullOrEmpty(code))
            {
                ShowFeedback("Please enter a code", Color.red);
                return;
            }
            
            // Check if code already redeemed
            if (redeemedCodes.Contains(code))
            {
                ShowFeedback("Code already redeemed", Color.red);
                return;
            }
            
            // Check if code is valid
            bool validCode = false;
            string soldierName = "";
            
            foreach (var soldierCode in soldierCodes)
            {
                if (soldierCode.code.ToUpper() == code)
                {
                    validCode = true;
                    soldierName = soldierCode.soldierName;
                    break;
                }
            }
            
            if (validCode)
            {
                // Add money and mark code as redeemed
                AddMoney(rewardAmount);
                redeemedCodes.Add(code);
                
                // Save redeemed codes
                SaveRedeemedCodes();
                
                // Show success message
                ShowFeedback($"Success! {soldierName}'s code verified. +{rewardAmount} credits", Color.green);
                
                // Play success sound if available
                if (DRONER.Managers.AudioManager.Instance != null)
                {
                    // Assuming there's a success sound clip accessible via AudioManager
                    // AudioManager.Instance.PlaySFX(successSound);
                }
            }
            else
            {
                // Invalid code
                ShowFeedback("Invalid code", Color.red);
                
                // Play error sound if available
                if (DRONER.Managers.AudioManager.Instance != null)
                {
                    // Assuming there's an error sound clip accessible via AudioManager
                    // AudioManager.Instance.PlaySFX(errorSound);
                }
            }
        }
        
        public void AddMoney(int amount)
        {
            currentMoney += amount;
            PlayerPrefs.SetInt("PlayerMoney", currentMoney);
            PlayerPrefs.Save();
            UpdateMoneyDisplay();
        }
        
        public void SpendMoney(int amount)
        {
            if (currentMoney >= amount)
            {
                currentMoney -= amount;
                PlayerPrefs.SetInt("PlayerMoney", currentMoney);
                PlayerPrefs.Save();
                UpdateMoneyDisplay();
                return;
            }
            
            // Not enough money
            ShowFeedback("Not enough credits", Color.red);
        }
        
        public bool CanAfford(int amount)
        {
            return currentMoney >= amount;
        }
        
        public int GetCurrentMoney()
        {
            return currentMoney;
        }
        
        private void UpdateMoneyDisplay()
        {
            if (moneyDisplay != null)
            {
                moneyDisplay.text = $"Credits: {currentMoney}";
            }
        }
        
        private void ShowFeedback(string message, Color color)
        {
            if (feedbackText != null)
            {
                feedbackText.text = message;
                feedbackText.color = color;
                
                // Cancel previous invoke if any
                CancelInvoke(nameof(ClearFeedback));
                
                // Clear after 3 seconds
                Invoke(nameof(ClearFeedback), 3f);
            }
        }
        
        private void ClearFeedback()
        {
            if (feedbackText != null)
            {
                feedbackText.text = "";
            }
        }
        
        private void SaveRedeemedCodes()
        {
            string[] codes = new string[redeemedCodes.Count];
            redeemedCodes.CopyTo(codes);
            string savedCodes = string.Join(",", codes);
            
            PlayerPrefs.SetString("RedeemedCodes", savedCodes);
            PlayerPrefs.Save();
        }
        
        private void LoadRedeemedCodes()
        {
            string savedCodes = PlayerPrefs.GetString("RedeemedCodes", "");
            
            if (!string.IsNullOrEmpty(savedCodes))
            {
                string[] codes = savedCodes.Split(',');
                
                foreach (string code in codes)
                {
                    if (!string.IsNullOrEmpty(code))
                    {
                        redeemedCodes.Add(code);
                    }
                }
            }
        }
    }
    
    [System.Serializable]
    public class SoldierCode
    {
        public string soldierName;
        public string code;
        [TextArea]
        public string description;
    }
}
