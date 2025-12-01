using UnityEngine;

public class LootCodeInteractable : MonoBehaviour
{
    [SerializeField] private string code;
    [SerializeField] private float showSeconds = 5f;
    public bool debugLogs = true;

    [Header("Despawn on day change (no extra script needed)")]
    public bool persistUntilNextDay = true;
    public string timeManagerTag = "TimeManager";
    public int dayIndexBase = 1; // 1 if your first day is 1; 0 if your TM starts at 0.
    public float checkInterval = 0.5f; // seconds

    private int spawnDay = int.MinValue;
    private float nextCheckTime;
    private MonoBehaviour cachedTM;

    public void SetCode(string value)
    {
        code = value;
        // capture day at spawn if enabled
        if (persistUntilNextDay && spawnDay == int.MinValue)
            spawnDay = GetCurrentDaySafe();
    }

    private void Awake()
    {
        if (persistUntilNextDay && spawnDay == int.MinValue)
            spawnDay = GetCurrentDaySafe();
    }

    private void Update()
    {
        if (!persistUntilNextDay) return;
        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + checkInterval;

        int today = GetCurrentDaySafe();
        if (today != int.MinValue && spawnDay != int.MinValue && today != spawnDay)
        {
            if (debugLogs) Debug.Log($"[LootCode] Day changed {spawnDay}→{today}. Destroying corpse '{transform.root.name}'.");
            Destroy(transform.root.gameObject);
        }
    }

    private int GetCurrentDaySafe()
    {
        // Cache TimeManager by tag
        if (cachedTM == null)
        {
            var tmGO = GameObject.FindGameObjectWithTag(timeManagerTag);
            if (tmGO) cachedTM = tmGO.GetComponent<MonoBehaviour>();
            if (cachedTM == null) return int.MinValue;
        }

        try
        {
            var t = cachedTM.GetType();
            var p = t.GetProperty("CurrentDay") ?? t.GetProperty("Day") ?? t.GetProperty("DayNumber");
            if (p != null && p.PropertyType == typeof(int))
            {
                int raw = (int)p.GetValue(cachedTM, null);
                return raw + (dayIndexBase == 1 ? 1 : 0);
            }
        }
        catch { /* ignore */ }

        return int.MinValue;
    }

    private void OnMouseDown()
    {
        if (string.IsNullOrEmpty(code))
        {
            if (debugLogs) Debug.Log("[LootCode] Clicked corpse but code is empty.");
            return;
        }
        if (debugLogs) Debug.Log($"[LootCode] Clicked. Showing code={code} for {showSeconds}s");
        CodePopupUI.Instance.Show(code, showSeconds);
    }
}
