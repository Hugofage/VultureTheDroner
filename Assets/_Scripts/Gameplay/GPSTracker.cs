using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorldToGPS : MonoBehaviour
{
    [Header("GPS Bounds")]
    public float minLatitude = 59.300000f;
    public float maxLatitude = 59.385340f;
    public float minLongitude = 18.000000f;
    public float maxLongitude = 18.160636f;

    [Header("Map Size (World Space)")]
    public float mapWidth = 10000f;
    public float mapHeight = 10000f;

    [Header("Output UI (optional)")]
    public Text legacyText;
    public TMP_Text tmpText;

    void Update()
    {
        float x = transform.position.x;  // world X
        float z = transform.position.z;  // world Z

        // Convert world-space → GPS
        float longitude = Remap(x, 0f, mapWidth, minLongitude, maxLongitude);
        float latitude = Remap(z, 0f, mapHeight, minLatitude, maxLatitude);

        string output = $"{latitude:F6}, {longitude:F6}";

        if (legacyText != null) legacyText.text = output;
        if (tmpText != null) tmpText.text = output;
    }

    float Remap(float value, float fromA, float toA, float fromB, float toB)
    {
        return fromB + (value - fromA) * (toB - fromB) / (toA - fromA);
    }
}
