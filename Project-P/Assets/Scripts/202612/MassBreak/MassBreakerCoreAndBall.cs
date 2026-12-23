using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MassBreaker
{
    public enum BallPhysicsMode
    {
        Kinetic = 0,
        Ricochet = 1,
        Heavy = 2
    }

    public enum BreakerGameState
    {
        Title = 0,
        Aiming = 1,
        InFlight = 2,
        StageClear = 3,
        GameOver = 4,
        Paused = 5
    }

    /// <summary>
    /// 전역 물리 상태, 스테이지 진행 데이터, 이벤트 버스 및 런타임 기본 도형 텍스처 생성 유틸리티
    /// </summary>
    public static class MassBreakerState
    {
        public const int MaxStages = 5;

        public static BreakerGameState State = BreakerGameState.Title;
        public static BreakerGameState PreviousStateBeforePause = BreakerGameState.Aiming;
        public static BallPhysicsMode CurrentMode = BallPhysicsMode.Kinetic;

        public static int CurrentStage = 1;
        public static int ShotsRemaining = 3;
        public static int TotalCoresInStage = 2;
        public static int CoresRemaining = 2;

        public static float ShiftEnergy = 100f;
        public static float LastImpactImpulse = 0f;

        public static event Action OnStatsChanged;
        public static event Action OnTurnEnded;
        public static event Action<int> OnRequestLoadStage;

        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

        public static void NotifyStatsChanged()
        {
            OnStatsChanged?.Invoke();
        }

        public static void NotifyTurnEnded()
        {
            OnTurnEnded?.Invoke();
        }

        public static void RequestLoadStage(int stageIndex)
        {
            OnRequestLoadStage?.Invoke(stageIndex);
        }

        public static void ResetAllEvents()
        {
            OnStatsChanged = null;
            OnTurnEnded = null;
            OnRequestLoadStage = null;
        }

        public static Sprite CreateRectSprite(int width, int height, Color color)
        {
            string key = $"rect_{width}_{height}_{ColorUtility.ToHtmlStringRGBA(color)}";
            if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }
            tex.SetPixels(pixels);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), width);
            SpriteCache[key] = sprite;
            return sprite;
        }

        public static Sprite CreateCircleSprite(int diameter, Color color)
        {
            string key = $"circle_{diameter}_{ColorUtility.ToHtmlStringRGBA(color)}";
            if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = new Texture2D(diameter, diameter, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            float radius = diameter * 0.5f;
            float rSq = radius * radius;
            Vector2 center = new Vector2(radius - 0.5f, radius - 0.5f);

            Color[] pixels = new Color[diameter * diameter];
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float dx = x - center.x;
                    float dy = y - center.y;
                    pixels[y * diameter + x] = (dx * dx + dy * dy <= rSq) ? color : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, diameter, diameter), new Vector2(0.5f, 0.5f), diameter);
            SpriteCache[key] = sprite;
            return sprite;
        }
    }

    /// <summary>
    /// Rigidbody2D 및 CircleCollider2D 물리 속성을 실시간 전환하고,
    /// 내장 New Input System InputAction으로 2D 궤적 조준·발사·모드 전환을 수행하는 투사체 컴포넌트
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class MassBreakerBall : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private CircleCollider2D _col;
        private SpriteRenderer _sr;
        private PhysicsMaterial2D _physMat;

        private InputActionMap _gameplayMap;
        private InputAction _pointerPressAction;
        private InputAction _pointerPosAction;
        private InputAction _modeKineticAction;
        private InputAction _modeRicochetAction;
        private InputAction _modeHeavyAction;
        private InputAction _recallAction;

        private bool _isDragging;
        private Vector2 _dragStartScreen;
        private Vector2 _launcherPos;
        private Vector2 _currentLaunchVelocity;

        private float _lowSpeedTimer;
        private float _flightTimer;

        private const float BallRadius = 0.45f;
        private const float MaxPullWorldDistance = 6.0f;
        private const float MinPullWorldDistance = 0.35f;
        private const float LaunchSpeedMultiplier = 4.5f;
        private const float ModeSwitchEnergyCost = 20f;

        private const int TrajectoryDotCount = 16;
        private readonly List<SpriteRenderer> _trajectoryDots = new List<SpriteRenderer>();

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<CircleCollider2D>();
            _sr = GetComponent<SpriteRenderer>();

            _col.radius = BallRadius;
            _physMat = new PhysicsMaterial2D("BallPhysicsMat")
            {
                bounciness = 0.6f,
                friction = 0.1f
            };
            _col.sharedMaterial = _physMat;

            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.constraints = RigidbodyConstraints2D.None;

            Shader unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader != null)
            {
                _sr.material = new Material(unlitShader);
            }

            _sr.sprite = MassBreakerState.CreateCircleSprite(64, Color.white);
            _sr.sortingOrder = 10;

            CreateTrajectoryDots(unlitShader);
            SetupInputActions();
        }

        private void CreateTrajectoryDots(Shader unlitShader)
        {
            for (int i = 0; i < TrajectoryDotCount; i++)
            {
                GameObject dotObj = new GameObject($"TrajectoryDot_{i}");
                dotObj.transform.SetParent(transform, false);
                SpriteRenderer dotSr = dotObj.AddComponent<SpriteRenderer>();
                if (unlitShader != null)
                {
                    dotSr.material = new Material(unlitShader);
                }
                dotSr.sprite = MassBreakerState.CreateCircleSprite(24, Color.white);
                float t = 1f - (i / (float)TrajectoryDotCount) * 0.6f;
                dotSr.color = new Color(1f, 0.92f, 0.35f, 0.85f * t);
                dotSr.sortingOrder = 9;
                float scale = Mathf.Lerp(0.24f, 0.10f, i / (float)TrajectoryDotCount);
                dotObj.transform.localScale = new Vector3(scale, scale, 1f);
                dotObj.SetActive(false);
                _trajectoryDots.Add(dotSr);
            }
        }

        private void SetupInputActions()
        {
            _gameplayMap = new InputActionMap("MassBreakerGameplay");

            _pointerPressAction = _gameplayMap.AddAction("PointerPress", InputActionType.Button);
            _pointerPressAction.AddBinding("<Mouse>/leftButton");
            _pointerPressAction.AddBinding("<Pointer>/press");

            // PassThrough + Vector2로 설정하여 마우스/터치 X, Y 좌표를 모두 정확히 수신
            _pointerPosAction = _gameplayMap.AddAction("PointerPosition", InputActionType.PassThrough);
            _pointerPosAction.AddBinding("<Mouse>/position");
            _pointerPosAction.AddBinding("<Pointer>/position");

            _modeKineticAction = _gameplayMap.AddAction("ModeKinetic", InputActionType.Button);
            _modeKineticAction.AddBinding("<Keyboard>/1");
            _modeKineticAction.AddBinding("<Keyboard>/q");

            _modeRicochetAction = _gameplayMap.AddAction("ModeRicochet", InputActionType.Button);
            _modeRicochetAction.AddBinding("<Keyboard>/2");
            _modeRicochetAction.AddBinding("<Keyboard>/w");
            _modeRicochetAction.AddBinding("<Keyboard>/space");

            _modeHeavyAction = _gameplayMap.AddAction("ModeHeavy", InputActionType.Button);
            _modeHeavyAction.AddBinding("<Keyboard>/3");
            _modeHeavyAction.AddBinding("<Keyboard>/e");
            _modeHeavyAction.AddBinding("<Keyboard>/s");

            _recallAction = _gameplayMap.AddAction("RecallBall", InputActionType.Button);
            _recallAction.AddBinding("<Keyboard>/r");

            _pointerPressAction.started += OnPointerDown;
            _pointerPressAction.canceled += OnPointerUp;

            _modeKineticAction.performed += _ => SwitchPhysicsMode(BallPhysicsMode.Kinetic);
            _modeRicochetAction.performed += _ => SwitchPhysicsMode(BallPhysicsMode.Ricochet);
            _modeHeavyAction.performed += _ => SwitchPhysicsMode(BallPhysicsMode.Heavy);
            _recallAction.performed += _ => ForceEndTurn();
        }

        private void OnEnable()
        {
            _gameplayMap?.Enable();
        }

        private void OnDisable()
        {
            _gameplayMap?.Disable();
        }

        private void OnDestroy()
        {
            if (_gameplayMap != null)
            {
                _gameplayMap.Disable();
                _gameplayMap.Dispose();
            }
        }

        public void PrepareAtLauncher(Vector2 launcherPos)
        {
            _launcherPos = launcherPos;
            _isDragging = false;
            _lowSpeedTimer = 0f;
            _flightTimer = 0f;
            _currentLaunchVelocity = Vector2.zero;

            HideTrajectoryDots();

            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.constraints = RigidbodyConstraints2D.None;
            transform.position = _launcherPos;
            transform.rotation = Quaternion.identity;

            MassBreakerState.ShiftEnergy = 100f;
            MassBreakerState.State = BreakerGameState.Aiming;
            ApplyPhysicsProperties(BallPhysicsMode.Kinetic, false);
            MassBreakerState.NotifyStatsChanged();
        }

        private Vector2 ReadPointerScreenPosition()
        {
            if (_pointerPosAction != null)
            {
                Vector2 val = _pointerPosAction.ReadValue<Vector2>();
                if (val.sqrMagnitude > 0.01f)
                {
                    return val;
                }
            }

            if (Pointer.current != null)
            {
                return Pointer.current.position.ReadValue();
            }

            if (Mouse.current != null)
            {
                return Mouse.current.position.ReadValue();
            }

            return Vector2.zero;
        }

        private Vector2 ScreenToWorld2D(Vector2 screenPos)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = FindFirstObjectByType<Camera>();
            }
            if (cam == null) return Vector2.zero;

            float zDist = Mathf.Abs(cam.transform.position.z - transform.position.z);
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, zDist));
            return new Vector2(world.x, world.y);
        }

        private void OnPointerDown(InputAction.CallbackContext ctx)
        {
            if (MassBreakerState.State != BreakerGameState.Aiming) return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            _dragStartScreen = ReadPointerScreenPosition();
            _isDragging = true;
        }

        private void OnPointerUp(InputAction.CallbackContext ctx)
        {
            if (!_isDragging) return;
            _isDragging = false;
            HideTrajectoryDots();

            if (MassBreakerState.State != BreakerGameState.Aiming) return;

            Vector2 currentScreen = ReadPointerScreenPosition();
            Vector2 startWorld = ScreenToWorld2D(_dragStartScreen);
            Vector2 currentWorld = ScreenToWorld2D(currentScreen);

            // 슬링샷 방식: 뒤로 당긴 반대 방향으로 2D 발사 벡터 계산
            Vector2 pullVector = startWorld - currentWorld;
            float pullDist = pullVector.magnitude;

            if (pullDist < MinPullWorldDistance)
            {
                _currentLaunchVelocity = Vector2.zero;
                return;
            }

            Vector2 clampedPull = Vector2.ClampMagnitude(pullVector, MaxPullWorldDistance);
            _currentLaunchVelocity = clampedPull * LaunchSpeedMultiplier;

            LaunchBall(_currentLaunchVelocity);
        }

        private void Update()
        {
            if (MassBreakerState.State == BreakerGameState.Aiming)
            {
                // 조준 대기 중에는 발사대 위치에 고정 유지
                transform.position = _launcherPos;

                if (_isDragging)
                {
                    UpdateAimingPreview();
                }
            }
            else if (MassBreakerState.State == BreakerGameState.InFlight)
            {
                MonitorFlightSettlement();
            }
        }

        private void UpdateAimingPreview()
        {
            Vector2 currentScreen = ReadPointerScreenPosition();
            Vector2 startWorld = ScreenToWorld2D(_dragStartScreen);
            Vector2 currentWorld = ScreenToWorld2D(currentScreen);

            Vector2 pullVector = startWorld - currentWorld;
            float pullDist = pullVector.magnitude;

            if (pullDist < MinPullWorldDistance)
            {
                HideTrajectoryDots();
                return;
            }

            Vector2 clampedPull = Vector2.ClampMagnitude(pullVector, MaxPullWorldDistance);
            Vector2 previewVelocity = clampedPull * LaunchSpeedMultiplier;
            Vector2 gravityAccel = Physics2D.gravity * _rb.gravityScale;

            for (int i = 0; i < _trajectoryDots.Count; i++)
            {
                float t = (i + 1) * 0.055f;
                Vector2 predictedPos = _launcherPos + previewVelocity * t + 0.5f * gravityAccel * (t * t);
                _trajectoryDots[i].transform.position = new Vector3(predictedPos.x, predictedPos.y, 0f);
                _trajectoryDots[i].gameObject.SetActive(true);
            }
        }

        private void HideTrajectoryDots()
        {
            for (int i = 0; i < _trajectoryDots.Count; i++)
            {
                if (_trajectoryDots[i] != null)
                {
                    _trajectoryDots[i].gameObject.SetActive(false);
                }
            }
        }

        private void LaunchBall(Vector2 velocity)
        {
            MassBreakerState.ShotsRemaining = Mathf.Max(0, MassBreakerState.ShotsRemaining - 1);
            MassBreakerState.State = BreakerGameState.InFlight;

            _lowSpeedTimer = 0f;
            _flightTimer = 0f;

            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.constraints = RigidbodyConstraints2D.None;
            ApplyPhysicsProperties(MassBreakerState.CurrentMode, false);
            _rb.linearVelocity = velocity;

            MassBreakerState.NotifyStatsChanged();
        }

        private void SwitchPhysicsMode(BallPhysicsMode targetMode)
        {
            if (MassBreakerState.State != BreakerGameState.Aiming && MassBreakerState.State != BreakerGameState.InFlight)
            {
                return;
            }

            if (MassBreakerState.CurrentMode == targetMode) return;

            if (MassBreakerState.State == BreakerGameState.InFlight)
            {
                if (MassBreakerState.ShiftEnergy < ModeSwitchEnergyCost)
                {
                    return;
                }
                MassBreakerState.ShiftEnergy = Mathf.Max(0f, MassBreakerState.ShiftEnergy - ModeSwitchEnergyCost);
            }

            ApplyPhysicsProperties(targetMode, MassBreakerState.State == BreakerGameState.InFlight);
            MassBreakerState.NotifyStatsChanged();
        }

        private void ApplyPhysicsProperties(BallPhysicsMode mode, bool applyMidAirImpulse)
        {
            MassBreakerState.CurrentMode = mode;

            switch (mode)
            {
                case BallPhysicsMode.Kinetic:
                    _rb.mass = 1.5f;
                    _rb.gravityScale = 1.0f;
                    _rb.linearDamping = 0.02f;
                    _physMat.bounciness = 0.60f;
                    _physMat.friction = 0.10f;
                    _sr.color = new Color(0.25f, 0.85f, 1.0f);
                    transform.localScale = Vector3.one;
                    break;

                case BallPhysicsMode.Ricochet:
                    _rb.mass = 0.4f;
                    _rb.gravityScale = 0.0f;
                    _rb.linearDamping = 0.0f;
                    _physMat.bounciness = 1.00f;
                    _physMat.friction = 0.0f;
                    _sr.color = new Color(0.30f, 1.0f, 0.55f);
                    transform.localScale = new Vector3(0.88f, 0.88f, 1f);
                    if (applyMidAirImpulse && _rb.linearVelocity.sqrMagnitude > 0.1f)
                    {
                        _rb.linearVelocity = _rb.linearVelocity.normalized * Mathf.Max(_rb.linearVelocity.magnitude * 1.15f, 18f);
                    }
                    break;

                case BallPhysicsMode.Heavy:
                    _rb.mass = 12.0f;
                    _rb.gravityScale = 4.5f;
                    _rb.linearDamping = 0.01f;
                    _physMat.bounciness = 0.05f;
                    _physMat.friction = 0.35f;
                    _sr.color = new Color(1.0f, 0.45f, 0.15f);
                    transform.localScale = new Vector3(1.22f, 1.22f, 1f);
                    if (applyMidAirImpulse)
                    {
                        Vector2 vel = _rb.linearVelocity;
                        vel.y = Mathf.Min(vel.y, -14f);
                        _rb.linearVelocity = vel;
                    }
                    break;
            }

            // Collider2D 재질 변경 즉시 반영
            _col.enabled = false;
            _col.enabled = true;
        }

        private void MonitorFlightSettlement()
        {
            _flightTimer += Time.deltaTime;

            if (_rb.linearVelocity.magnitude < 0.35f)
            {
                _lowSpeedTimer += Time.deltaTime;
            }
            else
            {
                _lowSpeedTimer = 0f;
            }

            if (_lowSpeedTimer >= 1.1f || _flightTimer >= 11.0f)
            {
                ForceEndTurn();
            }
        }

        private void ForceEndTurn()
        {
            if (MassBreakerState.State != BreakerGameState.InFlight) return;
            _lowSpeedTimer = 0f;
            _flightTimer = 0f;
            MassBreakerState.NotifyTurnEnded();
        }

        public float ComputeImpactImpulse(Collision2D collision)
        {
            float normalImpulse = 0f;
            for (int i = 0; i < collision.contactCount; i++)
            {
                normalImpulse += collision.GetContact(i).normalImpulse;
            }

            float kinematicEstimate = _rb.mass * collision.relativeVelocity.magnitude;
            float finalImpulse = Mathf.Max(normalImpulse, kinematicEstimate);

            MassBreakerState.LastImpactImpulse = finalImpulse;
            MassBreakerState.NotifyStatsChanged();
            return finalImpulse;
        }
    }
}
