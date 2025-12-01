using UnityEngine;

public class PushTarget : MonoBehaviour
{
    private Vector3 pushDirection;
    private Vector3 startPoint;
    private float pushDistance;
    private float pushSpeed;
    private bool isPushing = true;

    private Vector3 targetPosition;

    public void Initialize(Vector3 direction, float distance, float speed, Vector3 explosionCenter)
    {
        pushDirection = direction;
        pushDistance = distance;
        pushSpeed = speed;
        startPoint = transform.position;
        targetPosition = startPoint + (pushDirection * pushDistance);
    }

    void Update()
    {
        if (isPushing)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, pushSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
            {
                isPushing = false;
                Destroy(this); // Remove this script once done
            }
        }
    }
}
