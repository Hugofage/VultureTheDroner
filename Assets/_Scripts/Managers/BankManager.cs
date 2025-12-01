using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;
using DRONER.Managers;

public class BankManager : MonoBehaviour
{
    public static BankManager Instance { get; private set; }

    [Header("Starting & UI")]
    [SerializeField] private int startingBalance = 0;

    // Money UI (legacy or TMP)
    [SerializeField] private Text legacyText;      // Money (legacy)
    [SerializeField] private TMP_Text tmpText;     // Money (TMP)

    [Tooltip("Auto-bind HUD texts/sliders by tag, even if canvas starts inactive.")]
    [SerializeField] private bool autoBindMoneyTextByTag = true;

    [Header("HUD Tags (optional)")]
    [SerializeField] private string moneyTextTag = "MoneyText";
    [SerializeField] private string bombsTextTag = "BombsText";
    [SerializeField] private string hungerTextTag = "HungerText";
    [SerializeField] private string hungerBarTag = "HungerBar";      // Slider (or parent)
    [SerializeField] private string hungerFillNameContains = "Fill"; // child Image name hint

    [Header("Auto-Rebind")]
    [SerializeField] private bool rebindOnSceneLoad = true;
    [SerializeField] private int rebindRetries = 3;
    [SerializeField] private float rebindRetryDelay = 0.25f;

    [Header("Inventory & Hunger")]
    [SerializeField] private int maxBombs = 3;
    [SerializeField] private int startingBombs = 0;

    [SerializeField] private float hungerMax = 100f;
    [SerializeField] private float startingHunger = 100f;

    [Header("Hunger Drain (Global)")]
    [Tooltip("Hunger drained every frame from this persistent manager, across all scenes.")]
    [SerializeField] private float globalHungerDrainPerSecond = 0.5f;

    [Header("Default Shop Prices")]
    [SerializeField] private int defaultBombPrice = 10;
    [SerializeField] private int defaultFoodPrice = 5;
    [SerializeField] private float defaultFoodRestore = 25f;

    [Header("Audio (optional)")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip foodBoughtSfx;

    [Header("Scene Switch on Hunger 0 (optional)")]
    [SerializeField] private bool loadSceneOnHungerZero = false;
    [SerializeField] private string sceneOnHungerZero = "GameOver";
    [SerializeField] private bool triggerOnceOnZero = true;
    private bool sceneTriggeredOnZero = false;

    [Header("Debug")]
    [SerializeField] private bool logVerbose = true;

    // Bombs/Hunger UI (optional)
    [SerializeField] private Text legacyBombsText;
    [SerializeField] private TMP_Text tmpBombsText;
    [SerializeField] private Text legacyHungerText;
    [SerializeField] private TMP_Text tmpHungerText;
    [SerializeField] private Slider hungerSlider;
    [SerializeField] private Image hungerFillImage;

    private int balance;
    private int bombs;
    private float hunger;

    private const string DefaultSlot = "Save1";

    public int Balance => balance;
    public int Bombs => bombs;
    public int MaxBombs => maxBombs;
    public float Hunger => hunger;
    public float HungerMax => hungerMax;
    public float Hunger01 => hungerMax > 0f ? Mathf.Clamp01(hunger / hungerMax) : 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (!sfxSource) sfxSource = GetComponent<AudioSource>();

        if (rebindOnSceneLoad)
            SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this && rebindOnSceneLoad)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnEnable()
    {
        TryBindTimeHooks();
        LoadFromPrefs(DefaultSlot);

        /// BOMB SLOT UPGRADE — CHECK ON LOAD
        ApplyUpgrade_BombSlots();

        if (logVerbose) Debug.Log($"[BankManager] Loaded from '{DefaultSlot}': money={balance}, bombs={bombs}/{maxBombs}, hunger={hunger:0}/{hungerMax:0}");

        TryAutoBindHUD();
        RefreshUI();
    }

    private void OnDisable()
    {
        UnbindTimeHooks();
        SaveImmediate(DefaultSlot);
    }

    private void Start()
    {
        TryAutoBindHUD();
        RefreshUI();
    }

