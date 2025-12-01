using UnityEngine;
using System.Collections.Generic;

namespace DRONER.UI
{
    /// <summary>
    /// Class to handle creating and displaying the HUD damage effects (cracks)
    /// </summary>
    public class HUDDamageEffects : MonoBehaviour
    {
        [Header("Crack Settings")]
        [SerializeField] private List<GameObject> crackPrefabs; // Different crack patterns
        [SerializeField] private Transform crackContainer; // Parent for instantiated cracks
        [SerializeField] private int maxCracks = 3; // Maximum number of cracks to display
        
        [Header("Placement Settings")]
        [SerializeField] private float minDistance = 100f; // Minimum distance between cracks
        [SerializeField] private RectTransform screenBounds; // Reference to screen area for placing cracks
        
        // Tracking
        private List<GameObject> activeCracks = new List<GameObject>();
        
        private void Start()
        {
            // Subscribe to drone health events
            DRONER.Gameplay.DroneHealth.OnDroneDamaged += OnDroneDamaged;
            DRONER.Gameplay.DroneHealth.OnDroneDestroyed += OnDroneDestroyed;
            
            // Clear any existing cracks
            ClearAllCracks();
            
            // If no screen bounds set, use this transform
            if (screenBounds == null)
            {
                screenBounds = GetComponent<RectTransform>();
            }
        }
        
        private void OnDestroy()
        {
            // Unsubscribe from events
            DRONER.Gameplay.DroneHealth.OnDroneDamaged -= OnDroneDamaged;
            DRONER.Gameplay.DroneHealth.OnDroneDestroyed -= OnDroneDestroyed;
        }
        
        private void OnDroneDamaged(int healthRemaining)
        {
            // Add a crack when damaged
            AddCrack();
            
            // Camera shake could be triggered here
        }
        
        private void OnDroneDestroyed(int healthRemaining)
        {
            // Show maximum damage
            SetCrackLevel(maxCracks);
            
            // Additional effects for destruction could be added here
        }
        
        /// <summary>
        /// Sets the number of visible cracks to match the given level
        /// </summary>
        public void SetCrackLevel(int level)
        {
            // Clamp level to valid range
            level = Mathf.Clamp(level, 0, maxCracks);
            
            // Clear existing cracks
            ClearAllCracks();
            
            // Add the appropriate number of cracks
            for (int i = 0; i < level; i++)
            {
                AddCrack();
            }
        }
        
        /// <summary>
        /// Adds a random crack at a random position
        /// </summary>
        private void AddCrack()
        {
            if (crackPrefabs == null || crackPrefabs.Count == 0 || activeCracks.Count >= maxCracks)
            {
                return;
            }
            
            // Choose a random crack prefab
            GameObject crackPrefab = crackPrefabs[Random.Range(0, crackPrefabs.Count)];
            
            // Find a suitable position
            Vector2 position = FindCrackPosition();
            
            // Create the crack
            GameObject crack = Instantiate(crackPrefab, crackContainer);
            RectTransform rectTransform = crack.GetComponent<RectTransform>();
            
            if (rectTransform != null)
            {
                // Set position
                rectTransform.anchoredPosition = position;
                
                // Random rotation
                rectTransform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
                
                // Random scale variation
                float scale = Random.Range(0.8f, 1.2f);
                rectTransform.localScale = new Vector3(scale, scale, 1);
            }
            
            // Add to tracking list
            activeCracks.Add(crack);
        }
        
        /// <summary>
        /// Finds a suitable position for a new crack
        /// </summary>
        private Vector2 FindCrackPosition()
        {
            // Default to center if no bounds
            if (screenBounds == null)
            {
                return Vector2.zero;
            }
            
            // Try a limited number of times to find a good position
            for (int attempts = 0; attempts < 30; attempts++)
            {
                // Get random position within bounds
                float x = Random.Range(-screenBounds.rect.width * 0.4f, screenBounds.rect.width * 0.4f);
                float y = Random.Range(-screenBounds.rect.height * 0.4f, screenBounds.rect.height * 0.4f);
                Vector2 position = new Vector2(x, y);
                
                // Check if this position is far enough from existing cracks
                bool validPosition = true;
                foreach (GameObject crack in activeCracks)
                {
                    if (crack == null) continue;
                    
                    RectTransform crackTransform = crack.GetComponent<RectTransform>();
                    if (crackTransform != null)
                    {
                        float distance = Vector2.Distance(position, crackTransform.anchoredPosition);
                        if (distance < minDistance)
                        {
                            validPosition = false;
                            break;
                        }
                    }
                }
                
                if (validPosition)
                {
                    return position;
                }
            }
            
            // If we couldn't find a good position, just return a random one
            return new Vector2(
                Random.Range(-screenBounds.rect.width * 0.4f, screenBounds.rect.width * 0.4f),
                Random.Range(-screenBounds.rect.height * 0.4f, screenBounds.rect.height * 0.4f)
            );
        }
        
        /// <summary>
        /// Removes all active cracks
        /// </summary>
        public void ClearAllCracks()
        {
            foreach (GameObject crack in activeCracks)
            {
                if (crack != null)
                {
                    Destroy(crack);
                }
            }
            
            activeCracks.Clear();
        }
    }
}
