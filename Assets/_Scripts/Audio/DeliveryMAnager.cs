using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using DRONER.Managers;

public class DeliveryManager : MonoBehaviour
{
    public static DeliveryManager Instance { get; private set; }

    private const string DEFAULT_SLOT = "Save1";

    // PlayerPrefs keys
    private const string JOB_INDEX_KEY = "_DelJobIndex";
    private const string JOB_DAY_KEY = "_DelJobDay";

    [Header("Job Configuration")]
    [Tooltip("Number of pickup/delivery pairs in the game.")]
    public int totalJobs = 3;

    [Header("Reward")]
    public int deliveryReward = 60000;

    [Header("Prefabs")]
    public GameObject boxPrefab;
    public GameObject deliveryZonePrefab;

    [Header("Audio (Optional)")]
    public AudioClip pickupSFX;
    public AudioClip deliverySFX;
    public AudioSource audioSource;   // auto-created if missing

    [Header("Debug / Logging")]
    public bool debugLogs = true;

    // Internal state
    public int activeJobIndex = -1;
    private int jobGeneratedDay = -1;
    private bool hasPickedUp = false;

    private GameObject spawnedPickup;
    private GameObject spawnedDelivery;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnEnable()
    {
        LoadFromPrefs(DEFAULT_SLOT);
        if (debugLogs)
            Debug.Log($"[DeliveryManager] Loaded jobIndex={activeJobIndex}, jobDay={jobGeneratedDay}, pickedUp={hasPickedUp}");
    }

