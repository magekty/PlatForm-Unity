using System.Collections;
using UnityEngine;

public class DimensionEnemy : MonoBehaviour
{
    [Header("Patrol Settings")]
    public float patrolSpeed = 2.2f;
    public float patrolRange = 3.5f;
    public bool isAerialHover = false;
    public float hoverAmplitude = 0.22f;
    public float hoverFrequency = 3.2f;

    [Header("Ejection Settings")]
    public float ejectActiveRadius = 28f;
    public float destroyDelayAfterRotate = 1.5f;

    private static Transform _cachedPlayerTransform;

    private Rigidbody2D _rb;
    private Collider2D[] _colliders;
    private Vector3 _startLocalPos;
    private int _patrolDir = 1;
    private float _hoverPhase;
    private bool _isEjected;
    private bool _isStomped;
    private Vector2 _ejectVelocity;
    private float _ejectAngularSpeed;
    private bool _subscribed;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _colliders = GetComponentsInChildren<Collider2D>(true);
        _startLocalPos = transform.localPosition;
        _hoverPhase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void Start()
    {
        _startLocalPos = transform.localPosition;
        TrySubscribe();
    }

    private void OnDisable()
    {
        if (_subscribed && LevelDesignManager.Instance != null)
        {
            LevelDesignManager.Instance.OnRotate90 -= HandleRotate90;
            _subscribed = false;
        }
    }

    private void TrySubscribe()
    {
        if (!_subscribed && LevelDesignManager.Instance != null)
        {
            LevelDesignManager.Instance.OnRotate90 += HandleRotate90;
            _subscribed = true;
        }
    }

    private static Transform GetPlayerTransform()
    {
        if (_cachedPlayerTransform == null)
        {
            PlayerRotatorController player = FindFirstObjectByType<PlayerRotatorController>();
            if (player != null)
            {
                _cachedPlayerTransform = player.transform;
            }
        }
        return _cachedPlayerTransform;
    }

    private void Update()
    {
        if (_isStomped) return;

        if (_isEjected)
        {
            if (_rb == null)
            {
                _ejectVelocity.y -= 22f * Time.deltaTime;
                transform.position += (Vector3)(_ejectVelocity * Time.deltaTime);
                transform.Rotate(0f, 0f, _ejectAngularSpeed * Time.deltaTime);
            }
            return;
        }

        Vector3 localPos = transform.localPosition;
        localPos.x += _patrolDir * patrolSpeed * Time.deltaTime;

        float minX = _startLocalPos.x - patrolRange;
        float maxX = _startLocalPos.x + patrolRange;

        if (localPos.x >= maxX)
        {
            localPos.x = maxX;
            _patrolDir = -1;
        }
        else if (localPos.x <= minX)
        {
            localPos.x = minX;
            _patrolDir = 1;
        }

        if (isAerialHover)
        {
            localPos.y = _startLocalPos.y + Mathf.Sin(Time.time * hoverFrequency + _hoverPhase) * hoverAmplitude;
        }

        transform.localPosition = localPos;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (_patrolDir >= 0 ? 1f : -1f);
        transform.localScale = scale;

        if (_rb != null && _rb.bodyType != RigidbodyType2D.Static)
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }

    private void HandleRotate90(int rotationDirection)
    {
        if (_isEjected || _isStomped || !gameObject.activeInHierarchy) return;

        Transform playerTr = GetPlayerTransform();
        if (playerTr != null)
        {
            float distToPlayer = Vector2.Distance(transform.position, playerTr.position);
            if (distToPlayer > ejectActiveRadius)
            {
                return;
            }
        }

        _isEjected = true;

        transform.SetParent(null, true);
        DisableAllColliders();

        float horizontalSign = rotationDirection < 0 ? 1f : -1f;
        float randomSpread = Random.Range(0.85f, 1.25f);
        _ejectVelocity = new Vector2(horizontalSign * 8.5f * randomSpread, -9.5f * randomSpread);
        _ejectAngularSpeed = horizontalSign * -540f;

        if (_rb != null)
        {
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 2.8f;
            _rb.freezeRotation = false;
            _rb.linearVelocity = _ejectVelocity;
            _rb.angularVelocity = _ejectAngularSpeed;
        }

        Destroy(gameObject, destroyDelayAfterRotate);
    }

    public void OnStomped()
    {
        if (_isStomped || _isEjected) return;

        _isStomped = true;
        DisableAllColliders();

        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
        }

