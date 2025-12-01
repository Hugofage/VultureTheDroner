using UnityEngine;
using DRONER.Managers; // TimeManager
using DRONER.Gameplay; // DroneHealth

public class SuppliesManager : MonoBehaviour
{
    public static SuppliesManager Instance { get; private set; }

    [Header("Survival Toggle")]
    public bool survivalEnabled = false;

    [Header("Economy")]
    public int pricePerRation = 10;

    [Header("Consumption")]
    public int rationsOnNewGame = 1;
    public int dailyConsumption = 1;

    private int rations;
    private const string DefaultSlot = "Save1";

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        TryBindTimeHooks();
        LoadFromPrefs(DefaultSlot);
    }

    private void OnDisable()
    {
        UnbindTimeHooks();
    }

    public int GetRations() { return rations; }

    public bool BuyRations(int count)
    {
        if (count <= 0) return false;
        int cost = Mathf.Max(0, count) * Mathf.Max(0, pricePerRation);
        if (!BankManager.Instance || !BankManager.Instance.Withdraw(cost)) return false;
        rations += count;
        SaveImmediate(DefaultSlot);
        return true;
    }

    private void TryBindTimeHooks()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnBeforeDaySave += OnBeforeDaySave;
            TimeManager.Instance.OnAfterDayLoad += OnAfterDayLoad;
        }
    }

    private void UnbindTimeHooks()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnBeforeDaySave -= OnBeforeDaySave;
            TimeManager.Instance.OnAfterDayLoad -= OnAfterDayLoad;
        }
    }

    private void OnBeforeDaySave(string slot)
    {
        SaveImmediate(slot);
    }

    private void OnAfterDayLoad(string slot)
    {
        LoadFromPrefs(slot);
        if (!survivalEnabled) return;

        if (rations >= dailyConsumption)
        {
            rations -= dailyConsumption;
            SaveImmediate(slot);
            Debug.Log("[Supplies] Consumed " + dailyConsumption + ". Remaining: " + rations);
        }
        else
        {
            Debug.LogWarning("[Supplies] Out of rations on new day. Drone lost.");
            var dh = DroneHealth.Instance;
            if (dh != null)
            {
                int cur = dh.GetCurrentHealth();
                if (cur > 0) dh.TakeDamage(cur);
            }
        }
    }

    private void SaveImmediate(string slot)
    {
        PlayerPrefs.SetInt(slot + "_Rations", rations);
        PlayerPrefs.Save();
    }

    private void LoadFromPrefs(string slot)
    {
        string key = slot + "_Rations";
        if (!PlayerPrefs.HasKey(key))
        {
            rations = Mathf.Max(0, rationsOnNewGame);
            SaveImmediate(slot);
        }
        else
        {
            rations = PlayerPrefs.GetInt(key, Mathf.Max(0, rationsOnNewGame));
        }
    }


}