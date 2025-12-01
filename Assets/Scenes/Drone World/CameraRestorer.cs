using UnityEngine;

public class CameraRestorer : MonoBehaviour
{
    private void Start()
    {
        if (PlayerPrefs.HasKey("CamPosX"))
        {
            Transform camTransform = Camera.main.transform;

            // Get saved world position from PlayerPrefs
            Vector3 savedPosition = new Vector3(
                PlayerPrefs.GetFloat("CamPosX"),
                PlayerPrefs.GetFloat("CamPosY"),
                PlayerPrefs.GetFloat("CamPosZ")
            );

            // Get saved Y rotation
            float savedYRotation = PlayerPrefs.GetFloat("CamRotY");

            // Apply saved position in world space
            camTransform.position = savedPosition;

            // Apply saved Y rotation (without using localEulerAngles for world rotation)
            Quaternion savedRotation = Quaternion.Euler(0f, savedYRotation, 0f);
            camTransform.rotation = savedRotation;

            Debug.Log($"Camera restored: position={savedPosition}, Y-rot={savedYRotation}");
        }
    }

    // Public method for editor button
    public void ResetCameraToScenePosition()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            // Get the camera's world position
            Vector3 worldPosition = cam.transform.position;

            // Optionally, you can also reset the rotation (if needed)
            Vector3 currentEuler = cam.transform.localEulerAngles;
            cam.transform.localEulerAngles = new Vector3(0f, currentEuler.y, 0f);

            // Clear saved PlayerPrefs data
            PlayerPrefs.DeleteKey("CamPosX");
            PlayerPrefs.DeleteKey("CamPosY");
            PlayerPrefs.DeleteKey("CamPosZ");
            PlayerPrefs.DeleteKey("CamRotY");
            PlayerPrefs.Save();

            // Log the reset
            Debug.Log("Camera manually reset to world position: " + worldPosition);
        }
        else
        {
            Debug.LogWarning("Main Camera not found!");
        }
    }
}
