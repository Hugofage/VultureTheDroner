using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persistent code storage (single-slot). Lazy singleton so kills in DRONEWORLD
/// save immediately even if the manager hasn't been placed in a scene.
/// </summary>
public class CodeBank : MonoBehaviour
{
    [Serializable]
    public class CodeEntry
    {
        public string code;
        public int bounty;
        public bool redeemed;
    }

    [Serializable]
    private class CodeList { public List<CodeEntry> items = new List<CodeEntry>(); }

    private static CodeBank _instance;
    public static CodeBank Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("CodeBank");
                _instance = go.AddComponent<CodeBank>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private readonly Dictionary<string, CodeEntry> map = new Dictionary<string, CodeEntry>();
    private System.Random rng = new System.Random();

    private const string Slot = "Save1";
    private const string Key = Slot + "_CodesJSON";

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    // -------------------------------------------------
    //  MONEY FORMATTING (commas + currency symbol)
    // -------------------------------------------------
    private const string CurrencySuffix = " CR";  // Change if needed (e.g. " $", " ₡", etc.)

    public static string FormatMoney(int amount)
    {
        return amount.ToString("N0") + CurrencySuffix;
    }

    // ---------- Public API ----------
    public string GenerateUniqueCode()
    {
        for (int i = 0; i < 1000; i++)
        {
            int v = rng.Next(10000, 100000); // 5-digit
            string s = v.ToString();
            if (!map.ContainsKey(s)) return s;
        }
        return UnityEngine.Random.Range(10000, 99999).ToString();
    }

    public void RegisterBounty(string code, int bounty)
    {
        if (string.IsNullOrEmpty(code)) return;
        if (!map.ContainsKey(code))
        {
            map.Add(code, new CodeEntry
            {
                code = code,
                bounty = Mathf.Max(0, bounty),
                redeemed = false
            });
            Save();
        }
    }

    public enum RedeemResult { Success, AlreadyRedeemed, NotFound }

    public RedeemResult TryRedeem(string code, out int bountyAwarded)
    {
        bountyAwarded = 0;
        if (string.IsNullOrEmpty(code)) return RedeemResult.NotFound;
        if (!map.TryGetValue(code, out var entry)) return RedeemResult.NotFound;
        if (entry.redeemed) return RedeemResult.AlreadyRedeemed;

        entry.redeemed = true;
        bountyAwarded = Mathf.Max(0, entry.bounty);
        Save();

        if (BankManager.Instance != null && bountyAwarded > 0)
        {
            // deposit raw number but formatting happens in UI
            BankManager.Instance.Deposit(bountyAwarded);

            // Optional: Debug log to show formatted money
            Debug.Log("Redeemed bounty: " + FormatMoney(bountyAwarded));
        }

        return RedeemResult.Success;
    }

    // ---------- Save/Load ----------
    private void Save()
    {
        var list = new CodeList();
        foreach (var kv in map) list.items.Add(kv.Value);
        string json = JsonUtility.ToJson(list);
        PlayerPrefs.SetString(Key, json);
        PlayerPrefs.Save();
    }

    private void Load()
    {
        map.Clear();
        string json = PlayerPrefs.GetString(Key, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var list = JsonUtility.FromJson<CodeList>(json);
                if (list != null && list.items != null)
                {
                    foreach (var e in list.items)
                    {
                        if (!string.IsNullOrEmpty(e.code) && !map.ContainsKey(e.code))
                            map.Add(e.code, e);
                    }
                }
            }
            catch
            {
                // ignore corrupt save
            }
        }
    }
}
