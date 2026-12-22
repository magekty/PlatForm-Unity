using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class SpeedrunDebugOverlay : MonoBehaviour
{
    [Header("Visual Guide Settings")]
    public float collisionRayLength = 3.5f;
    public float stompConeRadius = 1.6f;
    public int stompConeSegments = 16;
    public float lineWidth = 0.06f;

    private InputAction _toggleDebugAction;
    private PlayerRotatorController _player;

    private Material _lineMaterial;
    private LineRenderer _collisionRayLine;
    private readonly List<LineRenderer> _stompConeLines = new List<LineRenderer>();

    private GUIStyle _boxStyle;
    private GUIStyle _labelStyle;
    private GUIStyle _warningStyle;
    private Texture2D _bgTex;

    private void Awake()
    {
        _toggleDebugAction = new InputAction("ToggleDebugOverlay", InputActionType.Button, "<Keyboard>/f4");
        _toggleDebugAction.performed += OnToggleDebugPerformed;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        }
        _lineMaterial = new Material(shader);

        CreateCollisionRayLine();
    }

    private void OnEnable()
    {
        _toggleDebugAction?.Enable();
    }

    private void OnDisable()
    {
        _toggleDebugAction?.Disable();
        HideAllVisualLines();
    }

    private void OnDestroy()
    {
        if (_toggleDebugAction != null)
        {
            _toggleDebugAction.performed -= OnToggleDebugPerformed;
            _toggleDebugAction.Dispose();
        }

        if (_lineMaterial != null)
        {
            Destroy(_lineMaterial);
        }

        if (_bgTex != null)
        {
            Destroy(_bgTex);
        }
    }

    private void OnToggleDebugPerformed(InputAction.CallbackContext ctx)
    {
        if (LevelDesignManager.Instance != null)
        {
            LevelDesignManager.Instance.debugModeActive = !LevelDesignManager.Instance.debugModeActive;
        }
    }

    private void LateUpdate()
    {
        LevelDesignManager cfg = LevelDesignManager.Instance;
        if (cfg == null || !cfg.debugModeActive)
        {
            HideAllVisualLines();
            return;
        }

        if (_player == null)
        {
            _player = FindFirstObjectByType<PlayerRotatorController>();
        }

        UpdateCollisionRayVisual(cfg);
        UpdateStompConeVisuals(cfg);
    }

    private void CreateCollisionRayLine()
    {
        GameObject rayObj = new GameObject("Debug_CollisionRay");
        rayObj.transform.SetParent(transform, false);
        _collisionRayLine = rayObj.AddComponent<LineRenderer>();
        ConfigureLineRenderer(_collisionRayLine, 2, false);
        _collisionRayLine.enabled = false;
    }

    private LineRenderer GetOrCreateStompConeLine(int index)
    {
        while (_stompConeLines.Count <= index)
        {
            GameObject coneObj = new GameObject($"Debug_StompCone_{_stompConeLines.Count}");
            coneObj.transform.SetParent(transform, false);
            LineRenderer lr = coneObj.AddComponent<LineRenderer>();
            ConfigureLineRenderer(lr, stompConeSegments + 3, true);
            lr.enabled = false;
            _stompConeLines.Add(lr);
        }
        return _stompConeLines[index];
    }

    private void ConfigureLineRenderer(LineRenderer lr, int positionCount, bool loop)
    {
        lr.material = _lineMaterial;
        lr.positionCount = positionCount;
        lr.loop = loop;
        lr.startWidth = lineWidth;
        lr.endWidth = lineWidth;
        lr.useWorldSpace = true;
        lr.sortingOrder = 500;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;
    }

    private void UpdateCollisionRayVisual(LevelDesignManager cfg)
    {
        if (_collisionRayLine == null) return;

        if (!cfg.showCollisionRays || _player == null)
        {
            _collisionRayLine.enabled = false;
            return;
        }

        _collisionRayLine.enabled = true;

        Vector3 start = _player.transform.position;
        start.z = -0.5f;

        float dirX = _player.FacingDirection >= 0 ? 1f : -1f;
        float dynamicLength = Mathf.Max(1.2f, collisionRayLength * Mathf.Max(0.35f, _player.SpeedRatio));
        Vector3 end = start + new Vector3(dirX * dynamicLength, 0f, 0f);

        Color rayColor = _player.IsDangerSpeed ? Color.red : Color.green;
        _collisionRayLine.startColor = rayColor;
        _collisionRayLine.endColor = rayColor;
        _collisionRayLine.SetPosition(0, start);
        _collisionRayLine.SetPosition(1, end);
    }

    private void UpdateStompConeVisuals(LevelDesignManager cfg)
    {
        if (!cfg.showStompCone)
        {
            for (int i = 0; i < _stompConeLines.Count; i++)
            {
                if (_stompConeLines[i] != null)
                {
                    _stompConeLines[i].enabled = false;
                }
            }
            return;
        }

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        int activeCount = 0;
        float halfAngle = Mathf.Clamp(cfg.stompAngleThreshold, 5f, 175f);

        for (int i = 0; i < enemies.Length; i++)
        {
            GameObject enemy = enemies[i];
            if (enemy == null || !enemy.activeInHierarchy) continue;

            LineRenderer lr = GetOrCreateStompConeLine(activeCount);
            activeCount++;

            lr.enabled = true;
            lr.startColor = Color.yellow;
            lr.endColor = Color.yellow;

            int totalPoints = stompConeSegments + 3;
            if (lr.positionCount != totalPoints)
            {
                lr.positionCount = totalPoints;
            }

            Vector3 origin = enemy.transform.position;
            origin.z = -0.5f;

            lr.SetPosition(0, origin);

            for (int s = 0; s <= stompConeSegments; s++)
            {
                float t = (float)s / stompConeSegments;
                float angleDeg = Mathf.Lerp(-halfAngle, halfAngle, t);
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
                lr.SetPosition(s + 1, origin + dir * stompConeRadius);
            }

            lr.SetPosition(totalPoints - 1, origin);
        }

        for (int i = activeCount; i < _stompConeLines.Count; i++)
        {
            if (_stompConeLines[i] != null)
            {
                _stompConeLines[i].enabled = false;
            }
        }
    }

    private void HideAllVisualLines()
    {
        if (_collisionRayLine != null)
        {
            _collisionRayLine.enabled = false;
        }

        for (int i = 0; i < _stompConeLines.Count; i++)
        {
            if (_stompConeLines[i] != null)
            {
                _stompConeLines[i].enabled = false;
            }
        }
    }

    private void InitGuiStyles()
    {
        if (_bgTex == null)
        {
            _bgTex = new Texture2D(1, 1);
            _bgTex.SetPixel(0, 0, new Color(0.05f, 0.08f, 0.14f, 0.82f));
            _bgTex.Apply();
        }

        if (_boxStyle == null)
        {
            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _bgTex;
            _boxStyle.padding = new RectOffset(14, 14, 12, 12);
        }

        if (_labelStyle == null)
        {
            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.fontSize = 15;
            _labelStyle.normal.textColor = Color.white;
        }

        if (_warningStyle == null)
        {
            _warningStyle = new GUIStyle(GUI.skin.label);
            _warningStyle.fontSize = 15;
            _warningStyle.fontStyle = FontStyle.Bold;
            _warningStyle.normal.textColor = new Color(1f, 0.35f, 0.35f, 1f);
        }
    }

    private void OnGUI()
    {
        LevelDesignManager cfg = LevelDesignManager.Instance;
        if (cfg == null || !cfg.debugModeActive || !cfg.showVelocityStats) return;

        if (_player == null)
        {
            _player = FindFirstObjectByType<PlayerRotatorController>();
        }

        InitGuiStyles();

        float boxWidth = 340f;
        float boxHeight = 195f;
        Rect panelRect = new Rect(Screen.width - boxWidth - 20f, 20f, boxWidth, boxHeight);

        GUILayout.BeginArea(panelRect, _boxStyle);
        GUILayout.Label("[F4 DEBUG MODE - PHYSICS TELEMETRY]", _labelStyle);
        GUILayout.Space(6f);

        if (_player != null)
        {
            float speedPercent = _player.SpeedRatio * 100f;
            float dangerPercent = cfg.wallDamageSpeedRatio * 100f;
            int rotationAngle = _player.CurrentRotationStep * 90;

            GUILayout.Label($"속도: {_player.CurrentSpeed:F2} / {cfg.maxSpeed:F1} ({speedPercent:F0}%)", _labelStyle);

            if (_player.IsDangerSpeed)
            {
                GUILayout.Label($"벽 충돌 위험: 경고! ({dangerPercent:F0}% 초과)", _warningStyle);
            }
            else
            {
                GUILayout.Label($"벽 충돌 위험: 안전 ({dangerPercent:F0}% 이하)", _labelStyle);
            }

            GUILayout.Label($"수직 속도: {_player.VerticalVelocity:F2} m/s", _labelStyle);
            GUILayout.Label($"지형 회전 각도: {rotationAngle}° (Step {_player.CurrentRotationStep})", _labelStyle);
            GUILayout.Label($"지면 접촉(Grounded): {(_player.IsGrounded ? "TRUE" : "FALSE")}", _labelStyle);
        }
        else
        {
            GUILayout.Label("PlayerRotatorController 탐색 중...", _warningStyle);
        }

        GUILayout.EndArea();
    }
}
