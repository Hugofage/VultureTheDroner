using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class CanvasStatePersist : MonoBehaviour
{
    [Tooltip("A unique key for this canvas across your game (e.g., 'MainHUD', 'PauseMenu').")]
    [SerializeField] private string stateKey = "MainCanvas";

    [Tooltip("If there's no saved state yet, start the canvas active?")]
    [SerializeField] private bool defaultActive = false;

    // Static memory shared across scenes for this play session.
    private static readonly Dictionary<string, bool> Saved = new();

    private void Awake()
    {
        // Apply the last known state (or default)
        bool active = defaultActive;
        if (Saved.TryGetValue(stateKey, out bool saved)) active = saved;

        // Important: we must set the *GameObject* active state, not just Canvas.enabled
        gameObject.SetActive(active);
    }

    private void OnEnable()
    {
        Saved[stateKey] = true;
    }

    private void OnDisable()
    {
        // OnDisable also runs when unloading a scene, so we capture the final state.
        Saved[stateKey] = false;
    }

    // Optional helper if you toggle via code:
    public void SetCanvasActive(bool value)
    {
        Saved[stateKey] = value;
        gameObject.SetActive(value);
    }
}