    private void Update()
    {
        // Global hunger drain
        if (globalHungerDrainPerSecond > 0f && hunger > 0f)
        {
            float before = hunger;
            hunger = Mathf.Max(0f, hunger - globalHungerDrainPerSecond * Time.deltaTime);
            if (logVerbose && Mathf.Abs(before - hunger) > Mathf.Epsilon)
                Debug.Log($"[BankManager] Global drain → {before:0.0} -> {hunger:0.0}");
            if (hungerSlider || legacyHungerText || tmpHungerText || hungerFillImage) RefreshUI();
        }

        CheckHungerZeroAndMaybeLoad();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!rebindOnSceneLoad) return;
        if (logVerbose) Debug.Log($"[BankManager] Scene loaded: '{scene.name}'. Rebinding HUD…");
        StopAllCoroutines();
        StartCoroutine(Co_RebindHUDAfterScene());
    }

    private IEnumerator Co_RebindHUDAfterScene()
    {
        for (int i = 0; i <= rebindRetries; i++)
        {
            yield return null;
            TryAutoBindHUD();
            if ((legacyText || tmpText || legacyBombsText || tmpBombsText || legacyHungerText || tmpHungerText || hungerSlider || hungerFillImage))
            {
                RefreshUI();
                if (logVerbose) Debug.Log("[BankManager] HUD bound after scene load.");
                yield break;
            }
            if (rebindRetryDelay > 0f)
                yield return new WaitForSeconds(rebindRetryDelay);
        }
        if (logVerbose) Debug.LogWarning("[BankManager] Failed to bind HUD after retries.");
    }

    // ---------- Bomb Slot Upgrade Logic ----------
    /// <summary>
    /// Dynamically adjust maxBombs depending on the Bombslots upgrade.
    /// </summary>
    private void ApplyUpgrade_BombSlots()
    {
        var mgr = DRONER.Upgrades.UpgradeManager.Instance;

        if (mgr != null && mgr.IsEnabled("BombSlots"))
            maxBombs = 5;
        else
            maxBombs = 3;

        bombs = Mathf.Clamp(bombs, 0, maxBombs);
    }


    // ---------- Binding helpers (unchanged from your version) ----------
    private GameObject SafeFindWithTag(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return null;
        try { return GameObject.FindWithTag(tag); }
        catch { return null; }
    }

    public void TryAutoBindHUD()
    {
        if ((legacyText == null && tmpText == null))
            BindText(ref legacyText, ref tmpText, moneyTextTag, "Money");

        if ((legacyBombsText == null && tmpBombsText == null))
            BindText(ref legacyBombsText, ref tmpBombsText, bombsTextTag, "Bombs");

        if ((legacyHungerText == null && tmpHungerText == null))
            BindText(ref legacyHungerText, ref tmpHungerText, hungerTextTag, "Hunger");

        if (hungerSlider == null)
            BindSlider(ref hungerSlider, hungerBarTag, "Hunger");

        if (hungerFillImage == null)
            BindFillImage(ref hungerFillImage, hungerBarTag, hungerFillNameContains);
    }

    private void BindText(ref Text legacy, ref TMP_Text tmp, string tag, string nameContains)
    {
        if (autoBindMoneyTextByTag && !string.IsNullOrEmpty(tag))
        {
            var go = SafeFindWithTag(tag);
            if (go)
            {
                legacy = go.GetComponent<Text>() ?? go.GetComponentInChildren<Text>(true);
                tmp = tmp ?? go.GetComponent<TMP_Text>() ?? go.GetComponentInChildren<TMP_Text>(true);
                if (legacy || tmp) return;
            }
        }

        var activeGO = GameObject.Find(nameContains + "Text");
        if (activeGO)
        {
            legacy = activeGO.GetComponent<Text>() ?? activeGO.GetComponentInChildren<Text>(true);
            tmp = tmp ?? activeGO.GetComponent<TMP_Text>() ?? activeGO.GetComponentInChildren<TMP_Text>(true);
            if (legacy || tmp) return;
        }

        foreach (var t in Resources.FindObjectsOfTypeAll<Text>())
        {
            if (!t || !t.gameObject.scene.IsValid()) continue;
            if ((autoBindMoneyTextByTag && !string.IsNullOrEmpty(tag) && t.CompareTag(tag)) || t.name.Contains(nameContains))
            { legacy = t; return; }
        }
        foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (!t || !t.gameObject.scene.IsValid()) continue;
            if ((autoBindMoneyTextByTag && !string.IsNullOrEmpty(tag) && t.CompareTag(tag)) || t.name.Contains(nameContains))
            { tmp = t; return; }
        }
    }

    private void BindSlider(ref Slider slider, string tag, string nameContains)
    {
        if (autoBindMoneyTextByTag && !string.IsNullOrEmpty(tag))
        {
            var go = SafeFindWithTag(tag);
            if (go)
            {
                slider = go.GetComponent<Slider>() ?? go.GetComponentInChildren<Slider>(true);
                if (slider) { InitHungerSlider(slider); return; }
            }
        }

        var activeGO = GameObject.Find(nameContains + "Bar");
        if (activeGO)
        {
            slider = activeGO.GetComponent<Slider>() ?? activeGO.GetComponentInChildren<Slider>(true);
            if (slider) { InitHungerSlider(slider); return; }
        }

        foreach (var s in Resources.FindObjectsOfTypeAll<Slider>())
        {
            if (!s || !s.gameObject.scene.IsValid()) continue;
            if ((autoBindMoneyTextByTag && !string.IsNullOrEmpty(tag) && s.CompareTag(tag)) || s.name.Contains(nameContains))
            { slider = s; InitHungerSlider(slider); return; }
        }
    }

    private void InitHungerSlider(Slider s)
    {
        s.minValue = 0f;
        s.maxValue = 1f;
        s.wholeNumbers = false;
        s.direction = Slider.Direction.LeftToRight;
        s.interactable = false;
        s.value = Hunger01;
    }

    private void BindFillImage(ref Image img, string tag, string nameHint)
    {
        if (hungerSlider)
        {
            var images = hungerSlider.GetComponentsInChildren<Image>(true);
            foreach (var i in images)
            {
                if (i && i.name.IndexOf(nameHint, System.StringComparison.OrdinalIgnoreCase) >= 0)
                { img = i; InitFillImage(img); return; }
            }
        }

        if (autoBindMoneyTextByTag && !string.IsNullOrEmpty(tag))
        {
            var go = SafeFindWithTag(tag);
            if (go)
            {
                var images = go.GetComponentsInChildren<Image>(true);
                foreach (var i in images)
                {
                    if (i && i.name.IndexOf(nameHint, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    { img = i; InitFillImage(img); return; }
                }
            }
        }

        foreach (var i in Resources.FindObjectsOfTypeAll<Image>())
        {
            if (!i || !i.gameObject.scene.IsValid()) continue;
            if (i.name.IndexOf(nameHint, System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                (i.transform.parent && i.transform.parent.name.Contains("Hunger")))
            { img = i; InitFillImage(img); return; }
        }
    }

    private void InitFillImage(Image img)
    {
        if (img.type != Image.Type.Filled)
        {
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
        }
        img.fillAmount = Hunger01;
    }

    // ---------- Public API (money) ----------
    public bool CanAfford(int amount) => amount >= 0 && balance >= amount;

    public void Deposit(int amount)
    {
        if (amount <= 0) return;
        balance += amount;
        RefreshUI();
        SaveImmediate(DefaultSlot);
    }

    public bool Withdraw(int amount)
    {
        if (amount <= 0) return false;
        if (!CanAfford(amount)) return false;
        balance -= amount;
        RefreshUI();
        SaveImmediate(DefaultSlot);
        return true;
    }

    public void SetBalance(int amount)
    {
        balance = Mathf.Max(0, amount);
        RefreshUI();
        SaveImmediate(DefaultSlot);
    }

    // ---------- Public API (inventory & hunger) ----------
    public bool BuyBomb() => BuyBomb(defaultBombPrice);

    public bool BuyBomb(int price)
    {
        /// BOMB SLOT UPGRADE — CHECK BEFORE PURCHASING
        ApplyUpgrade_BombSlots();

        if (bombs >= maxBombs) return false;
        if (!Withdraw(price)) return false;

        bombs = Mathf.Min(maxBombs, bombs + 1);
        SaveImmediate(DefaultSlot);
        RefreshUI();
        return true;
    }

    public bool BuyFood() => BuyFood(defaultFoodPrice, defaultFoodRestore);

    public bool BuyFood(int price, float restore)
    {
        if (!Withdraw(price)) return false;

        hunger = Mathf.Min(hunger + Mathf.Max(0f, restore), hungerMax);

        if (foodBoughtSfx && sfxSource)
            sfxSource.PlayOneShot(foodBoughtSfx);

        SaveImmediate(DefaultSlot);
        RefreshUI();
        return true;
    }

    public bool ConsumeBombIfAvailable()
    {
        if (bombs <= 0) return false;
        bombs--;
        SaveImmediate(DefaultSlot);
        RefreshUI();
        return true;
    }

    public void SetBombs(int count, bool save = true)
    {
        bombs = Mathf.Clamp(count, 0, maxBombs);
        if (save) SaveImmediate(DefaultSlot);
        RefreshUI();
    }

    public void AddHunger(float delta, bool save = false)
    {
        hunger = Mathf.Clamp(hunger + delta, 0f, hungerMax);
        if (save) SaveImmediate(DefaultSlot);
        RefreshUI();
        CheckHungerZeroAndMaybeLoad();
    }

    public void SetHunger(float value, bool save = false)
    {
        hunger = Mathf.Clamp(value, 0f, hungerMax);
        if (save) SaveImmediate(DefaultSlot);
        RefreshUI();
        CheckHungerZeroAndMaybeLoad();
    }

    public void ResetForNewGame()
    {
        balance = startingBalance;
        bombs = Mathf.Clamp(startingBombs, 0, maxBombs);
        hunger = Mathf.Clamp(startingHunger, 0f, hungerMax);
        sceneTriggeredOnZero = false;
        SaveImmediate(DefaultSlot);
        RefreshUI();
    }

    public void ReloadFromCurrentSlot(bool refreshUI = true)
    {
        LoadFromPrefs(DefaultSlot);
        if (refreshUI) RefreshUI();
    }

    // ---------- UI WRAPPERS ----------
    public void BuyBombUI() { BuyBomb(); }
    public void BuyFoodUI() { BuyFood(); }

    public void BuySmallBelly() { BuyFood(20, 30f); }
    public void BuyHalfBelly() { BuyFood(30, 50f); }
    public void BuyBigBelly() { BuyFood(50, 70f); }
    public void BuyFullBelly() { BuyFood(60, 100f); }

    // ---------- TimeManager Integration ----------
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

    private void OnBeforeDaySave(string slot) { SaveImmediate(slot); }
    private void OnAfterDayLoad(string slot)
    {
        LoadFromPrefs(slot);

        /// BOMB SLOT UPGRADE — APPLY AGAIN AFTER LOAD
        ApplyUpgrade_BombSlots();

        TryAutoBindHUD();
        RefreshUI();
    }

    private void SaveImmediate(string slot)
    {
        PlayerPrefs.SetInt(slot + "_Bank", balance);
        PlayerPrefs.SetInt(slot + "_Bombs", bombs);
        PlayerPrefs.SetFloat(slot + "_Hunger", hunger);
        PlayerPrefs.Save();
    }

    private void LoadFromPrefs(string slot)
    {
        balance = PlayerPrefs.GetInt(slot + "_Bank", startingBalance);
        bombs = Mathf.Clamp(PlayerPrefs.GetInt(slot + "_Bombs", startingBombs), 0, maxBombs);
        hunger = Mathf.Clamp(PlayerPrefs.GetFloat(slot + "_Hunger", startingHunger), 0f, hungerMax);
    }

    private void RefreshUI()
    {
        if (legacyText) legacyText.text = balance.ToString();
        if (tmpText) tmpText.text = balance.ToString();

        string bombsStr = $"Current Amount Of Bombs: {bombs}";
        if (legacyBombsText) legacyBombsText.text = bombsStr;
        if (tmpBombsText) tmpBombsText.text = bombsStr;

        string hungerStr = Mathf.RoundToInt(hunger).ToString();
        if (legacyHungerText) legacyHungerText.text = hungerStr;
        if (tmpHungerText) tmpHungerText.text = hungerStr;

        if (hungerSlider)
        {
            hungerSlider.value = Hunger01;
        }

        if (hungerFillImage)
        {
            hungerFillImage.fillAmount = Hunger01;
        }
    }

    // ---------- Hunger Zero Logic ----------
    private void CheckHungerZeroAndMaybeLoad()
    {
        if (!loadSceneOnHungerZero)
            return;

        if (hunger > 0f)
        {
            if (sceneTriggeredOnZero && triggerOnceOnZero)
                sceneTriggeredOnZero = false;
            return;
        }

        if (!sceneTriggeredOnZero || !triggerOnceOnZero)
        {
            sceneTriggeredOnZero = true;
            TryLoadSceneOnHungerZero("hunger reached 0");
        }
    }

    private void TryLoadSceneOnHungerZero(string reason)
    {
        if (string.IsNullOrEmpty(sceneOnHungerZero))
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneOnHungerZero))
            return;

        if (Time.timeScale == 0f)
            Time.timeScale = 1f;

        SceneManager.LoadSceneAsync(sceneOnHungerZero, LoadSceneMode.Single);
    }
}
