using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MassBreaker
{
    /// <summary>
    /// 파일명(MassBreakerArenaAndFlow.cs)과 동일한 메인 컨트롤러 클래스.
    /// 오브젝트에 드래그할 때 이 컴포넌트가 정확히 부착되며, Play 버튼을 누르면 씬에 없어도 자동 생성됩니다.
    /// </summary>
    public class MassBreakerArenaAndFlow : MonoBehaviour
    {
        private MassBreakerArena _arena;

        private InputActionMap _uiMap;
        private InputAction _pauseAction;
        private InputAction _confirmStartAction;

        private Canvas _hudCanvas;
        private Text _topLeftText;
        private Text _topRightText;
        private Text _bottomGuideText;

        private GameObject _overlayPanel;
        private Text _overlayTitleText;
        private Text _overlayDescText;
        private Text _overlayButtonLabel;
        private Button _overlayActionButton;
        private UnityAction _currentOverlayCallback;

        private Font _builtinFont;

        //[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStartIfMissing()
        {
            if (FindFirstObjectByType<MassBreakerArenaAndFlow>() == null)
            {
                GameObject root = new GameObject("MassBreakerSystem");
                root.AddComponent<MassBreakerArenaAndFlow>();
            }
        }

        private void Awake()
        {
            // 이전에 잘못 부착된 컴포넌트가 같은 오브젝트에 남아있다면 정리
            BreakerBlock strayBlock = GetComponent<BreakerBlock>();
            if (strayBlock != null) Destroy(strayBlock);

            ConfigureMainCamera();

            _arena = GetComponent<MassBreakerArena>();
            if (_arena == null)
            {
                _arena = gameObject.AddComponent<MassBreakerArena>();
            }

            _builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_builtinFont == null)
            {
                _builtinFont = Font.CreateDynamicFontFromOSFont("Arial", 18);
            }

            SetupUiInputActions();
            EnsureEventSystem();
            BuildRuntimeHud();
        }

        private void ConfigureMainCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = FindFirstObjectByType<Camera>();
            }

            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 10.8f;
                cam.transform.position = new Vector3(0f, 0.8f, -10f);
                cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
            }
        }

        private void OnEnable()
        {
            _uiMap?.Enable();
            MassBreakerState.OnStatsChanged += RefreshHudTexts;
            MassBreakerState.OnTurnEnded += HandleTurnEnded;
            MassBreakerState.OnRequestLoadStage += LoadStage;
        }

        private void OnDisable()
        {
            _uiMap?.Disable();
            MassBreakerState.OnStatsChanged -= RefreshHudTexts;
            MassBreakerState.OnTurnEnded -= HandleTurnEnded;
            MassBreakerState.OnRequestLoadStage -= LoadStage;
        }

        private void OnDestroy()
        {
            if (_uiMap != null)
            {
                _uiMap.Disable();
                _uiMap.Dispose();
            }
            MassBreakerState.ResetAllEvents();
        }

        private void Start()
        {
            Time.timeScale = 1f;

            _arena.BuildStage(1);
            MassBreakerState.State = BreakerGameState.Title;

            ShowOverlay(
                "MASS BREAKER",
                "마우스 드래그로 각도와 세기를 조준해 발사하고,\n비행 중 [1/Q] 표준 · [2/W] 고탄성 · [3/E] 초고질량으로 전환하세요.\n(버튼 클릭 또는 Enter 키로 시작)",
                "게임 시작",
                StartNewGame
            );
            RefreshHudTexts();
        }

        private void SetupUiInputActions()
        {
            _uiMap = new InputActionMap("MassBreakerUI");
            _pauseAction = _uiMap.AddAction("TogglePause", InputActionType.Button, "<Keyboard>/escape");
            _pauseAction.performed += _ => TogglePause();

            _confirmStartAction = _uiMap.AddAction("ConfirmOverlay", InputActionType.Button, "<Keyboard>/enter");
            _confirmStartAction.performed += _ => TriggerOverlayButtonByKey();
        }

        private void TriggerOverlayButtonByKey()
        {
            if (_overlayPanel != null && _overlayPanel.activeSelf && _currentOverlayCallback != null)
            {
                _currentOverlayCallback.Invoke();
            }
        }

        private void EnsureEventSystem()
        {
            EventSystem es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null)
                {
                    Destroy(legacy);
                }
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void StartNewGame()
        {
            Time.timeScale = 1f;
            HideOverlay();
            LoadStage(1);
        }

        private void LoadStage(int stageIndex)
        {
            Time.timeScale = 1f;
            HideOverlay();
            _arena.BuildStage(stageIndex);
            RefreshHudTexts();
        }

        private void HandleTurnEnded()
        {
            if (MassBreakerState.State != BreakerGameState.InFlight) return;

            if (MassBreakerState.CoresRemaining <= 0)
            {
                HandleStageCleared();
                return;
            }

            if (MassBreakerState.ShotsRemaining > 0)
            {
                _arena.BallInstance.PrepareAtLauncher(_arena.LauncherPosition);
                RefreshHudTexts();
            }
            else
            {
                MassBreakerState.State = BreakerGameState.GameOver;
                RefreshHudTexts();
                ShowOverlay(
                    "MISSION FAILED",
                    $"스테이지 {MassBreakerState.CurrentStage}의 목표 코어가 {MassBreakerState.CoresRemaining}개 남았습니다.",
                    "스테이지 재시도",
                    () => LoadStage(MassBreakerState.CurrentStage)
                );
            }
        }

        private void Update()
        {
            if (MassBreakerState.State == BreakerGameState.InFlight && MassBreakerState.CoresRemaining <= 0)
            {
                HandleStageCleared();
            }
        }

        private void HandleStageCleared()
        {
            MassBreakerState.State = BreakerGameState.StageClear;
            RefreshHudTexts();

            if (MassBreakerState.CurrentStage < MassBreakerState.MaxStages)
            {
                int nextStage = MassBreakerState.CurrentStage + 1;
                ShowOverlay(
                    $"STAGE {MassBreakerState.CurrentStage} CLEAR",
                    "모든 목표 코어를 파괴했습니다.",
                    $"스테이지 {nextStage} 진행",
                    () => LoadStage(nextStage)
                );
            }
            else
            {
                ShowOverlay(
                    "ALL STAGES CLEARED",
                    "5개 스테이지의 모든 구조물과 코어를 제압했습니다.",
                    "처음부터 다시 하기",
                    StartNewGame
                );
            }
        }

        private void TogglePause()
        {
            if (MassBreakerState.State == BreakerGameState.Aiming || MassBreakerState.State == BreakerGameState.InFlight)
            {
                MassBreakerState.PreviousStateBeforePause = MassBreakerState.State;
                MassBreakerState.State = BreakerGameState.Paused;
                Time.timeScale = 0f;
                ShowOverlay(
                    "PAUSED",
                    "ESC 키 또는 아래 버튼을 눌러 작전을 재개합니다.",
                    "계속하기",
                    TogglePause
                );
            }
            else if (MassBreakerState.State == BreakerGameState.Paused)
            {
                Time.timeScale = 1f;
                MassBreakerState.State = MassBreakerState.PreviousStateBeforePause;
                HideOverlay();
                RefreshHudTexts();
            }
        }

        private void BuildRuntimeHud()
        {
            GameObject canvasObj = new GameObject("MassBreakerHUDCanvas");
            _hudCanvas = canvasObj.AddComponent<Canvas>();
            _hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _hudCanvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            canvasObj.AddComponent<GraphicRaycaster>();

            _topLeftText = CreateHudText(canvasObj.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(460f, 90f), TextAnchor.UpperLeft, 20);
            _topRightText = CreateHudText(canvasObj.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(480f, 110f), TextAnchor.UpperRight, 19);
            _bottomGuideText = CreateHudText(canvasObj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(960f, 54f), TextAnchor.MiddleCenter, 18);

            _overlayPanel = new GameObject("OverlayPanel");
            _overlayPanel.transform.SetParent(canvasObj.transform, false);
            Image panelImg = _overlayPanel.AddComponent<Image>();
            panelImg.color = new Color(0.06f, 0.08f, 0.12f, 0.86f);

            RectTransform panelRect = _overlayPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(640f, 320f);
            panelRect.anchoredPosition = Vector2.zero;

            _overlayTitleText = CreateHudText(_overlayPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(560f, 54f), TextAnchor.MiddleCenter, 30);
            _overlayDescText = CreateHudText(_overlayPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(560f, 125f), TextAnchor.MiddleCenter, 19);

            GameObject btnObj = new GameObject("ActionButton");
            btnObj.transform.SetParent(_overlayPanel.transform, false);
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.16f, 0.52f, 0.85f, 1f);

            RectTransform btnRect = btnObj.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.5f, 0f);
            btnRect.anchorMax = new Vector2(0.5f, 0f);
            btnRect.sizeDelta = new Vector2(240f, 52f);
            btnRect.anchoredPosition = new Vector2(0f, 36f);

            _overlayActionButton = btnObj.AddComponent<Button>();
            _overlayButtonLabel = CreateHudText(btnObj.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 44f), TextAnchor.MiddleCenter, 20);
        }

        private Text CreateHudText(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, TextAnchor align, int fontSize)
        {
            GameObject go = new GameObject("HudText");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = go.AddComponent<Text>();
            txt.font = _builtinFont;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = Color.white;
            return txt;
        }

        private void ShowOverlay(string title, string desc, string buttonText, UnityAction onClick)
        {
            if (_overlayPanel == null) return;
            _overlayPanel.SetActive(true);
            _overlayTitleText.text = title;
            _overlayDescText.text = desc;
            _overlayButtonLabel.text = buttonText;
            _currentOverlayCallback = onClick;

            _overlayActionButton.onClick.RemoveAllListeners();
            _overlayActionButton.onClick.AddListener(onClick);
        }

        private void HideOverlay()
        {
            if (_overlayPanel != null)
            {
                _overlayPanel.SetActive(false);
            }
            _currentOverlayCallback = null;
        }

        private void RefreshHudTexts()
        {
            if (_topLeftText == null) return;

            _topLeftText.text =
                $"STAGE: {MassBreakerState.CurrentStage} / {MassBreakerState.MaxStages}\n" +
                $"SHOTS: {MassBreakerState.ShotsRemaining}   |   CORES: {MassBreakerState.CoresRemaining} / {MassBreakerState.TotalCoresInStage}";

            string modeLabel = "KINETIC (표준 탄도)";
            string physicsSpec = "Mass: 1.5  |  Gravity: 1.0  |  Bounce: 0.60";

            if (MassBreakerState.CurrentMode == BallPhysicsMode.Ricochet)
            {
                modeLabel = "RICOCHET (고탄성 무중력)";
                physicsSpec = "Mass: 0.4  |  Gravity: 0.0  |  Bounce: 1.00";
            }
            else if (MassBreakerState.CurrentMode == BallPhysicsMode.Heavy)
            {
                modeLabel = "HEAVY (초고질량 강하)";
                physicsSpec = "Mass: 12.0  |  Gravity: 4.5  |  Bounce: 0.05";
            }

            _topRightText.text =
                $"MODE: {modeLabel}\n" +
                $"{physicsSpec}\n" +
                $"LAST IMPULSE (J): {MassBreakerState.LastImpactImpulse:F1}";

            _bottomGuideText.text =
                $"SHIFT ENERGY: {MassBreakerState.ShiftEnergy:F0}%   |   [1/Q] 표준   [2/W/Space] 고탄성   [3/E/S] 초고질량   [R] 탄환 회수   [ESC] 일시정지";
        }
    }

    public enum BreakerBlockType
    {
        IndestructibleWall = 0,
        Glass = 1,
        Alloy = 2,
        HeavyArmor = 3,
        TargetCore = 4
    }

    /// <summary>
    /// BoxCollider2D와 Rigidbody2D 충돌 충격량(J) 임계치를 기반으로 파괴 및 연쇄 붕괴를 처리하는 블록 컴포넌트
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class BreakerBlock : MonoBehaviour
    {
        public BreakerBlockType BlockType { get; private set; }
        public float ImpulseThreshold { get; private set; }

        private BoxCollider2D _boxCollider;
        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private bool _isDestroyed;

        public Rigidbody2D Body => _rb;

        public void Initialize(BreakerBlockType type, Vector2 size, bool isDynamic, float mass = 2.0f, float bounciness = 0.2f, float friction = 0.4f)
        {
            BlockType = type;

            _boxCollider = GetComponent<BoxCollider2D>();
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();

            PhysicsMaterial2D mat = new PhysicsMaterial2D($"Mat_{type}")
            {
                bounciness = bounciness,
                friction = friction
            };
            _boxCollider.sharedMaterial = mat;

            _rb.bodyType = isDynamic ? RigidbodyType2D.Dynamic : RigidbodyType2D.Static;
            _rb.mass = mass;
            _rb.linearDamping = 0.05f;
            _rb.angularDamping = 0.05f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            Color blockColor = Color.gray;
            switch (type)
            {
                case BreakerBlockType.IndestructibleWall:
                    ImpulseThreshold = float.PositiveInfinity;
                    blockColor = new Color(0.28f, 0.32f, 0.38f);
                    break;
                case BreakerBlockType.Glass:
                    ImpulseThreshold = 12f;
                    blockColor = new Color(0.55f, 0.90f, 0.98f, 0.85f);
                    break;
                case BreakerBlockType.Alloy:
                    ImpulseThreshold = 35f;
                    blockColor = new Color(0.62f, 0.68f, 0.76f);
                    break;
                case BreakerBlockType.HeavyArmor:
                    ImpulseThreshold = 90f;
                    blockColor = new Color(0.88f, 0.38f, 0.14f);
                    break;
                case BreakerBlockType.TargetCore:
                    ImpulseThreshold = 15f;
                    blockColor = new Color(1.0f, 0.20f, 0.38f);
                    break;
            }

            Shader unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader != null)
            {
                _sr.material = new Material(unlitShader);
            }

            _sr.sprite = MassBreakerState.CreateRectSprite(32, 32, Color.white);
            _sr.color = blockColor;
            _sr.drawMode = SpriteDrawMode.Simple;
            transform.localScale = new Vector3(size.x, size.y, 1f);
            _boxCollider.size = Vector2.one;
            _sr.sortingOrder = (type == BreakerBlockType.TargetCore) ? 6 : 4;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_isDestroyed) return;
            if (BlockType == BreakerBlockType.IndestructibleWall) return;

            float impactImpulse = 0f;

            MassBreakerBall ball = collision.gameObject.GetComponent<MassBreakerBall>();
            if (ball != null)
            {
                impactImpulse = ball.ComputeImpactImpulse(collision);
            }
            else if (collision.rigidbody != null)
            {
                impactImpulse = collision.rigidbody.mass * collision.relativeVelocity.magnitude;
            }

            if (impactImpulse >= ImpulseThreshold)
            {
                DestroyBlock();
            }
        }

        private void DestroyBlock()
        {
            if (_isDestroyed) return;
            _isDestroyed = true;

            if (BlockType == BreakerBlockType.TargetCore)
            {
                ApplyCoreExplosionImpulse(transform.position, 4.5f, 18f);
                MassBreakerState.CoresRemaining = Mathf.Max(0, MassBreakerState.CoresRemaining - 1);
                MassBreakerState.NotifyStatsChanged();
            }

            Destroy(gameObject);
        }

        private static void ApplyCoreExplosionImpulse(Vector2 center, float radius, float explosionImpulse)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                Rigidbody2D targetRb = hits[i].attachedRigidbody;
                if (targetRb == null || targetRb.bodyType != RigidbodyType2D.Dynamic) continue;
                if (targetRb.GetComponent<MassBreakerBall>() != null) continue;

                Vector2 dir = (targetRb.position - center);
                float dist = dir.magnitude;
                if (dist < 0.01f) dir = Vector2.up;
                else dir /= dist;

                float falloff = Mathf.Clamp01(1f - (dist / radius));
                targetRb.AddForce(dir * (explosionImpulse * falloff), ForceMode2D.Impulse);
            }
        }
    }

    /// <summary>
    /// Stage 5 이동형 반사판을 왕복 제어하는 단순 물리 보조 컴포넌트
    /// </summary>
    public class MovingReflector : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private Vector2 _startPos;
        private Vector2 _moveOffset;
        private float _speed;

        public void Setup(Vector2 moveOffset, float speed)
        {
            _rb = GetComponent<Rigidbody2D>();
            _startPos = transform.position;
            _moveOffset = moveOffset;
            _speed = speed;
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;
            float t = Mathf.PingPong(Time.time * _speed, 1f);
            Vector2 target = Vector2.Lerp(_startPos - _moveOffset, _startPos + _moveOffset, t);
            _rb.MovePosition(target);
        }
    }

    /// <summary>
    /// 5개 스테이지의 기본 도형 구조물, FixedJoint2D 트러스, 코어, 발사대를 런타임 생성하는 스테이지 빌더
    /// </summary>
    public class MassBreakerArena : MonoBehaviour
    {
        private readonly List<GameObject> _spawnedStageObjects = new List<GameObject>();
        private MassBreakerBall _ballInstance;
        private Vector2 _launcherPosition = new Vector2(-11.5f, -3.5f);

        public Vector2 LauncherPosition => _launcherPosition;
        public MassBreakerBall BallInstance => _ballInstance;

        public void EnsureBallExists()
        {
            MassBreakerBall attachedToSelf = GetComponent<MassBreakerBall>();
            if (attachedToSelf != null)
            {
                Destroy(attachedToSelf);
                CircleCollider2D selfCol = GetComponent<CircleCollider2D>();
                if (selfCol != null) Destroy(selfCol);
                Rigidbody2D selfRb = GetComponent<Rigidbody2D>();
                if (selfRb != null) Destroy(selfRb);
                SpriteRenderer selfSr = GetComponent<SpriteRenderer>();
                if (selfSr != null) Destroy(selfSr);
            }

            if (_ballInstance == null || _ballInstance.gameObject == gameObject)
            {
                MassBreakerBall[] existingBalls = FindObjectsByType<MassBreakerBall>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < existingBalls.Length; i++)
                {
                    if (existingBalls[i].gameObject != gameObject)
                    {
                        _ballInstance = existingBalls[i];
                        break;
                    }
                }
            }

            if (_ballInstance == null)
            {
                GameObject ballObj = new GameObject("MassBreakerBall");
                _ballInstance = ballObj.AddComponent<MassBreakerBall>();
            }

            // URP 2D 환경에서도 조명 없이 탄환 및 조준 궤적 점이 선명히 보이도록 Unlit 셰이더 적용
            Shader unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader != null && _ballInstance != null)
            {
                SpriteRenderer[] renderers = _ballInstance.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].material = new Material(unlitShader);
                }
            }
        }

        public void ClearStage()
        {
            for (int i = 0; i < _spawnedStageObjects.Count; i++)
            {
                if (_spawnedStageObjects[i] != null)
                {
                    Destroy(_spawnedStageObjects[i]);
                }
            }
            _spawnedStageObjects.Clear();
        }

        public void BuildStage(int stageIndex)
        {
            ClearStage();
            EnsureBallExists();

            int shotsForStage = 3;
            _launcherPosition = new Vector2(-11.5f, -3.5f);

            CreateBlock("Floor", BreakerBlockType.IndestructibleWall, new Vector2(0f, -8.5f), new Vector2(34f, 1.5f), false, 1f, 0.4f, 0.6f);
            CreateBlock("LeftWall", BreakerBlockType.IndestructibleWall, new Vector2(-16.5f, 1.0f), new Vector2(1.2f, 20f), false, 1f, 0.85f, 0.1f);
            CreateBlock("RightWall", BreakerBlockType.IndestructibleWall, new Vector2(16.5f, 1.0f), new Vector2(1.2f, 20f), false, 1f, 0.85f, 0.1f);
            CreateBlock("Ceiling", BreakerBlockType.IndestructibleWall, new Vector2(0f, 10.5f), new Vector2(34f, 1.2f), false, 1f, 0.9f, 0.05f);

            CreateBlock("LauncherPedestal", BreakerBlockType.IndestructibleWall, new Vector2(_launcherPosition.x, -6.2f), new Vector2(2.2f, 3.1f), false);

            switch (stageIndex)
            {
                case 1:
                    shotsForStage = 3;
                    BuildStage1();
                    break;
                case 2:
                    shotsForStage = 3;
                    BuildStage2();
                    break;
                case 3:
                    shotsForStage = 3;
                    BuildStage3();
                    break;
                case 4:
                    shotsForStage = 4;
                    BuildStage4();
                    break;
                case 5:
                default:
                    shotsForStage = 4;
                    BuildStage5();
                    break;
            }

            BreakerBlock[] allBlocks = FindObjectsByType<BreakerBlock>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            int coreCount = 0;
            for (int i = 0; i < allBlocks.Length; i++)
            {
                if (allBlocks[i].BlockType == BreakerBlockType.TargetCore)
                {
                    coreCount++;
                }
            }

            MassBreakerState.CurrentStage = stageIndex;
            MassBreakerState.ShotsRemaining = shotsForStage;
            MassBreakerState.TotalCoresInStage = coreCount;
            MassBreakerState.CoresRemaining = coreCount;

            _ballInstance.PrepareAtLauncher(_launcherPosition);
        }

        private void BuildStage1()
        {
            CreateBlock("S1_WallL", BreakerBlockType.IndestructibleWall, new Vector2(2.5f, -5.0f), new Vector2(1.0f, 5.5f), false);
            CreateBlock("S1_WallM", BreakerBlockType.IndestructibleWall, new Vector2(6.5f, -5.5f), new Vector2(1.0f, 4.5f), false);
            CreateBlock("S1_WallR", BreakerBlockType.IndestructibleWall, new Vector2(10.5f, -5.0f), new Vector2(1.0f, 5.5f), false);

            CreateBlock("S1_Glass1", BreakerBlockType.Glass, new Vector2(4.5f, -3.2f), new Vector2(2.8f, 0.4f), true, 0.8f);
            CreateBlock("S1_Glass2", BreakerBlockType.Glass, new Vector2(8.5f, -3.2f), new Vector2(2.8f, 0.4f), true, 0.8f);

            CreateBlock("S1_Core1", BreakerBlockType.TargetCore, new Vector2(4.5f, -6.9f), new Vector2(1.4f, 1.4f), true, 1.5f);
            CreateBlock("S1_Core2", BreakerBlockType.TargetCore, new Vector2(8.5f, -6.9f), new Vector2(1.4f, 1.4f), true, 1.5f);
        }

        private void BuildStage2()
        {
            CreateBlock("S2_BunkerTop", BreakerBlockType.IndestructibleWall, new Vector2(6.5f, 1.2f), new Vector2(9.0f, 1.1f), false, 1f, 0.95f, 0f);
            CreateBlock("S2_BunkerLeft", BreakerBlockType.IndestructibleWall, new Vector2(2.5f, -2.5f), new Vector2(1.1f, 6.5f), false, 1f, 0.95f, 0f);
            CreateBlock("S2_BunkerBottom", BreakerBlockType.IndestructibleWall, new Vector2(6.5f, -5.5f), new Vector2(9.0f, 1.1f), false, 1f, 0.95f, 0f);

            CreateBlock("S2_BouncePad", BreakerBlockType.IndestructibleWall, new Vector2(13.8f, -1.5f), new Vector2(1.0f, 7.5f), false, 1f, 1.0f, 0f);

            CreateBlock("S2_Core1", BreakerBlockType.TargetCore, new Vector2(5.2f, -4.1f), new Vector2(1.3f, 1.3f), true, 1.5f);
            CreateBlock("S2_Core2", BreakerBlockType.TargetCore, new Vector2(8.2f, -4.1f), new Vector2(1.3f, 1.3f), true, 1.5f);
        }

        private void BuildStage3()
        {
            CreateBlock("S3_FrontBarrier", BreakerBlockType.IndestructibleWall, new Vector2(1.5f, -3.5f), new Vector2(1.2f, 8.5f), false, 1f, 0.95f, 0f);
            CreateBlock("S3_TopDome", BreakerBlockType.IndestructibleWall, new Vector2(6.5f, 6.8f), new Vector2(11.0f, 1.0f), false, 1f, 1.0f, 0f);

            CreateBlock("S3_Armor1", BreakerBlockType.HeavyArmor, new Vector2(5.5f, -3.5f), new Vector2(3.2f, 0.75f), true, 4.0f);
            CreateBlock("S3_Armor2", BreakerBlockType.HeavyArmor, new Vector2(10.0f, -3.5f), new Vector2(3.2f, 0.75f), true, 4.0f);

            CreateBlock("S3_PillarL", BreakerBlockType.Alloy, new Vector2(4.2f, -5.8f), new Vector2(0.7f, 3.6f), true, 2.5f);
            CreateBlock("S3_PillarM", BreakerBlockType.Alloy, new Vector2(7.8f, -5.8f), new Vector2(0.7f, 3.6f), true, 2.5f);
            CreateBlock("S3_PillarR", BreakerBlockType.Alloy, new Vector2(11.3f, -5.8f), new Vector2(0.7f, 3.6f), true, 2.5f);

            CreateBlock("S3_Core1", BreakerBlockType.TargetCore, new Vector2(5.8f, -6.9f), new Vector2(1.3f, 1.3f), true, 1.5f);
            CreateBlock("S3_Core2", BreakerBlockType.TargetCore, new Vector2(9.6f, -6.9f), new Vector2(1.3f, 1.3f), true, 1.5f);
        }

        private void BuildStage4()
        {
            BreakerBlock pillarLeft = CreateBlock("S4_SupportL", BreakerBlockType.Alloy, new Vector2(4.0f, -5.5f), new Vector2(0.85f, 4.2f), true, 3.0f);
            BreakerBlock pillarRight = CreateBlock("S4_SupportR", BreakerBlockType.Alloy, new Vector2(10.0f, -5.5f), new Vector2(0.85f, 4.2f), true, 3.0f);

            BreakerBlock beamLower = CreateBlock("S4_TrussBeamLower", BreakerBlockType.HeavyArmor, new Vector2(7.0f, -2.9f), new Vector2(7.6f, 0.8f), true, 6.0f);
            BreakerBlock beamUpper = CreateBlock("S4_TrussBeamUpper", BreakerBlockType.HeavyArmor, new Vector2(7.0f, -1.5f), new Vector2(6.4f, 0.8f), true, 6.0f);

            FixedJoint2D joint = beamUpper.gameObject.AddComponent<FixedJoint2D>();
            joint.connectedBody = beamLower.Body;
            joint.breakForce = 220f;

            CreateBlock("S4_Core1", BreakerBlockType.TargetCore, new Vector2(5.6f, -6.9f), new Vector2(1.3f, 1.3f), true, 1.5f);
            CreateBlock("S4_Core2", BreakerBlockType.TargetCore, new Vector2(8.4f, -6.9f), new Vector2(1.3f, 1.3f), true, 1.5f);
        }

        private void BuildStage5()
        {
            CreateBlock("S5_ChuteWall1", BreakerBlockType.IndestructibleWall, new Vector2(-2.5f, 2.5f), new Vector2(1.0f, 9.0f), false, 1f, 0.95f, 0f);
            CreateBlock("S5_ChuteWall2", BreakerBlockType.IndestructibleWall, new Vector2(3.0f, -2.5f), new Vector2(1.0f, 9.5f), false, 1f, 0.95f, 0f);

            BreakerBlock mover = CreateBlock("S5_MovingReflector", BreakerBlockType.IndestructibleWall, new Vector2(8.5f, 5.2f), new Vector2(3.8f, 0.7f), false, 1f, 1.0f, 0f);
            mover.Body.bodyType = RigidbodyType2D.Kinematic;
            MovingReflector reflectorCtrl = mover.gameObject.AddComponent<MovingReflector>();
            reflectorCtrl.Setup(new Vector2(3.2f, 0f), 1.4f);

            CreateBlock("S5_ArmorShield", BreakerBlockType.HeavyArmor, new Vector2(9.2f, -3.6f), new Vector2(8.4f, 0.8f), true, 5.0f);

            CreateBlock("S5_Core1", BreakerBlockType.TargetCore, new Vector2(6.2f, -6.9f), new Vector2(1.25f, 1.25f), true, 1.5f);
            CreateBlock("S5_Core2", BreakerBlockType.TargetCore, new Vector2(9.2f, -6.9f), new Vector2(1.25f, 1.25f), true, 1.5f);
            CreateBlock("S5_Core3", BreakerBlockType.TargetCore, new Vector2(12.2f, -6.9f), new Vector2(1.25f, 1.25f), true, 1.5f);
        }

        private BreakerBlock CreateBlock(string objName, BreakerBlockType type, Vector2 pos, Vector2 size, bool isDynamic, float mass = 2.0f, float bounciness = 0.2f, float friction = 0.4f)
        {
            GameObject go = new GameObject(objName);
            go.transform.position = pos;
            BreakerBlock block = go.AddComponent<BreakerBlock>();
            block.Initialize(type, size, isDynamic, mass, bounciness, friction);
            _spawnedStageObjects.Add(go);
            return block;
        }
    }
}
