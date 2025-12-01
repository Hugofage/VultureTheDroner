using UnityEngine;
using UnityEngine.UI;
using DRONER.Gameplay;
using DRONER.Upgrades; // for UpgradeManager gating

public class BirdFirstPersonController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float maxMoveSpeed = 20f;
    public float moveAcceleration = 20f;
    public float moveDeceleration = 5f;
    public float maxTurnSpeed = 10f;
    public float turnAcceleration = 10f;
    public float turnDeceleration = 5f;

    [Header("Tilting Settings")]
    public float tiltAmount = 10f;
    public float tiltSmoothSpeed = 8f;

    [Header("Secondary Camera Settings")]
    public Camera secondaryCamera;
    public RawImage secondaryRawImage;

    [Header("Bomb Settings")]
    public GameObject bombPrefab;

    [Header("Ground Check Settings")]
    public float groundCheckDistance = 1.5f;

    [Header("Ground Collision Handling")]
    public float groundCollisionRadius = 0.5f;
    public LayerMask groundLayer;
    public float shakeIntensity = 0.2f;
    public float shakeSpeed = 30f;

    // --- Predictive obstacle blocking ---
    [Header("Obstacle Collision (Houses/Terrain)")]
    public float colliderRadius = 0.5f;
    public float skin = 0.05f;
    public LayerMask obstacleMask;
    [Range(0f, 1f)] public float bounceBackFactor = 0.5f;
    public float minImpactSpeedForDamage = 3f;
    public float damageCooldown = 5f;

    // --- Altitude & speed scaling ---
    [Header("Altitude & Speed Scaling (Local)")]
    public float minLocalHeight = 2f;
    public float maxLocalHeight = 200f;
    public float minSpeedAtMinHeight = 5f;
    public float maxSpeedAtMaxHeight = 40f;
    public AnimationCurve speedByHeightCurve;

    // ======= Audio =======
    [Header("Audio: Key Press SFX")]
    public AudioClip[] keyPressClips;
    public AudioSource oneShotSource;
    public bool randomizeKeyPitch = true;
    [Range(0.5f, 1.5f)] public float keyPitchMin = 0.96f;
    [Range(0.5f, 1.5f)] public float keyPitchMax = 1.04f;

    [Header("Audio: Movement Hold SFX")]
    public bool enableMovementSfx = true;
    public AudioClip movementClip;
    public AudioSource movementSource;

    [Header("Debug")]
    [SerializeField] private bool logVerbose = true;

    private Vector3 moveInput;
    private Vector3 currentMoveVelocity = Vector3.zero;
    private float rotationY = 0f;
    private float currentTurnSpeed = 0f;
    private float turnDirection = 0f;
    private float targetTiltX = 0f;
    private float targetTiltZ = 0f;
    private float currentTiltX = 0f;
    private float currentTiltZ = 0f;

    private bool secondaryCameraActive = false;
    private bool isTouchingGround = false;
    private float shakeOffset = 0f;
    private float shakeTimer = 0f;

    private DroneHealth _droneHealth;
    private float _nextDamageAllowedTime = 0f;

    private bool _movementSfxStarted = false;
    private bool _movementSfxPaused = false;

    private static readonly KeyCode[] _watchedKeys = new KeyCode[]
    {
        KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D,
        KeyCode.Space, KeyCode.E,
        KeyCode.LeftArrow, KeyCode.RightArrow,
        KeyCode.B, KeyCode.Return
    };

    // ====== DODGE SYSTEM ======
    [Header("Dodge Settings")]
    public float dodgeStrength = 40f;
    public float dodgeDuration = 0.12f;
    public float dodgeCooldown = 1f;

    [Tooltip("Optional SFX played when dodge starts")]
    public AudioClip dodgeSfx;
    public AudioSource dodgeSource;

    private bool isDodging = false;
    private float nextDodgeTime = 0f;
    private Vector3 dodgeVelocity;
    // ==========================

    // -------------------------------------------------------
    // NEW: True world velocity for predictive aiming
    // -------------------------------------------------------
    public Vector3 WorldVelocity { get; private set; }
    private Vector3 _lastWorldPos;


    void Start()
    {
        if (secondaryCamera)
            secondaryCamera.gameObject.SetActive(false);

        if (secondaryRawImage)
            secondaryRawImage.enabled = false;

        rotationY = transform.eulerAngles.y;

        if (speedByHeightCurve == null || speedByHeightCurve.length == 0)
        {
            speedByHeightCurve = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(1f, 1f)
            );
        }

        _droneHealth = GetComponent<DroneHealth>();

        if (oneShotSource == null)
        {
            oneShotSource = gameObject.AddComponent<AudioSource>();
            oneShotSource.playOnAwake = false;
            oneShotSource.loop = false;
            oneShotSource.spatialBlend = 1f;
        }

        if (movementSource == null)
            movementSource = gameObject.AddComponent<AudioSource>();

        movementSource.playOnAwake = false;
        movementSource.loop = false;
        movementSource.clip = movementClip;
        movementSource.spatialBlend = 0f;
        movementSource.dopplerLevel = 0f;
        if (movementSource.volume <= 0f) movementSource.volume = 1f;

        // ===== DODGE AUDIO =====
        if (dodgeSource == null)
        {
            dodgeSource = gameObject.AddComponent<AudioSource>();
            dodgeSource.playOnAwake = false;
            dodgeSource.spatialBlend = 1f;
        }

        // NEW: initialize world velocity tracking
        _lastWorldPos = transform.position;
    }


    void Update()
    {
        CheckGroundCollision();
        HandleMovementInput();
        HandleRotationInput();
        HandleDodgeInput();

        Move();
        ApplyTilting();
        HandleSecondaryCameraToggle();
        HandleBombSpawn();

        HandleKeyPressSfx();
        UpdateMovementSfx(IsMovementKeyHeld());
    }


    // =============================
    //         DODGE INPUT
    // =============================
    private void HandleDodgeInput()
    {
        if (!UpgradeManager.Instance.IsEnabled("Dodge"))
            return;

        if (isDodging)
            return;

        if (Time.time < nextDodgeTime)
            return;

        if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            if (moveInput.sqrMagnitude < 0.1f)
                return;

            Quaternion yawRot = Quaternion.Euler(0f, rotationY, 0f);
            Vector3 worldDir = yawRot * moveInput;

            dodgeVelocity = worldDir * dodgeStrength;
            currentMoveVelocity = dodgeVelocity;

            isDodging = true;
            nextDodgeTime = Time.time + dodgeCooldown;

            if (dodgeSfx != null && dodgeSource != null)
                dodgeSource.PlayOneShot(dodgeSfx);

            StartCoroutine(EndDodge());
        }
    }

    private System.Collections.IEnumerator EndDodge()
    {
        yield return new WaitForSeconds(dodgeDuration);
        isDodging = false;
    }


    // =============================
    //          MOVEMENT
    // =============================
    private void HandleMovementInput()
    {
        moveInput = Vector3.zero;

        if (!isTouchingGround)
        {
            if (Input.GetKey(KeyCode.W)) moveInput += Vector3.forward;
            if (Input.GetKey(KeyCode.S)) moveInput -= Vector3.forward;
            if (Input.GetKey(KeyCode.A)) moveInput -= Vector3.right;
            if (Input.GetKey(KeyCode.D)) moveInput += Vector3.right;
            if (Input.GetKey(KeyCode.Space)) moveInput += Vector3.up;
            if (Input.GetKey(KeyCode.E)) moveInput -= Vector3.up;
        }
        else
        {
            if (Input.GetKey(KeyCode.Space)) moveInput += Vector3.up;
        }

        moveInput = moveInput.normalized;
    }


    private void HandleRotationInput()
    {
        turnDirection = 0f;

        if (!isTouchingGround)
        {
            if (Input.GetKey(KeyCode.LeftArrow)) turnDirection = -1f;
            if (Input.GetKey(KeyCode.RightArrow)) turnDirection = 1f;
        }

        if (turnDirection != 0f)
            currentTurnSpeed = maxTurnSpeed;
        else
            currentTurnSpeed = Mathf.MoveTowards(currentTurnSpeed, 0f, turnDeceleration * Time.deltaTime);

        rotationY += turnDirection * currentTurnSpeed * Time.deltaTime;
    }


    private void Move()
    {
        Quaternion yawRotation = Quaternion.Euler(0f, rotationY, 0f);
        Vector3 desiredMoveDir = yawRotation * moveInput;

        if (isDodging)
        {
            currentMoveVelocity = dodgeVelocity;
            ApplyMovementDisplacement();
            return;
        }

        float localY = transform.localPosition.y;
        float t = Mathf.InverseLerp(minLocalHeight, maxLocalHeight, localY);
        float curveFactor = speedByHeightCurve.Evaluate(t);

        float altitudeScaledSpeed = Mathf.Lerp(minSpeedAtMinHeight, maxSpeedAtMaxHeight, curveFactor);
        float baseSpeed = Mathf.Min(altitudeScaledSpeed, maxMoveSpeed);

        Vector3 targetVelocity = desiredMoveDir * baseSpeed;

        currentMoveVelocity = Vector3.Lerp(currentMoveVelocity, targetVelocity, moveAcceleration * Time.deltaTime);

        if (moveInput == Vector3.zero)
            currentMoveVelocity = Vector3.MoveTowards(currentMoveVelocity, Vector3.zero, moveDeceleration * Time.deltaTime);

        ApplyMovementDisplacement();
    }


    private void ApplyMovementDisplacement()
    {
        Vector3 displacement = currentMoveVelocity * Time.deltaTime;
        float distance = displacement.magnitude;
        Vector3 newWorldPos = transform.position;

        if (distance > 0.0001f)
        {
            Vector3 dir = displacement.normalized;

            if (Physics.SphereCast(transform.position, colliderRadius, dir,
                out RaycastHit hit, distance + skin, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 safePos = hit.point + hit.normal * (colliderRadius + skin);
                newWorldPos = safePos;

                Vector3 reflected = Vector3.Reflect(currentMoveVelocity, hit.normal) * bounceBackFactor;

                bool canDamage = _droneHealth != null
                                 && currentMoveVelocity.magnitude >= minImpactSpeedForDamage
                                 && Time.time >= _nextDamageAllowedTime;

                if (canDamage)
                {
                    _droneHealth.TakeDamage(1);
                    _nextDamageAllowedTime = Time.time + damageCooldown;
                }

                currentMoveVelocity = reflected;
            }
            else
            {
                newWorldPos = transform.position + displacement;
            }
        }

        if (Physics.Raycast(newWorldPos, Vector3.down, out RaycastHit hitGround, groundCheckDistance, ~0,
            QueryTriggerInteraction.Ignore))
        {
            newWorldPos.y = Mathf.Max(newWorldPos.y, hitGround.point.y + groundCheckDistance);
        }

        if (isTouchingGround)
        {
            shakeTimer += Time.deltaTime * shakeSpeed;
            shakeOffset = Mathf.Sin(shakeTimer) * shakeIntensity;
            newWorldPos.y += shakeOffset;
        }

        Transform parent = transform.parent;
        Vector3 newLocalPos = parent ? parent.InverseTransformPoint(newWorldPos) : newWorldPos;

        newLocalPos.y = Mathf.Clamp(newLocalPos.y, minLocalHeight, maxLocalHeight);

        transform.localPosition = newLocalPos;

        // -------------------------------------------------------
        // NEW: update world velocity correctly
        // -------------------------------------------------------
        Vector3 worldPos = transform.position;
        WorldVelocity = (worldPos - _lastWorldPos) / Time.deltaTime;
        _lastWorldPos = worldPos;
    }


    // ================================
    //           TILTING
    // ================================
    private void ApplyTilting()
    {
        targetTiltX = moveInput.z * tiltAmount;
        targetTiltZ = moveInput.x * -tiltAmount;

        currentTiltX = Mathf.Lerp(currentTiltX, targetTiltX, Time.deltaTime * tiltSmoothSpeed);
        currentTiltZ = Mathf.Lerp(currentTiltZ, targetTiltZ, Time.deltaTime * tiltSmoothSpeed);

        if (moveInput == Vector3.zero)
        {
            currentTiltX = Mathf.MoveTowards(currentTiltX, 0f, Time.deltaTime * tiltSmoothSpeed);
            currentTiltZ = Mathf.MoveTowards(currentTiltZ, 0f, Time.deltaTime * tiltSmoothSpeed);
        }

        transform.rotation = Quaternion.Euler(currentTiltX, rotationY, currentTiltZ);
    }


    // ================================
    //        GROUND CHECK
    // ================================
    private void CheckGroundCollision()
    {
        Vector3 checkPosition = transform.position;
        isTouchingGround = Physics.CheckSphere(checkPosition, groundCollisionRadius, groundLayer);

        if (!isTouchingGround)
        {
            shakeTimer = 0f;
            shakeOffset = 0f;
        }
    }


    // ================================
    //      CAMERA TOGGLE
    // ================================
    private void HandleSecondaryCameraToggle()
    {
        if (Input.GetKeyDown(KeyCode.B))
        {
            secondaryCameraActive = !secondaryCameraActive;

            if (secondaryCamera)
                secondaryCamera.gameObject.SetActive(secondaryCameraActive);

            if (secondaryRawImage)
                secondaryRawImage.enabled = secondaryCameraActive;
        }
    }


    // ================================
    //           BOMBS
    // ================================
    private void HandleBombSpawn()
    {
        if (Input.GetKeyDown(KeyCode.Return))
        {
            if (BankManager.Instance == null)
            {
                Debug.LogWarning("[Bird] BankManager missing.");
                return;
            }

            if (!BankManager.Instance.ConsumeBombIfAvailable())
            {
                if (logVerbose) Debug.Log("[Bird] No bombs.");
                return;
            }

            if (bombPrefab != null)
            {
                Vector3 cameraPosition = transform.position;
                Vector3 cameraForward = transform.forward;
                Vector3 cameraRight = transform.right;

                float spawnDistance = 2f;

                Vector3 spawnOffset;
                if (Mathf.Abs(transform.rotation.eulerAngles.x) > 1f ||
                    Mathf.Abs(transform.rotation.eulerAngles.z) > 1f)
                {
                    spawnOffset = new Vector3(
                        cameraRight.x * spawnDistance,
                        -1f,
                        cameraForward.z * spawnDistance
                    );
                }
                else
                {
                    spawnOffset = new Vector3(0f, -1f, spawnDistance);
                }

                Vector3 spawnPosition = cameraPosition + spawnOffset;

                Instantiate(bombPrefab, spawnPosition, Quaternion.identity);
            }
        }
    }


    // ================================
    //            AUDIO
    // ================================
    private void HandleKeyPressSfx()
    {
        if (keyPressClips == null || keyPressClips.Length == 0 || oneShotSource == null)
            return;

        bool anyKeyDown = false;
        for (int i = 0; i < _watchedKeys.Length; i++)
        {
            if (Input.GetKeyDown(_watchedKeys[i]))
            {
                anyKeyDown = true;
                break;
            }
        }

        if (!anyKeyDown) return;

        var clip = keyPressClips[Random.Range(0, keyPressClips.Length)];
        if (clip == null) return;

        float originalPitch = oneShotSource.pitch;
        if (randomizeKeyPitch)
            oneShotSource.pitch = Random.Range(keyPitchMin, keyPitchMax);

        oneShotSource.PlayOneShot(clip);
        oneShotSource.pitch = originalPitch;
    }


    private void UpdateMovementSfx(bool isMoving)
    {
        if (!enableMovementSfx || movementClip == null || movementSource == null)
            return;

        if (movementSource.clip != movementClip)
            movementSource.clip = movementClip;

        if (isMoving)
        {
            if (!_movementSfxStarted)
            {
                movementSource.time = 0f;
                movementSource.Play();
                _movementSfxStarted = true;
                _movementSfxPaused = false;
                return;
            }

            if (_movementSfxPaused)
            {
                movementSource.UnPause();
                _movementSfxPaused = false;
                return;
            }

            if (!movementSource.isPlaying)
            {
                movementSource.time = 0f;
                movementSource.Play();
            }
        }
        else
        {
            if (_movementSfxStarted && movementSource.isPlaying)
            {
                movementSource.Pause();
                _movementSfxPaused = true;
            }
        }
    }


    private static bool IsMovementKeyHeld()
    {
        return Input.GetKey(KeyCode.W) ||
               Input.GetKey(KeyCode.A) ||
               Input.GetKey(KeyCode.S) ||
               Input.GetKey(KeyCode.D) ||
               Input.GetKey(KeyCode.Space) ||
               Input.GetKey(KeyCode.E);
    }


    public void SyncFromWorldRotation(Quaternion q, bool copyTilt = true)
    {
        var e = q.eulerAngles;

        rotationY = e.y;

        if (copyTilt)
        {
            currentTiltX = targetTiltX = e.x;
            currentTiltZ = targetTiltZ = e.z;
        }
        else
        {
            currentTiltX = targetTiltX = 0f;
            currentTiltZ = targetTiltZ = 0f;
        }

        transform.rotation = Quaternion.Euler(currentTiltX, rotationY, currentTiltZ);
    }
}
