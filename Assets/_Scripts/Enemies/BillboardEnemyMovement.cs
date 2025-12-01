using System.Collections;
using UnityEngine;

public class BillboardEnemyMovement : MonoBehaviour
{
    public float moveSpeed = 2f;
    public float directionChangeInterval = 3f;
    public float idleChance = 0.3f;
    public float shootInterval = 5f;
    public float shootDuration = 2f;
    public float groundCheckDistance = 1.5f;

    public AudioSource shootAudioSource;
    public AudioClip shootClip;

    public Camera playerCamera;
    public float fireRange = 20f;

    private Vector3 moveDirection = Vector3.zero;
    private float timeSinceLastChange = 0f;
    private float timeSinceLastShot = 0f;

    private enum EnemyState { Moving, Shooting }
    private EnemyState currentState = EnemyState.Moving;

    private Rigidbody rb;
    private BillboardEnemyFiring firingScript;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb)
        {
            rb.isKinematic = true;   // prevent physics X/Z drift
            rb.useGravity = false;   // Y is managed by ground clamp
        }

        rb = GetComponent<Rigidbody>();
        firingScript = GetComponent<BillboardEnemyFiring>();

        if (playerCamera == null)
            playerCamera = Camera.main;

        PickNewDirection();
        // NOTE: No fixed Y caching — Y is managed externally (spawner/physics).
    }

    void Update()
    {
        if (currentState == EnemyState.Moving)
        {
            timeSinceLastChange += Time.deltaTime;

            if (timeSinceLastChange >= directionChangeInterval)
                PickNewDirection();

            // Move in XZ; preserve current Y (let other systems set it).
            Vector3 pos = transform.position;
            Vector3 next = pos + moveDirection * moveSpeed * Time.deltaTime;
            next.y = pos.y; // <-- keep Y unchanged
            transform.position = next;

            timeSinceLastShot += Time.deltaTime;
            if (timeSinceLastShot >= shootInterval)
            {
                if (IsCameraInRange())
                    StartCoroutine(ShootRoutine());
            }
        }
    }

    void PickNewDirection()
    {
        timeSinceLastChange = 0f;

        if (Random.value < idleChance)
        {
            moveDirection = Vector3.zero;
        }
        else
        {
            Vector2 randomDirection = Random.insideUnitCircle.normalized;
            moveDirection = new Vector3(randomDirection.x, 0f, randomDirection.y);
        }
    }

    bool IsCameraInRange()
    {
        if (playerCamera == null) return false;
        float distanceToCamera = Vector3.Distance(transform.position, playerCamera.transform.position);
        return distanceToCamera <= fireRange;
    }

    IEnumerator ShootRoutine()
    {
        currentState = EnemyState.Shooting;
        moveDirection = Vector3.zero;
        FreezeRigidbody(true);

        if (shootAudioSource != null && shootClip != null)
            shootAudioSource.PlayOneShot(shootClip);

        // Random vertical firing angle per burst (e.g., -10..10 degrees).
        float randomVerticalAngle = Random.Range(-10f, 10f);
        if (firingScript != null)
            firingScript.SetVerticalAngle(randomVerticalAngle);

        float shootTimer = 0f;
        float fireTimer = 0f;

        while (shootTimer < shootDuration)
        {
            shootTimer += Time.deltaTime;
            fireTimer += Time.deltaTime;

            if (firingScript != null && fireTimer >= firingScript.bulletFireRate)
            {
                firingScript.ShootBullet();
                fireTimer = 0f;
            }

            yield return null;
        }

        timeSinceLastShot = 0f;
        timeSinceLastChange = directionChangeInterval;
        PickNewDirection();
        currentState = EnemyState.Moving;

        FreezeRigidbody(false);
    }

    void FreezeRigidbody(bool freeze)
    {
        if (!rb) return;
        rb.isKinematic = freeze;
        if (freeze)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
