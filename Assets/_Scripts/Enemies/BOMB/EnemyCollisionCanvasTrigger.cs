using UnityEngine;
using TMPro;

public class EnemyCollisionCanvasTrigger : MonoBehaviour
{
    public GameObject canvasPrefab;  // Assign the canvas prefab here (prefab or in-scene object)
    private GameObject instantiatedCanvas;  // The active canvas object (either prefab instance or in-scene)

    private void Awake()
    {
        // Try to find a canvas in the scene by tag if not assigned
        if (canvasPrefab == null)
        {
            Canvas[] allCanvases = Resources.FindObjectsOfTypeAll<Canvas>();
            foreach (Canvas c in allCanvases)
            {
                if (c.CompareTag("UICanvas"))
                {
                    canvasPrefab = c.gameObject;
                    Debug.Log("Found inactive canvas by tag.");
                    break;
                }
            }

            if (canvasPrefab == null)
            {
                Debug.LogWarning("No canvas prefab assigned and no canvas found with tag 'UICanvas'.");
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("MainCamera"))
        {
            Debug.Log("Camera entered the trigger area.");

            if (canvasPrefab != null && instantiatedCanvas == null)
            {
                if (!canvasPrefab.scene.IsValid()) // It's a prefab asset
                {
                    Debug.Log("Instantiating canvas from prefab.");
                    instantiatedCanvas = Instantiate(canvasPrefab);
                }
                else // It's a disabled canvas already in the scene
                {
                    Debug.Log("Activating existing canvas in scene.");
                    canvasPrefab.SetActive(true);
                    instantiatedCanvas = canvasPrefab;
                }

                instantiatedCanvas.SetActive(true);

                // Force TMP text objects to update
                TMP_Text[] textFields = instantiatedCanvas.GetComponentsInChildren<TMP_Text>(true);
                foreach (var tmp in textFields)
                {
                    tmp.ForceMeshUpdate();
                }

                Debug.Log("Canvas active: " + instantiatedCanvas.activeInHierarchy);
                Debug.Log("TMP text objects found: " + textFields.Length);
            }
            else
            {
                Debug.LogWarning("Canvas prefab is not assigned or already activated.");
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("MainCamera"))
        {
            Debug.Log("Camera exited the trigger area, but canvas will not be disabled.");
        }
    }
}
