using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerRotatorController : MonoBehaviour
{
    [Header("References")]
    public Transform levelRoot;

    [Header("Fall & Rotation Safety")]
    public float maxFallDistance = 35f;
    public float postRotationGraceDuration = 0.35f;

    public float CurrentSpeed { get; private set; }
    public float SpeedRatio { get; private set; }
    public float VerticalVelocity { get; private set; }
    public int CurrentRotationStep { get; private set; }
    public bool IsDangerSpeed { get; private set; }
    public bool IsGrounded { get; private set; }
    public int FacingDirection { get; private set; } = 1;

    private Rigidbody2D _rb;
    private BoxCollider2D _col;

    private InputAction _moveAction;
    private InputAction _jumpAction;
    private InputAction _rotateCWAction;
    private InputAction _rotateCCWAction;

    private float _moveInput;
    private bool _jumpRequested;
    private int _pendingRotationDir;

    private float _rotationCooldownTimer;
    private float _postRotationGraceTimer;
    private float _invulnerabilityTimer;
    private float _overdriveTimer;
    private float _comboTimer;
    private int _comboCount;

    private float _lastHorizontalVelocity;
    private float _lastVerticalVelocity;

    private Vector3 _lastSafePosition;
    private float _fallReferenceY;

    private readonly List<Collider2D> _ignoredEnemyColliders = new List<Collider2D>();

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<BoxCollider2D>();

        _rb.freezeRotation = true;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (levelRoot == null)
        {
            GameObject rootObj = GameObject.Find("LevelRoot");
            if (rootObj != null)
            {
                levelRoot = rootObj.transform;
            }
        }

        _lastSafePosition = transform.position;
        _fallReferenceY = transform.position.y;

        SetupEmbeddedInputActions();
    }

    private void SetupEmbeddedInputActions()
    {
        _moveAction = new InputAction("Move", InputActionType.Value);
        _moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");

        _jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
        _rotateCWAction = new InputAction("RotateCW", InputActionType.Button, "<Keyboard>/upArrow");
        _rotateCCWAction = new InputAction("RotateCCW", InputActionType.Button, "<Keyboard>/downArrow");

        _jumpAction.performed += OnJumpPerformed;
        _rotateCWAction.performed += OnRotateCWPerformed;
        _rotateCCWAction.performed += OnRotateCCWPerformed;
    }

    private void OnEnable()
    {
        _moveAction?.Enable();
        _jumpAction?.Enable();
        _rotateCWAction?.Enable();
        _rotateCCWAction?.Enable();
    }

    private void OnDisable()
    {
        _moveAction?.Disable();
        _jumpAction?.Disable();
        _rotateCWAction?.Disable();
        _rotateCCWAction?.Disable();
    }

    private void OnDestroy()
    {
        if (_jumpAction != null) _jumpAction.performed -= OnJumpPerformed;
        if (_rotateCWAction != null) _rotateCWAction.performed -= OnRotateCWPerformed;
        if (_rotateCCWAction != null) _rotateCCWAction.performed -= OnRotateCCWPerformed;

        _moveAction?.Dispose();
        _jumpAction?.Dispose();
        _rotateCWAction?.Dispose();
        _rotateCCWAction?.Dispose();
    }

    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        _jumpRequested = true;
    }

    private void OnRotateCWPerformed(InputAction.CallbackContext ctx)
    {
        if (_rotationCooldownTimer <= 0f)
        {
            _pendingRotationDir = -1;
        }
    }

    private void OnRotateCCWPerformed(InputAction.CallbackContext ctx)
    {
        if (_rotationCooldownTimer <= 0f)
        {
            _pendingRotationDir = 1;
        }
    }

    private void Update()
    {
        _moveInput = _moveAction != null ? _moveAction.ReadValue<float>() : 0f;

        if (_rotationCooldownTimer > 0f)
        {
            _rotationCooldownTimer -= Time.deltaTime;
        }

        if (_postRotationGraceTimer > 0f)
        {
            _postRotationGraceTimer -= Time.deltaTime;
        }

        if (_overdriveTimer > 0f)
        {
            _overdriveTimer -= Time.deltaTime;
        }

        if (_invulnerabilityTimer > 0f)
        {
            _invulnerabilityTimer -= Time.deltaTime;
            if (_invulnerabilityTimer <= 0f)
            {
                RestoreIgnoredEnemyCollisions();
            }
        }

        if (_comboCount > 0)
        {
            _comboTimer -= Time.deltaTime;
            if (_comboTimer <= 0f)
            {
                _comboCount = 0;
            }
        }
    }

    private void FixedUpdate()
    {
        LevelDesignManager cfg = LevelDesignManager.Instance;
        float baseMaxSpeed = cfg != null ? cfg.maxSpeed : 18f;
        float overdriveMaxSpeed = cfg != null ? cfg.stompOverdriveMaxSpeed : 24f;
        float acceleration = cfg != null ? cfg.acceleration : 24f;
        float overdriveAccelMult = cfg != null ? cfg.stompAccelerationMultiplier : 1.35f;
        float deceleration = cfg != null ? cfg.deceleration : 16f;
        float jumpForce = cfg != null ? cfg.jumpForce : 13.5f;
        float wallDamageSpeedRatio = cfg != null ? cfg.wallDamageSpeedRatio : 0.5f;

        bool isOverdrive = _overdriveTimer > 0f;
        float activeMaxSpeed = isOverdrive ? Mathf.Max(baseMaxSpeed, overdriveMaxSpeed) : baseMaxSpeed;
        float activeAcceleration = isOverdrive ? acceleration * overdriveAccelMult : acceleration;

        UpdateGroundedState();

        if (IsGrounded)
        {
            _lastSafePosition = transform.position;
            _fallReferenceY = transform.position.y;
        }

        if (_pendingRotationDir != 0)
        {
            ExecuteRotation90(_pendingRotationDir);
            _pendingRotationDir = 0;
        }

        Vector2 vel = _rb.linearVelocity;

        if (Mathf.Abs(_moveInput) > 0.01f)
        {
            FacingDirection = _moveInput > 0f ? 1 : -1;
            float targetSpeed = _moveInput * activeMaxSpeed;
            float stepRate = (Mathf.Abs(vel.x) > activeMaxSpeed && Mathf.Sign(vel.x) == Mathf.Sign(targetSpeed))
                ? deceleration * 0.45f
                : activeAcceleration;
            vel.x = Mathf.MoveTowards(vel.x, targetSpeed, stepRate * Time.fixedDeltaTime);
        }
        else
        {
            vel.x = Mathf.MoveTowards(vel.x, 0f, deceleration * Time.fixedDeltaTime);
        }

        if (_jumpRequested)
        {
            _jumpRequested = false;
            if (IsGrounded)
            {
                vel.y = jumpForce;
                IsGrounded = false;
            }
        }

        _rb.linearVelocity = vel;

        CheckInfiniteFallRescue(cfg);

        vel = _rb.linearVelocity;
        _lastHorizontalVelocity = vel.x;
        _lastVerticalVelocity = vel.y;

        CurrentSpeed = Mathf.Abs(vel.x);
        SpeedRatio = baseMaxSpeed > 0f ? Mathf.Clamp01(CurrentSpeed / baseMaxSpeed) : 0f;
        VerticalVelocity = vel.y;

        bool dangerNow = SpeedRatio > wallDamageSpeedRatio;
        if (dangerNow != IsDangerSpeed)
        {
            IsDangerSpeed = dangerNow;
            cfg?.TriggerEnterDangerSpeed(IsDangerSpeed);
        }
    }

    private void CheckInfiniteFallRescue(LevelDesignManager cfg)
    {
        if (IsGrounded) return;

        if (transform.position.y > _fallReferenceY)
        {
            _fallReferenceY = transform.position.y;
        }

        if (_rb.linearVelocity.y < 0f)
        {
            float fallDistance = _fallReferenceY - transform.position.y;
            if (fallDistance >= maxFallDistance)
            {
                float invulnDuration = cfg != null ? cfg.invulnerabilityDuration : 0.8f;
                _invulnerabilityTimer = invulnDuration;
                _overdriveTimer = 0f;

                _rb.linearVelocity = Vector2.zero;
                transform.position = _lastSafePosition;
                _fallReferenceY = _lastSafePosition.y;
                _lastVerticalVelocity = 0f;
                Physics2D.SyncTransforms();

                cfg?.TriggerFallDamage();
            }
        }
    }

    private void UpdateGroundedState()
    {
        Vector2 boxCenter = (Vector2)transform.position + _col.offset;
        Vector2 boxSize = new Vector2(_col.size.x * Mathf.Abs(transform.lossyScale.x) * 0.9f, 0.08f);
        float castDistance = (_col.size.y * Mathf.Abs(transform.lossyScale.y) * 0.5f) + 0.06f;

        RaycastHit2D[] hits = Physics2D.BoxCastAll(boxCenter, boxSize, transform.eulerAngles.z, Vector2.down, castDistance);
        bool grounded = false;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hitCol = hits[i].collider;
            if (hitCol != null && hitCol != _col && !hitCol.isTrigger && hitCol.CompareTag("Ground"))
            {
                grounded = true;
                break;
            }
        }

        IsGrounded = grounded;
    }

    private void ExecuteRotation90(int direction)
    {
        if (levelRoot == null) return;

        LevelDesignManager cfg = LevelDesignManager.Instance;
        float retention = cfg != null ? cfg.rotationSpeedRetention : 0.78f;
        float cooldown = cfg != null ? cfg.rotationCooldown : 0.15f;

        float angle = direction < 0 ? -90f : 90f;
        levelRoot.RotateAround(transform.position, Vector3.forward, angle);

        if (direction < 0)
        {
            CurrentRotationStep = (CurrentRotationStep + 1) % 4;
        }
        else
        {
            CurrentRotationStep = (CurrentRotationStep + 3) % 4;
        }

        float prevHorizontalSpeed = Mathf.Abs(_rb.linearVelocity.x);
        Vector2 newVel = new Vector2(FacingDirection * prevHorizontalSpeed * retention, 0f);
        _rb.linearVelocity = newVel;

        Physics2D.SyncTransforms();
        ResolveGroundOverlap();

        _fallReferenceY = transform.position.y;
        _rotationCooldownTimer = cooldown;
        _postRotationGraceTimer = postRotationGraceDuration;
        cfg?.TriggerRotate90(direction);
    }

    private void ResolveGroundOverlap()
    {
        Vector2 worldSize = Vector2.Scale(_col.size, new Vector2(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y)));
        float angleZ = transform.eulerAngles.z;

        for (int iteration = 0; iteration < 4; iteration++)
        {
            Vector2 worldCenter = (Vector2)transform.position + (Vector2)(transform.rotation * _col.offset);
            Collider2D[] overlaps = Physics2D.OverlapBoxAll(worldCenter, worldSize, angleZ);
            bool anyResolved = false;

            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D other = overlaps[i];
                if (other == null || other == _col || other.isTrigger || !other.CompareTag("Ground"))
                {
                    continue;
                }

                ColliderDistance2D penetration = _col.Distance(other);

                if (penetration.isOverlapped && penetration.distance < 0f)
                {
                    transform.position += (Vector3)(penetration.normal * penetration.distance);
                    Physics2D.SyncTransforms();
                    anyResolved = true;
                }
            }

            if (!anyResolved)
            {
                break;
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        LevelDesignManager cfg = LevelDesignManager.Instance;
        float baseMaxSpeed = cfg != null ? cfg.maxSpeed : 18f;
        float overdriveMaxSpeed = cfg != null ? cfg.stompOverdriveMaxSpeed : 24f;
        float stompSpeedBoost = cfg != null ? cfg.stompSpeedBoost : 3.5f;
        float stompOverdriveDuration = cfg != null ? cfg.stompOverdriveDuration : 3.5f;
        float wallDamageSpeedRatio = cfg != null ? cfg.wallDamageSpeedRatio : 0.5f;
        float fallDamageSpeedThreshold = cfg != null ? cfg.fallDamageSpeedThreshold : 20f;
        float stompAngleThreshold = cfg != null ? cfg.stompAngleThreshold : 60f;
        float sideHitSpeedMultiplier = cfg != null ? cfg.sideHitSpeedMultiplier : 0.4f;
        float jumpForce = cfg != null ? cfg.jumpForce : 13.5f;
        float invulnDuration = cfg != null ? cfg.invulnerabilityDuration : 0.8f;
        float comboWindow = cfg != null ? cfg.comboWindowSeconds : 4.0f;

        if (collision.gameObject.CompareTag("Ground"))
        {
            bool handledWall = false;
            bool handledFloor = false;

            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint2D contact = collision.GetContact(i);

                if (!handledWall && Mathf.Abs(contact.normal.x) > 0.7f)
                {
                    handledWall = true;
                    float impactSpeedX = Mathf.Abs(_lastHorizontalVelocity);

                    if (_postRotationGraceTimer <= 0f && impactSpeedX > baseMaxSpeed * wallDamageSpeedRatio)
                    {
                        if (_invulnerabilityTimer <= 0f)
                        {
                            _invulnerabilityTimer = invulnDuration;
                            _overdriveTimer = 0f;
                            cfg?.TriggerWallCrash();
                        }
                    }

                    Vector2 vel = _rb.linearVelocity;
                    vel.x = 0f;
                    _rb.linearVelocity = vel;
                }

                if (!handledFloor && contact.normal.y > 0.7f)
                {
                    handledFloor = true;
                    float fallSpeed = -_lastVerticalVelocity;

                    if (_postRotationGraceTimer <= 0f && fallSpeed >= fallDamageSpeedThreshold)
                    {
                        if (_invulnerabilityTimer <= 0f)
                        {
                            _invulnerabilityTimer = invulnDuration;
                            _overdriveTimer = 0f;
                            cfg?.TriggerFallDamage();
                        }
                    }
                }
            }
        }
        else if (collision.gameObject.CompareTag("Enemy"))
        {
            Vector2 toPlayer = ((Vector2)transform.position - (Vector2)collision.transform.position).normalized;
            float angleFromUp = Vector2.Angle(toPlayer, Vector2.up);

            if (angleFromUp <= stompAngleThreshold)
            {
                collision.gameObject.SendMessage("OnStomped", SendMessageOptions.DontRequireReceiver);

                _overdriveTimer = stompOverdriveDuration;

                float currentHoriz = Mathf.Abs(_rb.linearVelocity.x);
                int boostDir = Mathf.Abs(_moveInput) > 0.01f ? (_moveInput > 0f ? 1 : -1) : FacingDirection;
                FacingDirection = boostDir;
                float boostedHoriz = Mathf.Min(Mathf.Max(baseMaxSpeed, overdriveMaxSpeed), currentHoriz + stompSpeedBoost);

                Vector2 vel = _rb.linearVelocity;
                vel.x = boostDir * boostedHoriz;
                vel.y = jumpForce * 0.75f;
                _rb.linearVelocity = vel;
                _fallReferenceY = transform.position.y;

                _comboCount++;
                _comboTimer = comboWindow;
                cfg?.TriggerEnemyStomp(_comboCount);
            }
            else
            {
                if (_invulnerabilityTimer <= 0f)
                {
                    _overdriveTimer = 0f;
                    Vector2 vel = _rb.linearVelocity;
                    vel.x *= sideHitSpeedMultiplier;
                    _rb.linearVelocity = vel;

                    _invulnerabilityTimer = invulnDuration;
                    IgnoreEnemyTemporarily(collision.collider);
                    cfg?.TriggerSideHitPenalty();
                }
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Goal"))
        {
            LevelDesignManager.Instance?.TriggerGoalReached();
        }
    }

    private void IgnoreEnemyTemporarily(Collider2D enemyCollider)
    {
        if (enemyCollider == null || _col == null) return;

        Physics2D.IgnoreCollision(_col, enemyCollider, true);
        if (!_ignoredEnemyColliders.Contains(enemyCollider))
        {
            _ignoredEnemyColliders.Add(enemyCollider);
        }
    }

    private void RestoreIgnoredEnemyCollisions()
    {
        for (int i = 0; i < _ignoredEnemyColliders.Count; i++)
        {
            Collider2D enemyCol = _ignoredEnemyColliders[i];
            if (enemyCol != null && _col != null)
            {
                Physics2D.IgnoreCollision(_col, enemyCol, false);
            }
        }
        _ignoredEnemyColliders.Clear();
    }

    public void ResetPlayerState(Vector3 startPos)
    {
        RestoreIgnoredEnemyCollisions();

        if (levelRoot == null)
        {
            GameObject rootObj = GameObject.Find("LevelRoot");
            if (rootObj != null)
            {
                levelRoot = rootObj.transform;
            }
        }

        if (levelRoot != null)
        {
            levelRoot.rotation = Quaternion.identity;
            levelRoot.position = Vector3.zero;
        }

        transform.position = startPos;
        transform.rotation = Quaternion.identity;
        _rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();

        _lastSafePosition = startPos;
        _fallReferenceY = startPos.y;

        CurrentRotationStep = 0;
        FacingDirection = 1;
        CurrentSpeed = 0f;
        SpeedRatio = 0f;
        VerticalVelocity = 0f;
        IsDangerSpeed = false;
        IsGrounded = false;

        _moveInput = 0f;
        _jumpRequested = false;
        _pendingRotationDir = 0;
        _rotationCooldownTimer = 0f;
        _postRotationGraceTimer = 0f;
        _invulnerabilityTimer = 0f;
        _overdriveTimer = 0f;
        _comboTimer = 0f;
        _comboCount = 0;
        _lastHorizontalVelocity = 0f;
        _lastVerticalVelocity = 0f;
    }
}
