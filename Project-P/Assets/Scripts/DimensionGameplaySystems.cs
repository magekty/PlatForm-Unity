using System.Collections;
using UnityEngine;

public class DimensionEnemy : MonoBehaviour
{
    [Header("Patrol Settings")]
    public float patrolSpeed = 2.2f;
    public float patrolRange = 3.5f;

    [Header("Ejection Settings")]
    public float destroyDelayAfterRotate = 1.5f;

    private Rigidbody2D _rb;
    private Collider2D[] _colliders;
    private Vector3 _startLocalPos;
    private int _patrolDir = 1;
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

        // 평지 구간 좌우 순찰 이동 (LevelRoot 로컬 기준)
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

        _isEjected = true;

        // 부모(LevelRoot)에서 즉시 분리 및 콜라이더 비활성화
        transform.SetParent(null, true);
        DisableAllColliders();

        // 회전 방향에 따른 바뀐 중력 방향(좌/우/하단 대각선)으로 튕겨 나감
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

    // 회전 펀치(틸트) 상태
    private float _currentTiltAngle;
    private float _tiltVelocity;

    // 쉐이크 상태
    private float _shakeTrauma;
    private float _shakeDecay = 2.6f;
    private float _maxShakeOffset = 0.65f;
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

        float speedRatio = _playerController != null ? _playerController.SpeedRatio : 0f;
        int facingDir = _playerController != null ? _playerController.FacingDirection : 1;
        bool isDanger = _playerController != null && _playerController.IsDangerSpeed;
        int rotStep = _playerController != null ? Mathf.Abs(_playerController.CurrentRotationStep) % 4 : 0;

        // 기법 1: 속도 연동 시야 (OrthoSize 줌 아웃 + 전방 Look-Ahead)
        float targetOrtho = Mathf.Lerp(baseOrtho * zoomMult, maxOrtho * zoomMult, speedRatio);
        _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrtho, zoomSmoothSpeed * Time.unscaledDeltaTime);

        float forwardOffset = facingDir * lookAheadDist * speedRatio;
        Vector3 desiredPos = new Vector3(
            targetPlayer.position.x + forwardOffset,
            targetPlayer.position.y + verticalOffset,
            _cameraZ
        );

        Vector3 smoothedPos = Vector3.Lerp(transform.position, desiredPos, positionSmoothSpeed * Time.unscaledDeltaTime);

        // 기법 2: 차원 전환 회전 반동 (0.15초 탄성 복귀)
        _currentTiltAngle = Mathf.SmoothDamp(_currentTiltAngle, 0f, ref _tiltVelocity, 0.06f, Mathf.Infinity, Time.unscaledDeltaTime);
        transform.rotation = Quaternion.Euler(0f, 0f, _currentTiltAngle);

        // 기법 3: 상황별 카메라 쉐이크
        Vector3 shakeOffset = Vector3.zero;
        if (shakeEnabled)
        {
            if (_shakeTrauma > 0f)
            {
                float shakeAmount = _shakeTrauma * _shakeTrauma * _maxShakeOffset;
                float seed = Time.unscaledTime * 38f;
                float offsetX = _verticalBounceShake ? 0f : (Mathf.PerlinNoise(seed, 0f) * 2f - 1f) * shakeAmount;
                float offsetY = (Mathf.PerlinNoise(0f, seed) * 2f - 1f) * shakeAmount;
                shakeOffset += new Vector3(offsetX, offsetY, 0f);

                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - _shakeDecay * Time.unscaledDeltaTime);
                if (_shakeTrauma <= 0f)
                {
                    _verticalBounceShake = false;
                }
            }

            if (isDanger)
            {
                float microSeed = Time.unscaledTime * 55f;
                float microX = (Mathf.PerlinNoise(microSeed, 1.7f) * 2f - 1f) * 0.08f;
                float microY = (Mathf.PerlinNoise(2.3f, microSeed) * 2f - 1f) * 0.08f;
                shakeOffset += new Vector3(microX, microY, 0f);
            }
        }

        transform.position = smoothedPos + shakeOffset;

        // 4개 회전 상태별 배경 전환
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
        float tilt = LevelDesignManager.Instance != null ? LevelDesignManager.Instance.rotationTiltAngle : 2.5f;
        _currentTiltAngle = direction * tilt;
        _tiltVelocity = 0f;
    }

    private void HandleHeavyImpact()
    {
        _verticalBounceShake = false;
        _shakeTrauma = 0.85f;
    }

    private void HandleEnemyStomp(int combo)
    {
        _verticalBounceShake = true;
        _shakeTrauma = Mathf.Max(_shakeTrauma, 0.42f);
    }
}
