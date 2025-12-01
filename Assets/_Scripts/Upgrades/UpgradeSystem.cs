// DRONER/Upgrades/UpgradeManager.cs
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DRONER.Upgrades
{
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        [Header("Upgrade Definitions (set in Inspector)")]
        [SerializeField] private List<UpgradeDef> upgrades = new();

        [Header("Scene Integration")]
        [Tooltip("Re-apply tag toggles on every scene load.")]
        [SerializeField] private bool reapplyOnSceneLoad = true;

        [Header("Persistence")]
        [Tooltip("If a TimeManager exists, this script will save/load using its slot callbacks.")]
        [SerializeField] private bool useTimeManagerSlots = true;
        [SerializeField] private string defaultSlot = "Save1";
        [SerializeField] private string saveSuffix = "_UpgradesV1";

        // -------- NEW DEBUG FEATURE --------
        [Header("Debug")]
        [Tooltip("If enabled, all upgrades cost $0 and can be bought instantly.")]
        [SerializeField] private bool debugFreeUpgrades = false;
        // -----------------------------------

        // --------- Types ---------
        [Serializable]
        public class UpgradeDef
        {
            public string id;
            public string displayName;
            public int cost = 0;
            public string targetTag;
            public bool enabledByDefault = true;
        }

        [Serializable]
        private class UpgradeState { public bool purchased; public bool enabled; }

        [Serializable]
        private class SaveModel
        {
            public List<Item> items = new();
            [Serializable] public class Item { public string id; public bool purchased; public bool enabled; }
        }

        // -------- Runtime --------
        private readonly Dictionary<string, UpgradeState> state = new();
        private string currentSlot;

        // -------- Unity --------
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            foreach (var def in upgrades)
            {
                if (string.IsNullOrWhiteSpace(def.id)) continue;
                if (!state.ContainsKey(def.id))
                    state[def.id] = new UpgradeState();
            }

            BindTimeManagerHooks();
            currentSlot = defaultSlot;
            Load(currentSlot);

            if (reapplyOnSceneLoad)
                SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (reapplyOnSceneLoad)
                SceneManager.sceneLoaded -= OnSceneLoaded;

            UnbindTimeManagerHooks();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StartCoroutine(ApplyNextFrame());
        }

        private System.Collections.IEnumerator ApplyNextFrame()
        {
            yield return null;
            ApplyUpgradesInActiveScene();
        }

        // -------- Public API --------
        public void OnBuyOrToggle(string upgradeId)
        {
            if (string.IsNullOrWhiteSpace(upgradeId)) return;

            if (!IsPurchased(upgradeId))
                TryPurchase(upgradeId);
            else
                ToggleEnabled(upgradeId);
        }

        public bool IsPurchased(string id) =>
            state.TryGetValue(id, out var s) && s.purchased;

        public bool IsEnabled(string id) =>
            state.TryGetValue(id, out var s) && s.purchased && s.enabled;

        public int GetCost(string id) =>
            FindDef(id)?.cost ?? 0;

        public string GetDisplayName(string id) =>
            FindDef(id)?.displayName ?? id;

        public bool TryPurchase(string id)
        {
            var def = FindDef(id);
            if (def == null)
            {
                Debug.LogWarning($"[UpgradeManager] Upgrade '{id}' not found.");
                return false;
            }

            if (IsPurchased(id)) return true;

            var s = state[id];

            // -------- DEBUG MODE: FREE UPGRADES --------
            if (debugFreeUpgrades)
            {
                Debug.LogWarning($"[UpgradeManager] DEBUG: {id} purchased for FREE.");
                s.purchased = true;
                s.enabled = def.enabledByDefault;
                Save(currentSlot);
                ApplyToTag(def.targetTag, s.enabled);
                return true;
            }
            // -------------------------------------------

            var bank = BankManager.Instance;
            if (bank == null) return false;

            if (!bank.CanAfford(def.cost) || !bank.Withdraw(def.cost))
                return false;

            s.purchased = true;
            s.enabled = def.enabledByDefault;
            Save(currentSlot);
            ApplyToTag(def.targetTag, s.enabled);
            return true;
        }

        public void ToggleEnabled(string id) =>
            SetEnabled(id, !IsEnabled(id));

        public void SetEnabled(string id, bool enable)
        {
            if (!state.TryGetValue(id, out var s) || !s.purchased) return;

            s.enabled = enable;
            Save(currentSlot);

            var tag = FindDef(id)?.targetTag;
            ApplyToTag(tag, enable);
        }

        public void ApplyUpgradesInActiveScene()
        {
            foreach (var def in upgrades)
            {
                if (!state.TryGetValue(def.id, out var s)) continue;

                bool active = s.purchased && s.enabled;
                ApplyToTag(def.targetTag, active);
            }
        }

        // -------- Internals --------
        private UpgradeDef FindDef(string id) =>
            upgrades.Find(u => u.id == id);

        private void ApplyToTag(string tag, bool active)
        {
            if (string.IsNullOrWhiteSpace(tag)) return;

            GameObject[] targets;
            try { targets = GameObject.FindGameObjectsWithTag(tag); }
            catch { return; }

            foreach (var go in targets)
                if (go) go.SetActive(active);
        }

        // -------- Saving / Loading --------
        private string KeyFor(string slot) =>
            $"{slot}{saveSuffix}";

        private void Save(string slot)
        {
            var model = new SaveModel();

            foreach (var kvp in state)
                model.items.Add(new SaveModel.Item
                {
                    id = kvp.Key,
                    purchased = kvp.Value.purchased,
                    enabled = kvp.Value.enabled
                });

            PlayerPrefs.SetString(KeyFor(slot), JsonUtility.ToJson(model));
            PlayerPrefs.Save();
        }

        private void Load(string slot)
        {
            var key = KeyFor(slot);
            if (!PlayerPrefs.HasKey(key)) return;

            var json = PlayerPrefs.GetString(key);
            if (string.IsNullOrEmpty(json)) return;

            var model = JsonUtility.FromJson<SaveModel>(json);
            if (model?.items == null) return;

            foreach (var it in model.items)
            {
                if (!state.ContainsKey(it.id))
                    state[it.id] = new UpgradeState();

                state[it.id].purchased = it.purchased;
                state[it.id].enabled = it.enabled;
            }
        }

        // -------- TimeManager integration --------
        private void BindTimeManagerHooks()
        {
            if (!useTimeManagerSlots) return;

            var tm = DRONER.Managers.TimeManager.Instance;
            if (tm == null) return;

            tm.OnBeforeDaySave += HandleBeforeDaySave;
            tm.OnAfterDayLoad += HandleAfterDayLoad;
        }

        private void UnbindTimeManagerHooks()
        {
            if (!useTimeManagerSlots) return;

            var tm = DRONER.Managers.TimeManager.Instance;
            if (tm == null) return;

            tm.OnBeforeDaySave -= HandleBeforeDaySave;
            tm.OnAfterDayLoad -= HandleAfterDayLoad;
        }

        private void HandleBeforeDaySave(string slot)
        {
            currentSlot = string.IsNullOrEmpty(slot) ? defaultSlot : slot;
            Save(currentSlot);
        }

        private void HandleAfterDayLoad(string slot)
        {
            currentSlot = string.IsNullOrEmpty(slot) ? defaultSlot : slot;
            Load(currentSlot);
            ApplyUpgradesInActiveScene();
        }
    }
}
