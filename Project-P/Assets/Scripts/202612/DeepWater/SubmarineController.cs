using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DeepSeaRoguelike
{
    [Serializable]
    public class CargoItem
    {
        public string itemName;
        public float weight;
        public int goldValue;
        public Color itemColor;

        public CargoItem(string name, float itemWeight, int value, Color color)
        {
            itemName = name;
            weight = itemWeight;
            goldValue = value;
            itemColor = color;
        }
    }

    [RequireComponent(typeof(Rigidbody2D))]
    public class SubmarineController : MonoBehaviour
    {
        public static SubmarineController Instance { get; private set; }

        public static event Action<Vector2, float> OnAnySonarTriggered;
        public static event Action<CargoItem, Vector2> OnAnyCargoDropped;
        public static event Action<float> OnAnyHullDamaged;

        [Header("데이터 참조 (ScriptableObject)")]
        [SerializeField] private SubmarineDataSO submarineData;
        [SerializeField] private PilotDataSO pilotData;
        [SerializeField] private SubmarineDataSO[] submarineRoster;
        [SerializeField] private PilotDataSO[] pilotRoster;

        [Header("이동 및 물리 설정")]
        [Tooltip("데이터 미할당 시 사용할 기본 추진력")]
        [SerializeField] [Min(1f)] private float fallbackThrustForce = 24f;

        [Tooltip("데이터 미할당 시 사용할 기본 최대 속도")]
        [SerializeField] [Min(1f)] private float fallbackMaxSpeed = 9.0f;

        [Tooltip("입력 없을 때 물 저항 감속 세기")]
        [SerializeField] [Min(0.1f)] private float waterDrag = 3.2f;

        [Tooltip("좌우 이동 가능 최대 X 반경 (OceanWorldGenerator 바다 폭과 맞춤)")]
        [SerializeField] [Min(5f)] private float maxHorizontalBound = 46f;

        [Tooltip("화물 무게(1kg당) 아래로 가라앉는 침강 중력 세기")]
        [SerializeField] [Min(0f)] private float weightSinkForcePerKg = 0.42f;

        [Tooltip("X키 긴급 화물 투하 시 위로 튀어 오르는 반동 힘")]
        [SerializeField] [Min(0f)] private float cargoDropUpwardBoost = 6.5f;

        [Header("산소, 수압 및 음파 탐지 설정")]
        [SerializeField] [Min(0.1f)] private float baseOxygenDrainPerSec = 1.6f;
        [SerializeField] [Min(0.5f)] private float overDepthDamagePerSec = 4.5f;
        [SerializeField] [Min(1f)] private float baseSonarCooldown = 5.0f;
        [SerializeField] [Min(3f)] private float sonarScanRadius = 18.0f;
        [SerializeField] [Min(1f)] private float minDiveDepthForSettlement = 6.0f;

        [Header("디버그 및 테스트 옵션")]
        [Tooltip("체크 시 타이틀/선택 화면에서도 즉시 좌우·상하 이동을 허용합니다.")]
        [SerializeField] private bool allowMovementInAnyState = false;

        [Header("실시간 상태 진단 (Play 중 확인용)")]
        [SerializeField] private string debugStatus = "대기 중";
        [SerializeField] private Vector2 debugInputVector = Vector2.zero;
        [SerializeField] private Vector2 debugCurrentVelocity = Vector2.zero;
        [SerializeField] private string debugBlockingCollider = "없음";

        public float CurrentDepth => Mathf.Max(0f, -transform.position.y);
        public float CurrentOxygen { get; private set; }
        public float CurrentDurability { get; private set; }
        public float CurrentCargoWeight { get; private set; }
        public int CurrentCargoGold { get; private set; }
        public float SonarCooldownRemaining { get; private set; }

        // Compatibility property aliases
        public float CurrentWeight => CurrentCargoWeight;
        public float MaxWeight => FinalMaxCargoWeight;
        public float CurrentHp => CurrentDurability;
        public float MaxHp => FinalMaxDurability;
        public float MaxOxygen => FinalMaxOxygen;
        public bool IsOverloaded => CurrentCargoWeight > FinalMaxCargoWeight;
        public Vector2 MoveInput => _moveInput;

        public float FinalThrustForce { get; private set; }
        public float FinalMaxSpeed { get; private set; }
        public float FinalMaxOxygen { get; private set; }
        public float FinalMaxDurability { get; private set; }
        public float FinalMaxCargoWeight { get; private set; }
        public float FinalSafeMaxDepth { get; private set; }
        public float FinalSonarCooldown { get; private set; }

        private Rigidbody2D _rb;
        private GameManager _gameManager;
        private GameplayUIManager _uiManager;
        private GameState _previousObservedState = GameState.Title;

        private InputAction _moveAction;
        private InputAction _dropCargoAction;
        private InputAction _sonarAction;

        private Vector2 _moveInput;
        private bool _hasDivedDeepEnough;
        private float _sessionMaxDepth;
        private bool _loggedBlockedWarning;
        private float _wallBlockTimer;
        private readonly List<CargoItem> _carriedCargo = new List<CargoItem>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            _rb = GetComponent<Rigidbody2D>();
            EnsureDynamicRigidbody();

            SetupEmbeddedInputActions();
            RecalculateStats();
            ResetDiveSessionState();
        }

        private void OnEnable()
        {
            EnableInputActions();
            BindGameManager();
        }

        private void Start()
        {
            BindGameManager();
            _uiManager = GameplayUIManager.Instance != null
                ? GameplayUIManager.Instance
                : FindFirstObjectByType<GameplayUIManager>();

            if (FindFirstObjectByType<Canvas>() == null)
            {
                allowMovementInAnyState = true;
            }

            SyncRosterSelection();
            RecalculateStats();
            ResetDiveSessionState();
        }

        private void OnDisable()
        {
            DisableInputActions();
            UnbindGameManager();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            DisposeInputActions();
        }

        private void Update()
        {
            BindGameManager();
            ReadMovementInput();

            debugInputVector = _moveInput;
            if (_rb != null)
            {
                debugCurrentVelocity = _rb.linearVelocity;
            }

            if (_wallBlockTimer > 0f)
            {
                _wallBlockTimer -= Time.deltaTime;
                if (_wallBlockTimer <= 0f)
                {
                    debugBlockingCollider = "없음";
                }
            }

            if (!CanControlSubmarine())
            {
                string stateName = _gameManager != null ? _gameManager.CurrentState.ToString() : "NoGameManager";
                debugStatus = "이동 잠김 (현재 상태: " + stateName + ")";
                _moveInput = Vector2.zero;
                return;
            }

            if (Time.timeScale <= 0.001f)
            {
                debugStatus = "이동 잠김 (Time.timeScale = 0 일시정지 상태)";
                return;
            }

            debugStatus = "정상 조종 중 (Playing)";
            UpdateFacingDirection();
            UpdateTimersAndVitals();
            CheckSurfaceReturnSettlement();
            PushHudUpdate();
        }

        private void FixedUpdate()
        {
            if (_rb == null)
            {
                return;
            }

            EnsureDynamicRigidbody();

            if (!CanControlSubmarine())
            {
                _rb.linearVelocity = Vector2.Lerp(_rb.linearVelocity, Vector2.zero, Time.fixedDeltaTime * 5f);
                return;
            }

            ApplySubmarinePhysics();
            ClampWorldBounds();
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision == null || collision.collider == null)
            {
                return;
            }

            for (int i = 0; i < collision.contactCount; i++)
            {
                Vector2 normal = collision.GetContact(i).normal;
                if (Mathf.Abs(normal.x) > 0.5f)
                {
                    debugBlockingCollider = collision.collider.gameObject.name + " (X축 벽 충돌 중)";
                    _wallBlockTimer = 0.25f;

                    if (Mathf.Abs(_moveInput.x) > 0.1f && !_loggedBlockedWarning)
                    {
                        _loggedBlockedWarning = true;
                        Debug.LogWarning("[SubmarineController] 좌우 이동이 '" + collision.collider.gameObject.name + "' 콜라이더에 막혀 있습니다! OceanWorldGenerator의 바다 폭(Sea Width) 설정이 0이거나 너무 좁지 않은지 확인하세요.");
                    }
                    break;
                }
            }
        }

        private void EnsureDynamicRigidbody()
        {
            if (_rb == null) return;
            if (_rb.bodyType != RigidbodyType2D.Dynamic)
            {
                _rb.bodyType = RigidbodyType2D.Dynamic;
            }
            _rb.simulated = true;
            _rb.mass = 1f;
            _rb.gravityScale = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        #region Embedded Unity 6 InputSystem + Universal Fallback

        private void SetupEmbeddedInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/s")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/a")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/d")
                .With("Right", "<Keyboard>/rightArrow");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _dropCargoAction = new InputAction("DropCargo", InputActionType.Button);
            _dropCargoAction.AddBinding("<Keyboard>/x");
            _dropCargoAction.AddBinding("<Gamepad>/buttonWest");
            _dropCargoAction.performed += OnDropCargoPerformed;

            _sonarAction = new InputAction("SonarPulse", InputActionType.Button);
            _sonarAction.AddBinding("<Keyboard>/space");
            _sonarAction.AddBinding("<Gamepad>/buttonSouth");
            _sonarAction.performed += OnSonarPerformed;
        }

        private void EnableInputActions()
        {
            if (_moveAction != null && !_moveAction.enabled) _moveAction.Enable();
            if (_dropCargoAction != null && !_dropCargoAction.enabled) _dropCargoAction.Enable();
            if (_sonarAction != null && !_sonarAction.enabled) _sonarAction.Enable();
        }

        private void DisableInputActions()
        {
            if (_moveAction != null && _moveAction.enabled) _moveAction.Disable();
            if (_dropCargoAction != null && _dropCargoAction.enabled) _dropCargoAction.Disable();
            if (_sonarAction != null && _sonarAction.enabled) _sonarAction.Disable();
        }

        private void DisposeInputActions()
        {
            if (_dropCargoAction != null)
            {
                _dropCargoAction.performed -= OnDropCargoPerformed;
                _dropCargoAction.Dispose();
                _dropCargoAction = null;
            }

            if (_sonarAction != null)
            {
                _sonarAction.performed -= OnSonarPerformed;
                _sonarAction.Dispose();
                _sonarAction = null;
            }

            if (_moveAction != null)
            {
                _moveAction.Dispose();
                _moveAction = null;
            }
        }

        private void ReadMovementInput()
        {
            Vector2 input = Vector2.zero;

            if (_moveAction != null)
            {
                input = _moveAction.ReadValue<Vector2>();
            }

            if (input.sqrMagnitude < 0.001f && Keyboard.current != null)
            {
                float x = 0f;
                float y = 0f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;
                input = new Vector2(x, y);
            }

            if (input.sqrMagnitude < 0.001f)
            {
                try
                {
                    float lx = Input.GetAxisRaw("Horizontal");
                    float ly = Input.GetAxisRaw("Vertical");
                    input = new Vector2(lx, ly);
                }
                catch (InvalidOperationException)
                {
                }
            }

            _moveInput = Vector2.ClampMagnitude(input, 1f);
        }

        private void OnDropCargoPerformed(InputAction.CallbackContext ctx)
        {
            if (!CanControlSubmarine())
            {
                return;
            }

            DropHeaviestCargo();
        }

        private void OnSonarPerformed(InputAction.CallbackContext ctx)
        {
            if (!CanControlSubmarine())
            {
                return;
            }

            TriggerSonarScan();
        }

        #endregion

        #region Physics & Movement

        private bool CanControlSubmarine()
        {
            if (allowMovementInAnyState)
            {
                return true;
            }

            if (_gameManager == null)
            {
                return true;
            }

            return _gameManager.CurrentState == GameState.Playing;
        }

        private void ApplySubmarinePhysics()
        {
            float safeThrust = Mathf.Max(8f, FinalThrustForce);
            float safeMaxSpeed = Mathf.Max(3f, FinalMaxSpeed);

            Vector2 thrustVector = _moveInput * safeThrust;
            _rb.AddForce(thrustVector, ForceMode2D.Force);

            float weightPenaltyMult = pilotData != null
                ? Mathf.Clamp01(1f - NormalizePercent(pilotData.weightPenaltyReducePercent))
                : 1f;

            float effectiveWeight = CurrentCargoWeight * weightPenaltyMult;
            if (effectiveWeight > 0.01f)
            {
                float sinkForce = effectiveWeight * weightSinkForcePerKg;
                _rb.AddForce(Vector2.down * sinkForce, ForceMode2D.Force);
            }

            Vector2 vel = _rb.linearVelocity;
            if (Mathf.Abs(_moveInput.x) < 0.05f)
            {
                vel.x = Mathf.MoveTowards(vel.x, 0f, waterDrag * Time.fixedDeltaTime * safeMaxSpeed * 0.45f);
            }

            if (Mathf.Abs(_moveInput.y) < 0.05f && effectiveWeight <= 0.01f)
            {
                vel.y = Mathf.MoveTowards(vel.y, 0f, waterDrag * Time.fixedDeltaTime * safeMaxSpeed * 0.45f);
            }

            float overloadRatio = FinalMaxCargoWeight > 0.1f ? Mathf.Max(0f, (effectiveWeight - FinalMaxCargoWeight) / FinalMaxCargoWeight) : 0f;
            float currentMaxSpeed = safeMaxSpeed * (1f + overloadRatio * 0.35f);

            if (vel.sqrMagnitude > currentMaxSpeed * currentMaxSpeed)
            {
                vel = Vector2.ClampMagnitude(vel, currentMaxSpeed);
            }

            _rb.linearVelocity = vel;
        }

        private void ClampWorldBounds()
        {
            Vector3 pos = transform.position;
            Vector2 vel = _rb.linearVelocity;

            if (pos.y > 0.25f)
            {
                pos.y = 0.25f;
                if (vel.y > 0f)
                {
                    vel.y = 0f;
                }
            }

            float boundX = Mathf.Max(10f, maxHorizontalBound);
            if (pos.x < -boundX)
            {
                pos.x = -boundX;
                if (vel.x < 0f) vel.x = 0f;
            }
            else if (pos.x > boundX)
            {
                pos.x = boundX;
                if (vel.x > 0f) vel.x = 0f;
            }

            transform.position = pos;
            _rb.linearVelocity = vel;
        }

        private void UpdateFacingDirection()
        {
            if (Mathf.Abs(_moveInput.x) > 0.05f)
            {
                Vector3 scale = transform.localScale;
                float absX = Mathf.Abs(scale.x) > 0.01f ? Mathf.Abs(scale.x) : 1f;
                scale.x = _moveInput.x > 0f ? absX : -absX;
                transform.localScale = scale;
            }
        }

        #endregion

        #region Stats, GameState & Session Lifecycle

        private void BindGameManager()
        {
            if (_gameManager != null)
            {
                return;
            }

            _gameManager = GameManager.Instance != null
                ? GameManager.Instance
                : FindFirstObjectByType<GameManager>();

            if (_gameManager != null)
            {
                _previousObservedState = _gameManager.CurrentState;
                _gameManager.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void UnbindGameManager()
        {
            if (_gameManager == null)
            {
                return;
            }

            _gameManager.OnStateChanged -= HandleGameStateChanged;
            _gameManager = null;
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState == GameState.Playing && _previousObservedState != GameState.Paused)
            {
                SyncRosterSelection();
                RecalculateStats();
                ResetDiveSessionState();
            }

            _previousObservedState = newState;
        }

        public void SyncRosterSelection()
        {
            if (_uiManager == null)
            {
                _uiManager = GameplayUIManager.Instance != null
                    ? GameplayUIManager.Instance
                    : FindFirstObjectByType<GameplayUIManager>();
            }

            if (_uiManager != null)
            {
                if (submarineRoster != null && submarineRoster.Length > 0)
                {
                    int rawSubIdx = ReadIntMember(_uiManager, 0, "SelectedSubmarineIndex", "SubmarineIndex", "selectedSubmarineIndex");
                    int sIdx = Mathf.Clamp(rawSubIdx, 0, submarineRoster.Length - 1);
                    if (submarineRoster[sIdx] != null)
                    {
                        submarineData = submarineRoster[sIdx];
                    }
                }

                if (pilotRoster != null && pilotRoster.Length > 0)
                {
                    int rawPilotIdx = ReadIntMember(_uiManager, 0, "SelectedPilotIndex", "SelectedExplorerIndex", "PilotIndex", "ExplorerIndex", "selectedPilotIndex", "selectedExplorerIndex");
                    int pIdx = Mathf.Clamp(rawPilotIdx, 0, pilotRoster.Length - 1);
                    if (pilotRoster[pIdx] != null)
                    {
                        pilotData = pilotRoster[pIdx];
                    }
                }
            }
        }

        public void RecalculateStats()
        {
            float baseThrust = (submarineData != null && submarineData.thrustForce > 0.1f) ? submarineData.thrustForce : fallbackThrustForce;
            float baseSpeed = (submarineData != null && submarineData.maxSpeed > 0.1f) ? submarineData.maxSpeed : fallbackMaxSpeed;
            float baseOxy = (submarineData != null && submarineData.maxOxygen > 1f) ? submarineData.maxOxygen : 100f;
            float baseHp = (submarineData != null && submarineData.maxDurability > 1f) ? submarineData.maxDurability : 100f;
            float baseCargo = (submarineData != null && submarineData.maxCargoWeight > 1f) ? submarineData.maxCargoWeight : 35f;
            float baseSafeDepth = (submarineData != null && submarineData.safeMaxDepth > 1f) ? submarineData.safeMaxDepth : 150f;

            float extraOxy = ReadFloatMember(_gameManager, 0f, "ExtraOxygenBonus", "ExtraOxygen", "OxygenBonus", "PermanentOxygenBonus", "extraOxygenBonus", "extraOxygen");
            float extraThrust = ReadFloatMember(_gameManager, 0f, "ExtraThrustBonus", "ExtraThrust", "ThrustBonus", "PermanentThrustBonus", "extraThrustBonus", "extraThrust");
            float extraCargo = ReadFloatMember(_gameManager, 0f, "ExtraCargoBonus", "ExtraCargo", "CargoBonus", "ExtraWeightBonus", "PermanentCargoBonus", "extraCargoBonus", "extraCargo");

            float sonarReduce = pilotData != null ? Mathf.Clamp(NormalizePercent(pilotData.sonarCooldownReducePercent), 0f, 0.75f) : 0f;

            FinalThrustForce = baseThrust + extraThrust;
            FinalMaxSpeed = baseSpeed + (extraThrust * 0.12f);
            FinalMaxOxygen = baseOxy + extraOxy;
            FinalMaxDurability = baseHp;
            FinalMaxCargoWeight = baseCargo + extraCargo;
            FinalSafeMaxDepth = baseSafeDepth;
            FinalSonarCooldown = Mathf.Max(1.0f, baseSonarCooldown * (1f - sonarReduce));
        }

        public void ResetDiveSessionState()
        {
            transform.position = Vector3.zero;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }

            CurrentOxygen = FinalMaxOxygen;
            CurrentDurability = FinalMaxDurability;
            SonarCooldownRemaining = 0f;

            _carriedCargo.Clear();
            CurrentCargoWeight = 0f;
            CurrentCargoGold = 0;

            _hasDivedDeepEnough = false;
            _sessionMaxDepth = 0f;
        }

        private float NormalizePercent(float rawVal)
        {
            return rawVal > 1.0f ? rawVal * 0.01f : rawVal;
        }

        #endregion

        #region Vitals, Cargo, Sonar & Surface Return

        private void UpdateTimersAndVitals()
        {
            if (SonarCooldownRemaining > 0f)
            {
                SonarCooldownRemaining = Mathf.Max(0f, SonarCooldownRemaining - Time.deltaTime);
            }

            float depth = CurrentDepth;
            if (depth > _sessionMaxDepth)
            {
                _sessionMaxDepth = depth;
            }

            if (depth >= minDiveDepthForSettlement)
            {
                _hasDivedDeepEnough = true;
            }

            if (depth > 0.5f)
            {
                float oxySave = pilotData != null ? Mathf.Clamp(NormalizePercent(pilotData.oxygenSavePercent), 0f, 0.75f) : 0f;
                float drainRate = baseOxygenDrainPerSec * (1f - oxySave);
                CurrentOxygen = Mathf.Max(0f, CurrentOxygen - drainRate * Time.deltaTime);

                if (CurrentOxygen <= 0f)
                {
                    TriggerFailure("산소가 완전히 고갈되었습니다.");
                    return;
                }
            }
            else
            {
                CurrentOxygen = Mathf.Min(FinalMaxOxygen, CurrentOxygen + (FinalMaxOxygen * 0.35f * Time.deltaTime));
            }

            if (depth > FinalSafeMaxDepth)
            {
                float excessRatio = (depth - FinalSafeMaxDepth) / 50f;
                float pressureDmg = overDepthDamagePerSec * (1f + excessRatio) * Time.deltaTime;
                CurrentDurability = Mathf.Max(0f, CurrentDurability - pressureDmg);

                if (CurrentDurability <= 0f)
                {
                    TriggerFailure("한계 수심 초과로 선체가 수압에 파괴되었습니다.");
                }
            }
        }

        public bool TryCollectTreasure(string itemName, float weight, int baseGold)
        {
            return TryCollectTreasure(itemName, weight, baseGold, new Color(1f, 0.85f, 0.25f, 1f));
        }

        public bool TryCollectTreasure(string itemName, float weight, int baseGold, Color color)
        {
            float goldBonus = pilotData != null ? Mathf.Max(0f, NormalizePercent(pilotData.goldBonusPercent)) : 0f;
            int finalGold = Mathf.RoundToInt(baseGold * (1f + goldBonus));

            CargoItem newItem = new CargoItem(itemName, Mathf.Max(0.1f, weight), finalGold, color);
            _carriedCargo.Add(newItem);
            RecalculateCargoTotals();
            return true;
        }

        public void DropHeaviestCargo()
        {
            if (_carriedCargo.Count == 0)
            {
                return;
            }

            int heaviestIndex = 0;
            for (int i = 1; i < _carriedCargo.Count; i++)
            {
                if (_carriedCargo[i].weight > _carriedCargo[heaviestIndex].weight)
                {
                    heaviestIndex = i;
                }
            }

            CargoItem dropped = _carriedCargo[heaviestIndex];
            _carriedCargo.RemoveAt(heaviestIndex);
            RecalculateCargoTotals();

            if (_rb != null)
            {
                _rb.AddForce(Vector2.up * cargoDropUpwardBoost, ForceMode2D.Impulse);
            }

            OnAnyCargoDropped?.Invoke(dropped, transform.position);
        }

        private void RecalculateCargoTotals()
        {
            float totalWeight = 0f;
            int totalGold = 0;

            for (int i = 0; i < _carriedCargo.Count; i++)
            {
                totalWeight += _carriedCargo[i].weight;
                totalGold += _carriedCargo[i].goldValue;
            }

            CurrentCargoWeight = totalWeight;
            CurrentCargoGold = totalGold;
        }

        public void TriggerSonarScan()
        {
            if (SonarCooldownRemaining > 0f)
            {
                return;
            }

            SonarCooldownRemaining = FinalSonarCooldown;
            OnAnySonarTriggered?.Invoke(transform.position, sonarScanRadius);

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, sonarScanRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null)
                {
                    continue;
                }

                TreasureItem treasure = hits[i].GetComponentInParent<TreasureItem>();
                if (treasure != null)
                {
                    treasure.SendMessage("OnSonarPinged", SendMessageOptions.DontRequireReceiver);
                }
            }
        }

        public void TakeHullDamage(float amount)
        {
            TakeDamage(amount);
        }

        public void TakeHullDamage(float amount, Vector2 knockbackImpulse)
        {
            TakeDamage(amount);
            if (_rb != null && knockbackImpulse.sqrMagnitude > 0.001f)
            {
                _rb.AddForce(knockbackImpulse, ForceMode2D.Impulse);
            }
        }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || !CanControlSubmarine())
            {
                return;
            }

            CurrentDurability = Mathf.Max(0f, CurrentDurability - amount);
            OnAnyHullDamaged?.Invoke(amount);

            if (CurrentDurability <= 0f)
            {
                TriggerFailure("위험 생물 및 장애물 충돌로 선체가 파괴되었습니다.");
            }
        }

        private void CheckSurfaceReturnSettlement()
        {
            if (!_hasDivedDeepEnough || CurrentDepth > 0.25f)
            {
                return;
            }

            if (_carriedCargo.Count > 0 && _gameManager != null)
            {
                _hasDivedDeepEnough = false;
                NotifyDiveSuccess(_gameManager, CurrentCargoGold, _sessionMaxDepth);
            }
        }

        private void TriggerFailure(string reason)
        {
            if (_gameManager != null)
            {
                NotifyDiveFailure(_gameManager, reason);
            }
            else
            {
                ResetDiveSessionState();
            }
        }

        private void PushHudUpdate()
        {
            if (_uiManager == null)
            {
                return;
            }

            float oxyRatio = FinalMaxOxygen > 0.01f ? CurrentOxygen / FinalMaxOxygen : 0f;
            float hpRatio = FinalMaxDurability > 0.01f ? CurrentDurability / FinalMaxDurability : 0f;
            _uiManager.UpdateHUD(CurrentDepth, oxyRatio, hpRatio, CurrentCargoWeight, FinalMaxCargoWeight, CurrentCargoGold);
        }

        #endregion

        #region Safe Cross-Script Reflection Bridge

        private static int ReadIntMember(object target, int defaultValue, params string[] names)
        {
            if (target == null) return defaultValue;
            Type type = target.GetType();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            for (int i = 0; i < names.Length; i++)
            {
                PropertyInfo prop = type.GetProperty(names[i], flags);
                if (prop != null && prop.CanRead)
                {
                    object val = prop.GetValue(target);
                    if (val is int intVal) return intVal;
                    if (val is float floatVal) return Mathf.RoundToInt(floatVal);
                }

                FieldInfo field = type.GetField(names[i], flags);
                if (field != null)
                {
                    object val = field.GetValue(target);
                    if (val is int intVal) return intVal;
                    if (val is float floatVal) return Mathf.RoundToInt(floatVal);
                }
            }

            return defaultValue;
        }

        private static float ReadFloatMember(object target, float defaultValue, params string[] names)
        {
            if (target == null) return defaultValue;
            Type type = target.GetType();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            for (int i = 0; i < names.Length; i++)
            {
                PropertyInfo prop = type.GetProperty(names[i], flags);
                if (prop != null && prop.CanRead)
                {
                    object val = prop.GetValue(target);
                    if (val is float floatVal) return floatVal;
                    if (val is int intVal) return intVal;
                }

                FieldInfo field = type.GetField(names[i], flags);
                if (field != null)
                {
                    object val = field.GetValue(target);
                    if (val is float floatVal) return floatVal;
                    if (val is int intVal) return intVal;
                }
            }

            return defaultValue;
        }

        private static void WriteMemberIfExists(object target, object value, params string[] names)
        {
            if (target == null) return;
            Type type = target.GetType();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            for (int i = 0; i < names.Length; i++)
            {
                PropertyInfo prop = type.GetProperty(names[i], flags);
                if (prop != null && prop.CanWrite && prop.PropertyType.IsInstanceOfType(value))
                {
                    prop.SetValue(target, value);
                    return;
                }

                FieldInfo field = type.GetField(names[i], flags);
                if (field != null && field.FieldType.IsInstanceOfType(value))
                {
                    field.SetValue(target, value);
                    return;
                }
            }
        }

        private static void NotifyDiveSuccess(GameManager gm, int earnedGold, float maxDepth)
        {
            Type gmType = gm.GetType();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            WriteMemberIfExists(gm, maxDepth, "MaxReachedDepth", "LastReachedDepth", "SessionMaxDepth");
            WriteMemberIfExists(gm, earnedGold, "PendingRewardGold", "LastEarnedGold", "EarnedGold");

            MethodInfo m = gmType.GetMethod("CompleteDiveSuccess", flags);
            if (m != null)
            {
                ParameterInfo[] parameters = m.GetParameters();
                if (parameters.Length == 2)
                {
                    m.Invoke(gm, new object[] { earnedGold, maxDepth });
                    return;
                }
                if (parameters.Length == 1)
                {
                    m.Invoke(gm, new object[] { earnedGold });
                    return;
                }
                if (parameters.Length == 0)
                {
                    m.Invoke(gm, null);
                    return;
                }
            }

            TrySetGameState(gm, GameState.Result);
        }

        private static void NotifyDiveFailure(GameManager gm, string reason)
        {
            Type gmType = gm.GetType();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            WriteMemberIfExists(gm, reason, "FailureReason", "GameOverReason", "LastFailureReason", "failureReason");

            string[] candidateMethods = { "TriggerGameOver", "GameOver", "SetGameOver", "FailDive", "OnDiveFailed" };
            for (int i = 0; i < candidateMethods.Length; i++)
            {
                MethodInfo m = gmType.GetMethod(candidateMethods[i], flags);
                if (m != null)
                {
                    ParameterInfo[] parameters = m.GetParameters();
                    if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string))
                    {
                        m.Invoke(gm, new object[] { reason });
                        return;
                    }
                    if (parameters.Length == 0)
                    {
                        m.Invoke(gm, null);
                        return;
                    }
                }
            }

            TrySetGameState(gm, GameState.GameOver);
        }

        private static void TrySetGameState(GameManager gm, GameState targetState)
        {
            Type gmType = gm.GetType();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            string[] stateMethods = { "ChangeState", "SetState", "SetGameState" };
            for (int i = 0; i < stateMethods.Length; i++)
            {
                MethodInfo m = gmType.GetMethod(stateMethods[i], flags);
                if (m != null && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(GameState))
                {
                    m.Invoke(gm, new object[] { targetState });
                    return;
                }
            }
        }

        #endregion
    }
}
