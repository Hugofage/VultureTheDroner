using UnityEngine;

public class BombBillboard : MonoBehaviour
{
    private Camera MainCamera;

    void Start()
    {
        MainCamera = Camera.main;
    }

    void Update()
    {
        if (MainCamera)
        {
            transform.LookAt(MainCamera.transform);
        }
    }
}
