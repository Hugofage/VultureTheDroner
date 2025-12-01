using UnityEngine;

public class CaMove : MonoBehaviour
{
    public float moveSpeed = 5f; // Speed of the camera movement

    void Update()
    {
        // Get input from the keyboard
        float horizontal = Input.GetAxis("Horizontal"); // A/D or Left/Right Arrow
        float vertical = Input.GetAxis("Vertical"); // W/S or Up/Down Arrow

        // Create a movement vector
        Vector3 movement = new Vector3(horizontal, 0, vertical) * moveSpeed * Time.deltaTime;

        // Move the camera
        transform.Translate(movement);
    }
}
