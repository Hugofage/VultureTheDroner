
using UnityEngine;

public class CameraJitter : MonoBehaviour
{
    public float jitterAmount = 0.005f;

    void LateUpdate()
    {
        Vector3 originalPosition = transform.position;
        transform.position = new Vector3(
            originalPosition.x + Random.Range(-jitterAmount, jitterAmount),
            originalPosition.y + Random.Range(-jitterAmount, jitterAmount),
            originalPosition.z + Random.Range(-jitterAmount, jitterAmount)
        );
    }
}