    private void Start()
    {
        // Ensure AudioSource
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        int today = GetCurrentDay();

        if (activeJobIndex < 0 || jobGeneratedDay != today)
        {
            if (debugLogs)
                Debug.Log($"[DeliveryManager] New Day Detected. Creating new job. Today={today}, PreviousDay={jobGeneratedDay}");
            InitializeDailyJob();
        }
        else
        {
            if (debugLogs)
                Debug.Log("[DeliveryManager] Same day. Keeping job index " + activeJobIndex);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(DelayedSpawnAfterScene());
    }

    private IEnumerator DelayedSpawnAfterScene()
    {
        yield return null;
        SpawnJobObjects();
    }

    // ---------------------------------------------------------
    // JOB INITIALIZATION
    // ---------------------------------------------------------
    public void InitializeDailyJob()
    {
        activeJobIndex = Random.Range(0, totalJobs);
        jobGeneratedDay = GetCurrentDay();
        hasPickedUp = false;

        if (debugLogs)
            Debug.Log($"[DeliveryManager] PICKED DAILY JOB → Index={activeJobIndex}, Day={jobGeneratedDay}");

        SaveImmediate(DEFAULT_SLOT);
    }

    private int GetCurrentDay()
    {
        return TimeManager.Instance != null ? TimeManager.Instance.currentDay : 0;
    }

    // ---------------------------------------------------------
    // OBJECT SPAWNING
    // ---------------------------------------------------------
    private void SpawnJobObjects()
    {
        if (activeJobIndex < 0)
        {
            if (debugLogs)
                Debug.LogWarning("[DeliveryManager] No active job set. Nothing to spawn.");
            return;
        }

        string pickupTag = "Pickup" + (activeJobIndex + 1);
        string deliveryTag = "Delivery" + (activeJobIndex + 1);

        GameObject pickupPoint = SafeFindWithTag(pickupTag);
        GameObject deliveryPoint = SafeFindWithTag(deliveryTag);

        if (debugLogs)
            Debug.Log($"[DeliveryManager] Looking for tags: {pickupTag} and {deliveryTag}");

        if (pickupPoint == null || deliveryPoint == null)
        {
            if (debugLogs)
                Debug.LogWarning("[DeliveryManager] This scene has no pickup/delivery objects for today's job.");
            return;
        }

        // Spawn pickup
        if (!hasPickedUp)
        {
            if (spawnedPickup != null) Destroy(spawnedPickup);
            spawnedPickup = Instantiate(boxPrefab, pickupPoint.transform.position, pickupPoint.transform.rotation);

            var pt = spawnedPickup.AddComponent<PickupTrigger>();
            pt.jobIndex = activeJobIndex;

            if (debugLogs)
                Debug.Log("[DeliveryManager] Spawned PICKUP at " + pickupPoint.name);
        }

        // Spawn delivery zone
        if (spawnedDelivery != null) Destroy(spawnedDelivery);
        spawnedDelivery = Instantiate(deliveryZonePrefab, deliveryPoint.transform.position, deliveryPoint.transform.rotation);

        var dt = spawnedDelivery.AddComponent<DeliveryTrigger>();
        dt.jobIndex = activeJobIndex;

        if (debugLogs)
            Debug.Log("[DeliveryManager] Spawned DELIVERY ZONE at " + deliveryPoint.name);
    }

    private GameObject SafeFindWithTag(string tag)
    {
        try { return GameObject.FindWithTag(tag); }
        catch { return null; }
    }

    // ---------------------------------------------------------
    // PICKUP AND DELIVERY LOGIC
    // ---------------------------------------------------------
    public void OnPickupTriggered(int jobIndex)
    {
        if (jobIndex != activeJobIndex) return;
        if (hasPickedUp) return;

        hasPickedUp = true;

        if (spawnedPickup != null)
            Destroy(spawnedPickup);

        // Play pickup sound
        if (pickupSFX != null && audioSource != null)
            audioSource.PlayOneShot(pickupSFX);

        if (debugLogs)
            Debug.Log("[DeliveryManager] BOX PICKED UP!");

        SaveImmediate(DEFAULT_SLOT);
    }

    public void OnDeliveryTriggered(int jobIndex)
    {
        if (jobIndex != activeJobIndex) return;
        if (!hasPickedUp) return;

        hasPickedUp = false;

        if (spawnedDelivery != null)
            Destroy(spawnedDelivery);

        // Reward money
        BankManager.Instance.Deposit(deliveryReward);

        // Play delivery sound
        if (deliverySFX != null && audioSource != null)
            audioSource.PlayOneShot(deliverySFX);

        if (debugLogs)
            Debug.Log($"[DeliveryManager] DELIVERY COMPLETE! +{deliveryReward}");

        SaveImmediate(DEFAULT_SLOT);
    }

    // ---------------------------------------------------------
    // SAVE / LOAD
    // ---------------------------------------------------------
    private void SaveImmediate(string slot)
    {
        PlayerPrefs.SetInt(slot + JOB_INDEX_KEY, activeJobIndex);
        PlayerPrefs.SetInt(slot + JOB_DAY_KEY, jobGeneratedDay);
        PlayerPrefs.SetInt(slot + "_DelHasPickedUp", hasPickedUp ? 1 : 0);
        PlayerPrefs.Save();

        if (debugLogs)
            Debug.Log("[DeliveryManager] State Saved.");
    }

    private void LoadFromPrefs(string slot)
    {
        activeJobIndex = PlayerPrefs.GetInt(slot + JOB_INDEX_KEY, -1);
        jobGeneratedDay = PlayerPrefs.GetInt(slot + JOB_DAY_KEY, -1);
        hasPickedUp = PlayerPrefs.GetInt(slot + "_DelHasPickedUp", 0) == 1;
    }
}

////////////////////////////////////////////////////////////////
//      PICKUP TRIGGER
////////////////////////////////////////////////////////////////
public class PickupTrigger : MonoBehaviour
{
    public int jobIndex;

    private void OnTriggerEnter(Collider other)
    {
        bool isCamera =
            other.CompareTag("MainCamera") ||
            (other.transform.parent != null && other.transform.parent.CompareTag("MainCamera")) ||
            (other.transform.root != null && other.transform.root.CompareTag("MainCamera"));

        Debug.Log($"[PickupTrigger] Trigger hit by: {other.name}, parent={other.transform.parent?.name}, root={other.transform.root?.name}, isCamera={isCamera}");

        if (isCamera)
            DeliveryManager.Instance.OnPickupTriggered(jobIndex);
    }
}

////////////////////////////////////////////////////////////////
//      DELIVERY TRIGGER
////////////////////////////////////////////////////////////////
public class DeliveryTrigger : MonoBehaviour
{
    public int jobIndex;

    private void OnTriggerEnter(Collider other)
    {
        bool isCamera =
            other.CompareTag("MainCamera") ||
            (other.transform.parent != null && other.transform.parent.CompareTag("MainCamera")) ||
            (other.transform.root != null && other.transform.root.CompareTag("MainCamera"));

        Debug.Log($"[DeliveryTrigger] Trigger hit by: {other.name}, parent={other.transform.parent?.name}, root={other.transform.root?.name}, isCamera={isCamera}");

        if (isCamera)
            DeliveryManager.Instance.OnDeliveryTriggered(jobIndex);
    }
}