        StartCoroutine(SquashAndDestroyRoutine());
    }

    private IEnumerator SquashAndDestroyRoutine()
    {
        Vector3 origScale = transform.localScale;
        transform.localScale = new Vector3(origScale.x * 1.45f, origScale.y * 0.15f, origScale.z);
        yield return new WaitForSeconds(0.1f);
        Destroy(gameObject);
    }

    private void DisableAllColliders()
    {
        if (_colliders == null) return;
        for (int i = 0; i < _colliders.Length; i++)
        {
            if (_colliders[i] != null)
            {
                _colliders[i].enabled = false;
            }
        }
    }
}

[RequireComponent(typeof(Camera))]
public class SpeedrunCameraController : MonoBehaviour
{
    [Header("Target & Background")]
    public Transform targetPlayer;
    public SpriteRenderer[] backgroundLayers;

    [Header("Smoothing Settings")]
    public float positionSmoothSpeed = 10f;
    public float zoomSmoothSpeed = 6f;
    public float verticalOffset = 1.2f;
    public float rotationVisualDuration = 0.25f;

    [Header("Dimension Theme Colors")]
    public Color[] rotationStepColors = new Color[]
    {
        new Color(0.07f, 0.10f, 0.18f, 1f),
        new Color(0.14f, 0.08f, 0.22f, 1f),
        new Color(0.06f, 0.17f, 0.20f, 1f),
        new Color(0.19f, 0.09f, 0.14f, 1f)
    };

    private Camera _cam;
    private PlayerRotatorController _playerController;
    private float _cameraZ;

    private float _visualRotationStartAngle;
    private float _visualRotationElapsed;
    private bool _isVisualRotating;

    private float _shakeTrauma;
    private float _shakeDecay = 4.2f;
    private float _maxShakeOffset = 0.55f;
    private bool _verticalBounceShake;
    private bool _subscribed;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
        _cameraZ = transform.position.z;
        if (Mathf.Approximately(_cameraZ, 0f))
        {
            _cameraZ = -10f;
        }
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void Start()
    {
        ResolvePlayerReference();
        TrySubscribe();
    }

    private void OnDisable()
    {
        if (_subscribed && LevelDesignManager.Instance != null)
        {
            LevelDesignManager.Instance.OnRotate90 -= HandleRotate90;
            LevelDesignManager.Instance.OnWallCrash -= HandleHeavyImpact;
            LevelDesignManager.Instance.OnFallDamage -= HandleHeavyImpact;
            LevelDesignManager.Instance.OnSideHitPenalty -= HandleSideHitImpact;
            LevelDesignManager.Instance.OnEnemyStomp -= HandleEnemyStomp;
            _subscribed = false;
        }
    }

    private void TrySubscribe()
    {
        if (!_subscribed && LevelDesignManager.Instance != null)
        {
            LevelDesignManager.Instance.OnRotate90 += HandleRotate90;
            LevelDesignManager.Instance.OnWallCrash += HandleHeavyImpact;
            LevelDesignManager.Instance.OnFallDamage += HandleHeavyImpact;
            LevelDesignManager.Instance.OnSideHitPenalty += HandleSideHitImpact;
            LevelDesignManager.Instance.OnEnemyStomp += HandleEnemyStomp;
            _subscribed = true;
        }
    }

    private void ResolvePlayerReference()
    {
        if (_playerController == null)
        {
            _playerController = FindFirstObjectByType<PlayerRotatorController>();
        }
        if (targetPlayer == null && _playerController != null)
        {
            targetPlayer = _playerController.transform;
        }
    }

    private void LateUpdate()
    {
        if (targetPlayer == null || _playerController == null)
        {
            ResolvePlayerReference();
            if (targetPlayer == null) return;
        }

        LevelDesignManager cfg = LevelDesignManager.Instance;
        float baseOrtho = cfg != null ? cfg.baseOrthoSize : 11f;
        float maxOrtho = cfg != null ? cfg.maxSpeedOrthoSize : 15f;
        float zoomMult = cfg != null ? cfg.cameraZoomMultiplier : 1.0f;
        float lookAheadDist = cfg != null ? cfg.lookAheadDistance : 6f;
        bool shakeEnabled = cfg != null ? cfg.enableScreenShake : true;

        float baseMaxSpd = cfg != null ? cfg.maxSpeed : 18f;
        float currentSpd = _playerController != null ? _playerController.CurrentSpeed : 0f;
        float extendedSpeedRatio = baseMaxSpd > 0f ? Mathf.Clamp(currentSpd / baseMaxSpd, 0f, 1.35f) : 0f;

        int facingDir = _playerController != null ? _playerController.FacingDirection : 1;
        int rotStep = _playerController != null ? Mathf.Abs(_playerController.CurrentRotationStep) % 4 : 0;

        float targetOrtho = Mathf.Lerp(baseOrtho * zoomMult, maxOrtho * zoomMult, Mathf.Clamp01(extendedSpeedRatio))
                            + Mathf.Max(0f, extendedSpeedRatio - 1f) * 3.5f * zoomMult;
        _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrtho, zoomSmoothSpeed * Time.unscaledDeltaTime);

