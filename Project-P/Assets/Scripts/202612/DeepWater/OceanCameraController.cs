using UnityEngine;

namespace DeepSeaRoguelike
{
    [RequireComponent(typeof(Camera))]
    public class OceanCameraController : MonoBehaviour
    {
        public static OceanCameraController Instance { get; private set; }

        [Header("추적 대상 및 시야 선행(Look-Ahead) 설정")]
        [SerializeField] private Transform targetTransform;

        [Tooltip("카메라 기본 추적 부드러움 시간 (작을수록 즉각 반응)")]
        [SerializeField] [Min(0.01f)] private float followSmoothTime = 0.22f;

        [Tooltip("잠수정 이동 속도 방향으로 시야를 앞당기는 배율")]
        [SerializeField] [Min(0f)] private float velocityLookAheadFactor = 0.45f;

        [Tooltip("속도 방향 시야 선행 최대 거리")]
        [SerializeField] [Min(0f)] private float maxLookAheadDistance = 4.5f;

        [Tooltip("수면 위(Y > 0)로 과도하게 카메라가 올라가지 않도록 제한할 최대 Y 높이")]
        [SerializeField] private float maxCameraY = 4.0f;

        [Header("수심 연동 동적 줌 (Orthographic Size)")]
        [Tooltip("수심 0m 해수면에서의 기본 카메라 줌 크기")]
        [SerializeField] [Min(2f)] private float defaultOrthoSize = 9.5f;

        [Tooltip("깊은 심해 도달 시 좁아지는 최소 카메라 줌 크기")]
        [SerializeField] [Min(2f)] private float minOrthoSize = 6.2f;

        [Tooltip("최소 줌에 도달하는 기준 수심 (m)")]
        [SerializeField] [Min(10f)] private float zoomMaxDepth = 300f;

        [SerializeField] [Min(0.5f)] private float zoomLerpSpeed = 2.5f;

        [Header("수심 연동 배경색 보간 (Color.Lerp)")]
        [Tooltip("수심 0m 해수면의 밝은 청록색")]
        [SerializeField] private Color surfaceColor = new Color(0.11f, 0.62f, 0.72f, 1f);

        [Tooltip("수심 -300m 이하 칠흑 같은 심해 남색")]
        [SerializeField] private Color abyssColor = new Color(0.015f, 0.03f, 0.08f, 1f);

        [Tooltip("완전한 심해 색상에 도달하는 기준 수심 (m)")]
        [SerializeField] [Min(10f)] private float colorMaxDepth = 300f;

        [SerializeField] [Min(0.5f)] private float colorLerpSpeed = 3.0f;

        [Header("화면 흔들림 (Screen Shake) 설정")]
        [Tooltip("장애물 피격 이벤트 발생 시 자동으로 흔들림을 재생할지 여부")]
        [SerializeField] private bool autoShakeOnHazardHit = true;

        [SerializeField] private float defaultHitShakeDuration = 0.32f;
        [SerializeField] private float defaultHitShakeMagnitude = 0.42f;

        private Camera _cam;
        private SubmarineController _submarine;
        private Rigidbody2D _targetRb;
        private GameManager _gameManager;

        private Vector3 _baseFollowPosition;
        private Vector3 _followVelocity;
        private float _cameraZ = -10f;

        private float _shakeRemainingTime;
        private float _shakeTotalDuration;
        private float _shakeMagnitude;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = defaultOrthoSize;
            _cam.backgroundColor = surfaceColor;

            _cameraZ = transform.position.z;
            _baseFollowPosition = transform.position;
        }

        private void OnEnable()
        {
            HazardObstacle.OnAnyHazardHitSubmarine += HandleHazardHitSubmarine;
            SubmarineController.OnAnyCargoDropped += HandleCargoDropped;
        }

        private void Start()
        {
            ResolveReferences();
            SnapToTargetImmediate();
        }

        private void OnDisable()
        {
            HazardObstacle.OnAnyHazardHitSubmarine -= HandleHazardHitSubmarine;
            SubmarineController.OnAnyCargoDropped -= HandleCargoDropped;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            ResolveReferences();

            float currentDepth = GetCurrentDepthMeters();

            UpdateFollowPosition();
            UpdateDynamicZoom(currentDepth);
            UpdateDepthBackgroundColor(currentDepth);
            ApplyScreenShakeOffset();
        }

        private void ResolveReferences()
        {
            if (_gameManager == null)
            {
                _gameManager = GameManager.Instance != null
                    ? GameManager.Instance
                    : FindFirstObjectByType<GameManager>();
            }

            if (_submarine == null)
            {
                _submarine = SubmarineController.Instance != null
                    ? SubmarineController.Instance
                    : FindFirstObjectByType<SubmarineController>();
            }

            if (targetTransform == null && _submarine != null)
            {
                targetTransform = _submarine.transform;
            }

            if (_targetRb == null && targetTransform != null)
            {
                _targetRb = targetTransform.GetComponent<Rigidbody2D>();
            }
        }

