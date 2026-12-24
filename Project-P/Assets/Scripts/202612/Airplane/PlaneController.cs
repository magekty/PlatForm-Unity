using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlaneController : MonoBehaviour
{
    public enum FlightState
    {
        GroundRoll,
        TakeoffLiftoff,
        Flying,
        Stall
    }

    [Header("ScriptableObject Data")]
    public FlightDataSO flightData;

    public float CurrentSpeed { get; private set; }
    public float CurrentAcceleration { get; private set; }
    public float SpeedRatio { get; private set; }
    public float Altitude { get; private set; }
    public float StartX { get; private set; }
    public float GroundSurfaceY { get; private set; }
    public FlightState CurrentState { get; private set; }

    private Rigidbody2D _rb;
    private BoxCollider2D _col;
    private InputAction _throttleAction;
    private InputAction _pitchAction;
    private InputAction _restartAction;

    private bool _isThrottleHeld;
    private float _pitchInput;
    private bool _isGrounded;
    private float _planeCenterOnGroundY;
    private float _previousSpeed;
    private float _smoothedAcceleration;
    private float _currentAngle;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<BoxCollider2D>();

        if (flightData == null)
        {
            flightData = ScriptableObject.CreateInstance<FlightDataSO>();
        }

        ApplyZeroBounceMaterial();
        SetupEmbeddedInputActions();

        // 시작 위치 기준으로 바닥 표면 높이를 정확히 계산해 X/Y 오차 원천 차단
        float halfHeight = _col.size.y * 0.5f * Mathf.Abs(transform.lossyScale.y);
        StartX = transform.position.x;
        _planeCenterOnGroundY = transform.position.y;
        GroundSurfaceY = _planeCenterOnGroundY - halfHeight;
    }

    private void ApplyZeroBounceMaterial()
    {
        if (_col.sharedMaterial == null)
        {
            PhysicsMaterial2D smoothMat = new PhysicsMaterial2D("PlaneZeroBounceMat")
            {
                friction = 0f,
                bounciness = 0f
            };
            _col.sharedMaterial = smoothMat;
        }
    }

    private void SetupEmbeddedInputActions()
    {
        _throttleAction = new InputAction("Throttle", InputActionType.Button, "<Keyboard>/space");

        _pitchAction = new InputAction("Pitch", InputActionType.Value);
        _pitchAction.AddCompositeBinding("1DAxis")
            .With("Positive", "<Keyboard>/upArrow")
            .With("Negative", "<Keyboard>/downArrow");

        _restartAction = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
    }

    private void OnEnable()
    {
        _throttleAction?.Enable();
        _pitchAction?.Enable();
        _restartAction?.Enable();
    }

    private void OnDisable()
    {
        _throttleAction?.Disable();
        _pitchAction?.Disable();
        _restartAction?.Disable();
    }

    private void OnDestroy()
    {
        _throttleAction?.Dispose();
        _pitchAction?.Dispose();
        _restartAction?.Dispose();
    }

    private void Start()
    {
        CurrentSpeed = 0f;
        CurrentAcceleration = 0f;
        SpeedRatio = 0f;
        Altitude = 0f;
        CurrentState = FlightState.GroundRoll;
        _isGrounded = true;

        _previousSpeed = 0f;
        _smoothedAcceleration = 0f;
        _currentAngle = 0f;

        _rb.gravityScale = 1.0f;
        _rb.freezeRotation = true;
        _rb.linearDamping = 0f;
        _rb.angularDamping = 0f;
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _rb.linearVelocity = Vector2.zero;
        _rb.position = new Vector2(StartX, _planeCenterOnGroundY);
        _rb.MoveRotation(0f);
    }

    private void Update()
    {
        if (_restartAction != null && _restartAction.WasPressedThisFrame())
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        _isThrottleHeld = _throttleAction != null && _throttleAction.IsPressed();
        _pitchInput = _pitchAction != null ? _pitchAction.ReadValue<float>() : 0f;

        Altitude = Mathf.Max(0f, _rb.position.y - _planeCenterOnGroundY);
        SpeedRatio = Mathf.Clamp01(CurrentSpeed / Mathf.Max(0.1f, flightData.maxSpeed));

        UpdateFlightState();
    }

    private void UpdateFlightState()
    {
        if (_isGrounded)
        {
            CurrentState = CurrentSpeed >= flightData.minTakeoffSpeed
                ? FlightState.TakeoffLiftoff
                : FlightState.GroundRoll;
        }
        else
        {
            CurrentState = CurrentSpeed < flightData.stallSpeed
                ? FlightState.Stall
                : FlightState.Flying;
        }
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector2 vel = _rb.linearVelocity;

        // 1. 전진 방향 벡터 및 추력/항력 계산
        float rad = _currentAngle * Mathf.Deg2Rad;
        Vector2 forwardDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

        if (_isThrottleHeld)
        {
            vel += forwardDir * (flightData.thrustForce * dt);
        }
        else
        {
            float activeDrag = _isGrounded ? flightData.groundDrag : flightData.airDrag;
            vel.x = Mathf.MoveTowards(vel.x, 0f, activeDrag * 4.5f * dt);
        }

        float forwardSpeed = Mathf.Max(0f, Vector2.Dot(vel, forwardDir));
        float gravityMag = Mathf.Abs(Physics2D.gravity.y * _rb.gravityScale);

        // 2. 기수 각도(Pitch) 제어: 이륙 속도 도달 시 Space 홀드만으로도 자연스러운 이륙 각도 형성
        if (_isGrounded)
        {
            if (forwardSpeed >= flightData.minTakeoffSpeed && _isThrottleHeld)
            {
                float targetTakeoffAngle = _pitchInput > 0f
                    ? Mathf.Max(flightData.autoTakeoffPitchAngle, _currentAngle + _pitchInput * flightData.pitchSpeed * dt)
                    : (_pitchInput < 0f ? 0f : flightData.autoTakeoffPitchAngle);

                _currentAngle = Mathf.MoveTowards(_currentAngle, targetTakeoffAngle, flightData.pitchSpeed * 0.65f * dt);
            }
            else
            {
                _currentAngle = Mathf.MoveTowards(_currentAngle, 0f, flightData.pitchSpeed * 1.5f * dt);
            }
            _currentAngle = Mathf.Clamp(_currentAngle, 0f, flightData.maxPitchAngle);
        }
        else
        {
            if (CurrentState == FlightState.Stall)
            {
                float stallTargetAngle = -35f;
                _currentAngle = Mathf.MoveTowards(_currentAngle, stallTargetAngle, flightData.pitchSpeed * 0.65f * dt);
                _currentAngle += _pitchInput * flightData.pitchSpeed * 0.3f * dt;
            }
            else
            {
                _currentAngle += _pitchInput * flightData.pitchSpeed * dt;
            }
            _currentAngle = Mathf.Clamp(_currentAngle, flightData.minPitchAngle, flightData.maxPitchAngle);
        }

        _rb.MoveRotation(_currentAngle);

        // 회전 갱신 후 방향 벡터 재계산
        rad = _currentAngle * Mathf.Deg2Rad;
        forwardDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

        // 3. 양력(Lift) 계산: 일정 속도(minTakeoffSpeed) 이상이면 Space 홀드만으로도 중력을 이기고 부유
        if (forwardSpeed >= flightData.minTakeoffSpeed && CurrentState != FlightState.Stall)
        {
            float speedFactor = forwardSpeed / flightData.minTakeoffSpeed;
            float pitchLiftBonus = Mathf.Sin(rad) * forwardSpeed * 0.45f;
            float liftAccel = (gravityMag * flightData.liftCoefficient * Mathf.Min(speedFactor, 1.35f)) + pitchLiftBonus;

            // 하강 키를 강하게 누르지 않는 한 부양 시작
            if (!(_isGrounded && _pitchInput < -0.1f))
            {
                vel.y += liftAccel * dt;

                if (_isGrounded && liftAccel > gravityMag)
                {
                    _isGrounded = false;
                }
            }

            if (!_isGrounded)
            {
                Vector2 targetVel = forwardDir * forwardSpeed;
                vel = Vector2.Lerp(vel, targetVel, 3.2f * dt);
            }
        }
        else if (!_isGrounded && CurrentState == FlightState.Stall)
        {
            float weakLift = gravityMag * 0.35f * (forwardSpeed / Mathf.Max(0.1f, flightData.stallSpeed));
            vel.y += weakLift * dt;
        }
        else if (_isGrounded)
        {
            if (vel.y > 0f) vel.y = 0f;
        }

        // 4. 최대 속도 제한
        if (vel.magnitude > flightData.maxSpeed)
        {
            vel = vel.normalized * flightData.maxSpeed;
        }

        _rb.linearVelocity = vel;

        // 5. 속도 및 가속도 갱신
        CurrentSpeed = Mathf.Max(0f, vel.x);
        float rawAccel = (CurrentSpeed - _previousSpeed) / dt;
        _smoothedAcceleration = Mathf.Lerp(_smoothedAcceleration, rawAccel, 6f * dt);
        CurrentAcceleration = _smoothedAcceleration;
        _previousSpeed = CurrentSpeed;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            _isGrounded = true;
            Vector2 vel = _rb.linearVelocity;
            if (vel.y < 0f) vel.y = 0f;
            _rb.linearVelocity = vel;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            if (_rb.linearVelocity.y <= 0.05f)
            {
                _isGrounded = true;
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            _isGrounded = false;
        }
    }

    private void OnGUI()
    {
        GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft
        };
        boxStyle.normal.textColor = Color.white;

        string stateText = CurrentState switch
        {
            FlightState.GroundRoll => "지상 활주 (Space 홀드로 가속)",
            FlightState.TakeoffLiftoff => "양력 확보! 자동 부유 이륙 중",
            FlightState.Flying => "공중 비행 중 (↑↓ 기수 조향)",
            FlightState.Stall => "실속 하강! (Space 홀드로 재가속)",
            _ => CurrentState.ToString()
        };

        float traveledDistance = Mathf.Max(0f, _rb.position.x - StartX);

        string info =
            "[2D 무한 비행 시뮬레이션]" +
            $"상태 : {stateText}" +
            $"속도 : {CurrentSpeed:F1} / {flightData.maxSpeed:F0} (부유 기준: {flightData.minTakeoffSpeed:F0})" +
            $"고도 : {Altitude:F1} m | 비행 거리 : {traveledDistance:F0} m" +
            "조작 : Space(가속·부유) | ↑↓(기수 제어) | R(재시작)";

        GUI.Box(new Rect(16, 16, 400, 128), info, boxStyle);
    }
}
