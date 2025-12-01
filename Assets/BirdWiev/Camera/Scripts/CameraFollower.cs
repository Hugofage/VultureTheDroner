using UnityEngine;

public class CameraFollower : MonoBehaviour
{
    public Transform target;        // The camera to follow
    public Vector3 rotationOffset;  // Offset in degrees (Euler angles)

    private Quaternion initialOffsetRotation;

    void Start()
    {
        if (target == null)
        {
            Debug.LogError("No target assigned to CameraFollower!");
            return;
        }

        // Create the rotation offset
        initialOffsetRotation = Quaternion.Euler(rotationOffset);
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        // Follow the position exactly
        transform.position = target.position;

        // Follow rotation + offset
        transform.rotation = target.rotation * initialOffsetRotation;
    }
}
