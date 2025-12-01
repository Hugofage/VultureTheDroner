using UnityEngine;

public class BillboardEnemyFiring : MonoBehaviour
{
    public GameObject bulletPrefab;
    public float bulletSpeed = 30f;
    public float bulletFireRate = 0.05f;
    public float bulletLifetime = 10f;
    public float heightMultiplier = 0.5f;

    public Camera playerCamera;

    private float verticalAngleOffset = 0f; // ← new

    void Start()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
    }

    public void SetVerticalAngle(float angle) // ← new
    {
        verticalAngleOffset = angle;
    }

    public void ShootBullet()
    {
        if (bulletPrefab != null)
        {
            Vector3 cameraPosition = playerCamera.transform.position;
            Vector3 directionToCamera = (cameraPosition - transform.position).normalized;

            // Apply vertical angle offset to direction
            Quaternion rotationWithVerticalOffset = Quaternion.LookRotation(directionToCamera);
            rotationWithVerticalOffset *= Quaternion.Euler(verticalAngleOffset, 0f, 0f); // ← apply pitch

            Vector3 shootDirection = rotationWithVerticalOffset * Vector3.forward;

            Vector3 firePosition = transform.position + Vector3.up * 1.5f;

            GameObject bullet = Instantiate(bulletPrefab, firePosition, Quaternion.LookRotation(shootDirection));

            Rigidbody rbBullet = bullet.GetComponent<Rigidbody>();
            if (rbBullet != null)
            {
                rbBullet.isKinematic = true;
            }

            BulletMovement bulletMovement = bullet.GetComponent<BulletMovement>();
            if (bulletMovement == null)
            {
                bulletMovement = bullet.AddComponent<BulletMovement>();
            }
            bulletMovement.speed = bulletSpeed;

            Destroy(bullet, bulletLifetime);
        }
        else
        {
            Debug.LogWarning("Bullet Prefab not assigned!");
        }
    }
}
