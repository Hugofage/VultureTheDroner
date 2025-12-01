using UnityEngine;

namespace DRONER.Utils
{
    /// <summary>
    /// Utility class for common functionality used across the project
    /// </summary>
    public static class GameUtility
    {
        /// <summary>
        /// Safely finds a component in the scene, logging an error if not found
        /// </summary>
        public static T FindComponent<T>(string errorMessage = null) where T : Component
        {
            T component = Object.FindAnyObjectByType<T>();
            if (component == null && !string.IsNullOrEmpty(errorMessage))
            {
                Debug.LogError(errorMessage);
            }
            return component;
        }
        
        /// <summary>
        /// Gets or adds a component to a GameObject
        /// </summary>
        public static T GetOrAddComponent<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            if (component == null)
            {
                component = gameObject.AddComponent<T>();
            }
            return component;
        }
        
        /// <summary>
        /// Formats seconds into a time string (MM:SS or HH:MM:SS)
        /// </summary>
        public static string FormatTime(float totalSeconds, bool includeHours = false)
        {
            int hours = Mathf.FloorToInt(totalSeconds / 3600f);
            int minutes = Mathf.FloorToInt((totalSeconds % 3600f) / 60f);
            int seconds = Mathf.FloorToInt(totalSeconds % 60f);
            
            if (includeHours || hours > 0)
            {
                return string.Format("{0:00}:{1:00}:{2:00}", hours, minutes, seconds);
            }
            else
            {
                return string.Format("{0:00}:{1:00}", minutes, seconds);
            }
        }
        
        /// <summary>
        /// Returns a random point within a Circle
        /// </summary>
        public static Vector2 RandomPositionInCircle(Vector2 center, float radius)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Mathf.Sqrt(Random.Range(0f, 1f)) * radius;
            
            return center + new Vector2(
                distance * Mathf.Cos(angle),
                distance * Mathf.Sin(angle)
            );
        }
        
        /// <summary>
        /// Returns a random point within a Sphere
        /// </summary>
        public static Vector3 RandomPositionInSphere(Vector3 center, float radius)
        {
            return center + Random.insideUnitSphere * radius;
        }
        
        /// <summary>
        /// Returns true if the game is in editor mode
        /// </summary>
        public static bool IsEditor()
        {
            #if UNITY_EDITOR
                return true;
            #else
                return false;
            #endif
        }
    }
}
