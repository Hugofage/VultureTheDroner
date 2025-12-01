using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

[RequireComponent(typeof(AudioSource))]
public class SceneBasedSpatialAudio : MonoBehaviour
{
    [System.Serializable]
    public class SceneSettings
    {
        public string sceneName;
        [Range(0, 1)] public float spatialBlend = 0f;
        public Vector3 scenePosition = Vector3.zero;
        public Vector3 sceneRotationEuler = Vector3.zero;
        public bool applyTransform = true;
    }

    [Header("Original Scene Name")]
    public string originalSceneName;

    public List<SceneSettings> sceneSettings = new List<SceneSettings>();

    private static SceneBasedSpatialAudio Instance; // keep the first one
    private AudioSource audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // A persistent instance already exists; destroy newcomers
            Destroy(gameObject);
            return;
        }

        Instance = this;
        audioSource = GetComponent<AudioSource>();
        audioSource.loop = false; // never loop

        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        ApplySettingsForScene(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySettingsForScene(scene.name);
    }

    private void ApplySettingsForScene(string sceneName)
    {
        foreach (var setting in sceneSettings)
        {
            if (setting.sceneName == sceneName)
            {
                audioSource.spatialBlend = setting.spatialBlend;

                if (setting.applyTransform)
                {
                    transform.position = setting.scenePosition;
                    transform.rotation = Quaternion.Euler(setting.sceneRotationEuler);
                    Debug.Log($"{gameObject.name} moved to {setting.scenePosition} and rotation {setting.sceneRotationEuler} in scene '{sceneName}'");
                }

                Debug.Log($"{gameObject.name} applied audio settings for '{sceneName}': spatialBlend={setting.spatialBlend}");
                return;
            }
        }

        Debug.Log($"{gameObject.name} has no custom settings for scene '{sceneName}'");
    }

    private void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }
}
