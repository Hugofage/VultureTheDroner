using UnityEngine;

public class KnobWithPivotControlPreserveRotation : MonoBehaviour
{
    public enum RotationAxis { X, Y, Z }

    [Header("Value Settings")]
    public float minValue = 0f;
    public float maxValue = 1f;
    public float value = 0.5f; // Starting value

    [Header("Rotation Limits (Degrees)")]
    public float minRotation = -90f;
    public float maxRotation = 90f;

    [Header("Sensitivity")]
    public float rotationSpeed = 5f;

    [Header("Knob Rotation Axis")]
    public RotationAxis rotationAxis = RotationAxis.Z;

    [Header("Object to Move")]
    public Transform targetToMove;
    public float minXOffset = 0f;
    public float maxXOffset = 5f;

    private float currentRotationOffset = 0f;
    private bool isDragging = false;
    private Quaternion originalRotation;
    private Vector3 originalTargetLocalPosition;

    void Start()
    {
        originalRotation = transform.localRotation;

        if (targetToMove != null)
            originalTargetLocalPosition = targetToMove.localPosition;

        float t = Mathf.InverseLerp(minValue, maxValue, value);
        currentRotationOffset = Mathf.Lerp(minRotation, maxRotation, t);

        ApplyKnobRotation();
        UpdateTargetPosition();
    }

    void OnMouseDown()
    {
        isDragging = true;
    }

    void OnMouseUp()
    {
        isDragging = false;
    }

    void Update()
    {
        if (isDragging)
        {
            float mouseDelta = Input.GetAxis("Mouse X") * rotationSpeed;
            currentRotationOffset = Mathf.Clamp(currentRotationOffset + mouseDelta, minRotation, maxRotation);

            float t = Mathf.InverseLerp(minRotation, maxRotation, currentRotationOffset);
            value = Mathf.Lerp(minValue, maxValue, t);

            ApplyKnobRotation();
            UpdateTargetPosition();
        }
    }

    void ApplyKnobRotation()
    {
        Vector3 axis = Vector3.forward; // Default to Z
        switch (rotationAxis)
        {
            case RotationAxis.X: axis = Vector3.right; break;
            case RotationAxis.Y: axis = Vector3.up; break;
            case RotationAxis.Z: axis = Vector3.forward; break;
        }

        Quaternion offsetRotation = Quaternion.AngleAxis(-currentRotationOffset, axis);
        transform.localRotation = originalRotation * offsetRotation;
    }

    void UpdateTargetPosition()
    {
        if (targetToMove != null)
        {
            float t = Mathf.InverseLerp(minValue, maxValue, value);
            float x = Mathf.Lerp(minXOffset, maxXOffset, t);
            targetToMove.localPosition = new Vector3(originalTargetLocalPosition.x + x, originalTargetLocalPosition.y, originalTargetLocalPosition.z);
        }
    }
}