        public void SnapToTargetImmediate()
        {
            ResolveReferences();
            if (targetTransform == null)
            {
                return;
            }

            float clampedY = Mathf.Min(maxCameraY, targetTransform.position.y);
            _baseFollowPosition = new Vector3(targetTransform.position.x, clampedY, _cameraZ);
            _followVelocity = Vector3.zero;
            transform.position = _baseFollowPosition;
        }

        private float GetCurrentDepthMeters()
        {
            if (_submarine != null)
            {
                return Mathf.Max(0f, _submarine.CurrentDepth);
            }

            if (targetTransform != null)
            {
                return Mathf.Max(0f, -targetTransform.position.y);
            }

            return 0f;
        }

        private void UpdateFollowPosition()
        {
            if (targetTransform == null)
            {
                return;
            }

            Vector2 lookAheadOffset = Vector2.zero;
            if (_targetRb != null)
            {
                Vector2 rawLead = _targetRb.linearVelocity * velocityLookAheadFactor;
                lookAheadOffset = Vector2.ClampMagnitude(rawLead, maxLookAheadDistance);
            }

            float desiredX = targetTransform.position.x + lookAheadOffset.x;
            float desiredY = Mathf.Min(maxCameraY, targetTransform.position.y + lookAheadOffset.y);
            Vector3 desiredPosition = new Vector3(desiredX, desiredY, _cameraZ);

            _baseFollowPosition = Vector3.SmoothDamp(
                _baseFollowPosition,
                desiredPosition,
                ref _followVelocity,
                followSmoothTime
            );
        }

        private void UpdateDynamicZoom(float currentDepth)
        {
            float depthRatio = Mathf.Clamp01(currentDepth / Mathf.Max(1f, zoomMaxDepth));
            float targetSize = Mathf.Lerp(defaultOrthoSize, minOrthoSize, depthRatio);
            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetSize, Time.deltaTime * zoomLerpSpeed);
        }

        private void UpdateDepthBackgroundColor(float currentDepth)
        {
            float depthRatio = Mathf.Clamp01(currentDepth / Mathf.Max(1f, colorMaxDepth));
            Color targetBgColor = Color.Lerp(surfaceColor, abyssColor, depthRatio);
            _cam.backgroundColor = Color.Lerp(_cam.backgroundColor, targetBgColor, Time.deltaTime * colorLerpSpeed);
        }

        public void TriggerShake(float duration, float magnitude)
        {
            if (duration <= 0f || magnitude <= 0f)
            {
                return;
            }

            if (_gameManager == null)
            {
                _gameManager = GameManager.Instance != null
                    ? GameManager.Instance
                    : FindFirstObjectByType<GameManager>();
            }

            if (_gameManager != null && !_gameManager.EnableScreenShake)
            {
                return;
            }

            if (_shakeRemainingTime > 0f)
            {
                _shakeRemainingTime = Mathf.Max(_shakeRemainingTime, duration);
                _shakeTotalDuration = Mathf.Max(_shakeTotalDuration, duration);
                _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
            }
            else
            {
                _shakeRemainingTime = duration;
                _shakeTotalDuration = duration;
                _shakeMagnitude = magnitude;
            }
        }

        private void ApplyScreenShakeOffset()
        {
            if (_shakeRemainingTime <= 0f)
            {
                transform.position = _baseFollowPosition;
                return;
            }

            if (_gameManager != null && !_gameManager.EnableScreenShake)
            {
                _shakeRemainingTime = 0f;
                transform.position = _baseFollowPosition;
                return;
            }

            _shakeRemainingTime -= Time.deltaTime;
            float normalizedRemaining = Mathf.Clamp01(_shakeRemainingTime / Mathf.Max(0.001f, _shakeTotalDuration));
            float currentStrength = _shakeMagnitude * normalizedRemaining;

            Vector2 randomJitter = Random.insideUnitCircle * currentStrength;
            transform.position = _baseFollowPosition + new Vector3(randomJitter.x, randomJitter.y, 0f);
        }

        private void HandleHazardHitSubmarine(HazardObstacle hazard, SubmarineController sub, float damage)
        {
            if (!autoShakeOnHazardHit)
            {
                return;
            }

            float scaledMagnitude = damage >= 25f ? defaultHitShakeMagnitude * 1.35f : defaultHitShakeMagnitude;
            TriggerShake(defaultHitShakeDuration, scaledMagnitude);
        }

        private void HandleCargoDropped(CargoItem droppedItem, Vector2 dropPosition)
        {
            TriggerShake(0.16f, 0.18f);
        }
    }
}