        float forwardOffset = facingDir * lookAheadDist * extendedSpeedRatio;
        Vector3 desiredPos = new Vector3(
            targetPlayer.position.x + forwardOffset,
            targetPlayer.position.y + verticalOffset,
            _cameraZ
        );

        Vector3 smoothedPos = Vector3.Lerp(transform.position, desiredPos, positionSmoothSpeed * Time.unscaledDeltaTime);

        float currentCameraAngleZ = 0f;
        if (_isVisualRotating)
        {
            float duration = Mathf.Max(0.05f, rotationVisualDuration);
            _visualRotationElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_visualRotationElapsed / duration);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);
            currentCameraAngleZ = Mathf.Lerp(_visualRotationStartAngle, 0f, easedT);

            if (t >= 1f)
            {
                _isVisualRotating = false;
                currentCameraAngleZ = 0f;
            }
        }
        transform.rotation = Quaternion.Euler(0f, 0f, currentCameraAngleZ);

        Vector3 shakeOffset = Vector3.zero;
        if (shakeEnabled && _shakeTrauma > 0f)
        {
            float shakeAmount = _shakeTrauma * _shakeTrauma * _maxShakeOffset;
            float seed = Time.unscaledTime * 42f;
            float offsetX = _verticalBounceShake ? 0f : (Mathf.PerlinNoise(seed, 0f) * 2f - 1f) * shakeAmount;
            float offsetY = (Mathf.PerlinNoise(0f, seed) * 2f - 1f) * shakeAmount;
            shakeOffset = new Vector3(offsetX, offsetY, 0f);

            _shakeTrauma = Mathf.Max(0f, _shakeTrauma - _shakeDecay * Time.unscaledDeltaTime);
            if (_shakeTrauma <= 0f)
            {
                _verticalBounceShake = false;
            }
        }

        transform.position = smoothedPos + shakeOffset;

        UpdateBackgroundTheme(rotStep);
    }

    private void UpdateBackgroundTheme(int rotStep)
    {
        Color targetColor = (rotationStepColors != null && rotationStepColors.Length > 0)
            ? rotationStepColors[rotStep % rotationStepColors.Length]
            : new Color(0.07f, 0.10f, 0.18f, 1f);

        _cam.backgroundColor = Color.Lerp(_cam.backgroundColor, targetColor, 5f * Time.unscaledDeltaTime);

        if (backgroundLayers == null || backgroundLayers.Length == 0) return;

        for (int i = 0; i < backgroundLayers.Length; i++)
        {
            SpriteRenderer sr = backgroundLayers[i];
            if (sr == null) continue;

            if (sr.sprite != null)
            {
                Color c = sr.color;
                float targetAlpha = (i == rotStep) ? 1f : 0f;
                c.a = Mathf.Lerp(c.a, targetAlpha, 6f * Time.unscaledDeltaTime);
                sr.color = c;
            }
            else
            {
                sr.color = Color.Lerp(sr.color, targetColor, 5f * Time.unscaledDeltaTime);
            }
        }
    }

    private void HandleRotate90(int direction)
    {
        float currentRemainingAngle = _isVisualRotating
            ? Mathf.Lerp(_visualRotationStartAngle, 0f, 1f - Mathf.Pow(1f - Mathf.Clamp01(_visualRotationElapsed / Mathf.Max(0.05f, rotationVisualDuration)), 3f))
            : 0f;

        float oppositeCounterAngle = direction < 0 ? 90f : -90f;
        _visualRotationStartAngle = currentRemainingAngle + oppositeCounterAngle;
        _visualRotationElapsed = 0f;
        _isVisualRotating = true;
    }

    private void HandleHeavyImpact()
    {
        _verticalBounceShake = false;
        _shakeTrauma = 0.85f;
    }

    private void HandleSideHitImpact()
    {
        _verticalBounceShake = false;
        _shakeTrauma = Mathf.Max(_shakeTrauma, 0.65f);
    }

    private void HandleEnemyStomp(int combo)
    {
        _verticalBounceShake = true;
        _shakeTrauma = Mathf.Max(_shakeTrauma, 0.42f);
    }
}
