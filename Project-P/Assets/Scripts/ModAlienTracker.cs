using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ModAlienTracker : MonoBehaviour
{
    private const float PlayerMoveSpeed = 6.4f;
    private const float RepairDuration = 2.5f;
    private const float RepairRadius = 2.4f;
    private const float ExitRadius = 2.6f;
    private const float FlareCooldownMax = 6.0f;
    private const float FlareRadius = 6.5f;
    private const float ScannerSweepInterval = 1.6f;
    private const float ScannerRangeMax = 18.0f;
    private const float ScannerRangeMin = 1.8f;

    private Transform _playerTf;
    private Rigidbody2D _playerRb;
    private Transform _exitTf;

    private readonly List<Transform> _generators = new List<Transform>();
    private readonly HashSet<Transform> _fixedGenerators = new HashSet<Transform>();
    private readonly List<Transform> _aliens = new List<Transform>();

    private float _currentRepairProgress;
    private Transform _repairTarget;
    private float _flareCooldown;
    private float _scannerTimer;

    // World Tactical Ring & Directional Arc
    private Transform _trackerRoot;
    private SpriteRenderer _pulseRingSr;
    private SpriteRenderer _dirArcSr;
    private SpriteRenderer _repairBarBgSr;
    private SpriteRenderer _repairBarFillSr;
    private float _pulseAnimTimer;

    // Top-Left HUD
    private Canvas _canvas;
    private GameObject _hudPanel;
    private Text _trackerStatusText;
    private Text _nearestDistText;
    private Text _flareStatusText;
    private Text _promptText;

    private Sprite _circleSprite;
    private Sprite _rectSprite;

    private void OnEnable()
    {
        EventBus.Subscribe<EvtStageReady>(OnStageReady);
        EventBus.Subscribe<EvtStartStage>(OnStartStage);
        EventBus.Subscribe<EvtGameOver>(OnGameOver);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<EvtStageReady>(OnStageReady);
        EventBus.Unsubscribe<EvtStartStage>(OnStartStage);
        EventBus.Unsubscribe<EvtGameOver>(OnGameOver);
    }

    private void Start()
    {
        BuildUI();
        SetHudVisible(false);
    }

    private void OnStartStage(EvtStartStage evt)
    {
        ResetTrackerState();
        SetHudVisible(true);
    }

    private void OnStageReady(EvtStageReady evt)
    {
        CacheStageEntities();
        CreateWorldTrackerVisuals();
        SetHudVisible(true);
    }

    private void OnGameOver(EvtGameOver evt)
    {
        SetHudVisible(false);
    }

    private void ResetTrackerState()
    {
        _playerTf = null;
        _playerRb = null;
        _exitTf = null;
        _generators.Clear();
        _fixedGenerators.Clear();
        _aliens.Clear();

        _currentRepairProgress = 0f;
        _repairTarget = null;
        _flareCooldown = 0f;
        _scannerTimer = 0f;
        _pulseAnimTimer = 0f;

        if (_trackerRoot != null)
        {
            Destroy(_trackerRoot.gameObject);
            _trackerRoot = null;
        }
    }

    private void CacheStageEntities()
    {
        _generators.Clear();
        _fixedGenerators.Clear();
        _aliens.Clear();

        Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform tf = all[i];
            if (tf == null) continue;

            string n = tf.gameObject.name;
            if (n == "alien_player")
            {
                _playerTf = tf;
                _playerRb = tf.GetComponent<Rigidbody2D>();
            }
            else if (n.StartsWith("alien_gen_"))
            {
                _generators.Add(tf);
            }
            else if (n == "alien_exit_airlock")
            {
                _exitTf = tf;
            }
            else if (n.StartsWith("alien_monster_"))
            {
                _aliens.Add(tf);
            }
        }
    }

    private void CreateWorldTrackerVisuals()
    {
        if (GameCore.Instance == null || _playerTf == null) return;

        if (_trackerRoot != null)
        {
            Destroy(_trackerRoot.gameObject);
        }

        if (_circleSprite == null)
        {
            _circleSprite = GameCore.Instance.CreateCircleSprite(64, Color.white);
        }
        if (_rectSprite == null)
        {
            _rectSprite = GameCore.Instance.CreateRectSprite(32, 32, Color.white);
        }

        GameObject root = new GameObject("alien_tracker_world_ui");
        root.transform.SetParent(_playerTf, false);
        root.transform.localPosition = Vector3.zero;
        _trackerRoot = root.transform;

        // Expanding Motion Wave Ring
        GameObject ringGo = new GameObject("MotionWaveRing");
        ringGo.transform.SetParent(_trackerRoot, false);
        _pulseRingSr = ringGo.AddComponent<SpriteRenderer>();
        _pulseRingSr.sprite = _circleSprite;
        _pulseRingSr.color = new Color(0f, 1f, 0.53f, 0.25f);
        _pulseRingSr.sortingOrder = 2;

        // Nearest Alien Direction Pointer
        GameObject arcGo = new GameObject("DirectionPointer");
        arcGo.transform.SetParent(_trackerRoot, false);
        arcGo.transform.localScale = new Vector3(0.35f, 0.85f, 1f);
        _dirArcSr = arcGo.AddComponent<SpriteRenderer>();
        _dirArcSr.sprite = _rectSprite;
        _dirArcSr.color = new Color(0f, 1f, 0.53f, 0.85f);
        _dirArcSr.sortingOrder = 9;

        // Repair Progress Bar above Player
        GameObject barBg = new GameObject("RepairBarBg");
        barBg.transform.SetParent(_trackerRoot, false);
        barBg.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        barBg.transform.localScale = new Vector3(2.2f, 0.26f, 1f);
        _repairBarBgSr = barBg.AddComponent<SpriteRenderer>();
        _repairBarBgSr.sprite = _rectSprite;
        _repairBarBgSr.color = new Color(0.05f, 0.08f, 0.12f, 0.9f);
        _repairBarBgSr.sortingOrder = 10;

        GameObject barFill = new GameObject("RepairBarFill");
        barFill.transform.SetParent(barBg.transform, false);
        barFill.transform.localPosition = Vector3.zero;
        barFill.transform.localScale = new Vector3(0f, 0.72f, 1f);
        _repairBarFillSr = barFill.AddComponent<SpriteRenderer>();
        _repairBarFillSr.sprite = _rectSprite;
        _repairBarFillSr.color = new Color(0.20f, 1f, 0.65f, 1f);
        _repairBarFillSr.sortingOrder = 11;

        SetRepairBarVisible(false);
    }

    private void BuildUI()
    {
        if (GameCore.Instance == null) return;

        _canvas = GameCore.Instance.CreateCanvas("Canvas_ModAlienTracker", 90);

        _hudPanel = new GameObject("TrackerHudPanel");
        _hudPanel.transform.SetParent(_canvas.transform, false);
        RectTransform panelRt = _hudPanel.AddComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 1f);
        panelRt.anchorMax = new Vector2(0f, 1f);
        panelRt.pivot = new Vector2(0f, 1f);
        panelRt.anchoredPosition = new Vector2(24f, -24f);
        panelRt.sizeDelta = new Vector2(400f, 155f);

        Image bg = _hudPanel.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.06f, 0.09f, 0.78f);

        _trackerStatusText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "MOTION TRACKER : ONLINE",
            18,
            TextAnchor.MiddleLeft,
            new Color(0f, 1f, 0.53f, 1f)
        );
        SetRect(_trackerStatusText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(200f, -22f), new Vector2(368f, 28f));

        _nearestDistText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "최근접 생체 신호: 탐색 중...",
            20,
            TextAnchor.MiddleLeft,
            new Color(0.88f, 0.96f, 1f, 1f)
        );
        SetRect(_nearestDistText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(200f, -54f), new Vector2(368f, 30f));

        _flareStatusText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "[SPACE] EMP 플레어: 준비 완료",
            18,
            TextAnchor.MiddleLeft,
            new Color(0.35f, 0.88f, 1f, 1f)
        );
        SetRect(_flareStatusText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(200f, -86f), new Vector2(368f, 28f));

        _promptText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "",
            18,
            TextAnchor.MiddleLeft,
            new Color(1f, 0.88f, 0.25f, 1f)
        );
        SetRect(_promptText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(200f, -122f), new Vector2(368f, 32f));
    }

    private void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
    }

    private void SetHudVisible(bool visible)
    {
        if (_hudPanel != null)
        {
            _hudPanel.SetActive(visible);
        }
    }

    private void SetRepairBarVisible(bool visible)
    {
        if (_repairBarBgSr != null) _repairBarBgSr.enabled = visible;
        if (_repairBarFillSr != null) _repairBarFillSr.enabled = visible;
    }

    private void Update()
    {
        if (GameCore.Instance == null || GameCore.Instance.State != GameState.Play) return;

        float dt = GameCore.Instance.Dt;
        if (dt <= 0f) return;

        if (_playerTf == null)
        {
            CacheStageEntities();
            if (_playerTf == null) return;
            CreateWorldTrackerVisuals();
        }

        HandleMovementAndAim(dt);
        HandleGeneratorAndExit(dt);
        HandleFlareAndScanner(dt);
        UpdateTrackerVisualsAndHud(dt);
    }

    private void HandleMovementAndAim(float dt)
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        Vector2 moveInput = Vector2.zero;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
        }

        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }

        if (_playerRb != null)
        {
            // Keep tactical dash velocity from ModAlienTactics if currently higher than normal walk speed
            if (_playerRb.linearVelocity.magnitude <= PlayerMoveSpeed * 1.15f)
            {
                _playerRb.linearVelocity = moveInput * PlayerMoveSpeed;
            }
        }

        // Aim towards mouse cursor
        Camera cam = Camera.main;
        if (cam != null && mouse != null)
        {
            Vector2 screenPos = mouse.position.ReadValue();
            Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            Vector2 aimDir = (Vector2)worldPos - (Vector2)_playerTf.position;
            if (aimDir.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg - 90f;
                _playerTf.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    private void HandleGeneratorAndExit(float dt)
    {
        Vector2 playerPos = _playerTf.position;
        Keyboard kb = Keyboard.current;
        bool holdE = kb != null && kb.eKey.isPressed;

        // 1. Check Exit Escape
        if (GameData.IsExitOpen && _exitTf != null)
        {
            float distToExit = Vector2.Distance(playerPos, _exitTf.position);
            if (distToExit <= ExitRadius)
            {
                if (_playerRb != null) _playerRb.linearVelocity = Vector2.zero;
                EventBus.Publish(new EvtGameOver
                {
                    isVictory = true,
                    reason = "에어록 격벽 폐쇄 및 심해 정거장 탈출 성공!"
                });
                return;
            }
        }

        // 2. Find Nearest Unfixed Generator
        Transform nearestGen = null;
        float nearestGenDist = float.MaxValue;

        for (int i = 0; i < _generators.Count; i++)
        {
            Transform gen = _generators[i];
            if (gen == null || _fixedGenerators.Contains(gen)) continue;

            float d = Vector2.Distance(playerPos, gen.position);
            if (d < nearestGenDist)
            {
                nearestGenDist = d;
                nearestGen = gen;
            }
        }

        if (nearestGen != null && nearestGenDist <= RepairRadius)
        {
            if (holdE)
            {
                if (_repairTarget != nearestGen)
                {
                    _repairTarget = nearestGen;
                    _currentRepairProgress = 0f;
                }

                _currentRepairProgress += dt;
                float ratio = Mathf.Clamp01(_currentRepairProgress / RepairDuration);

                SetRepairBarVisible(true);
                if (_repairBarFillSr != null)
                {
                    _repairBarFillSr.transform.localScale = new Vector3(0.94f * ratio, 0.72f, 1f);
                }

                if (_promptText != null)
                {
                    _promptText.text = $"발전기 수리 중... {(ratio * 100f):F0}%";
                }

                if (_currentRepairProgress >= RepairDuration)
                {
                    CompleteGeneratorRepair(nearestGen);
                }
            }
            else
            {
                _currentRepairProgress = Mathf.Max(0f, _currentRepairProgress - dt * 0.5f);
                SetRepairBarVisible(_currentRepairProgress > 0.01f);
                if (_promptText != null)
                {
                    _promptText.text = "[E] 키를 길게 눌러 발전기 수리";
                }
            }
        }
        else
        {
            _repairTarget = null;
            _currentRepairProgress = 0f;
            SetRepairBarVisible(false);

            if (_promptText != null)
            {
                if (GameData.IsExitOpen)
                {
                    _promptText.text = "북쪽 녹색 에어록 탈출구로 이동하세요!";
                }
                else
                {
                    _promptText.text = $"남은 발전기: {GameData.TotalGenerators - GameData.GeneratorsFixed}기";
                }
            }
        }
    }

    private void CompleteGeneratorRepair(Transform gen)
    {
        _fixedGenerators.Add(gen);
        _repairTarget = null;
        _currentRepairProgress = 0f;
        SetRepairBarVisible(false);

        // Turn generator visual to cyan-green fixed color
        SpriteRenderer sr = gen.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = new Color(0.15f, 0.95f, 0.75f, 1f);
        }

        GameData.GeneratorsFixed = _fixedGenerators.Count;
        if (GameData.GeneratorsFixed >= GameData.TotalGenerators)
        {
            GameData.IsExitOpen = true;
        }

        // Emit scanner pulse feedback upon generator power surge
        EventBus.Publish(new EvtScannerPulse
        {
            pos = gen.position,
            radius = 12f
        });
    }

    private void HandleFlareAndScanner(float dt)
    {
        if (_flareCooldown > 0f)
        {
            _flareCooldown = Mathf.Max(0f, _flareCooldown - dt);
        }

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame && _flareCooldown <= 0f)
        {
            _flareCooldown = FlareCooldownMax;
            EventBus.Publish(new EvtFlarePulse
            {
                pos = _playerTf.position,
                radius = FlareRadius
            });
        }

        _scannerTimer += dt;
        if (_scannerTimer >= ScannerSweepInterval)
        {
            _scannerTimer = 0f;
            EventBus.Publish(new EvtScannerPulse
            {
                pos = _playerTf.position,
                radius = 10f
            });
        }
    }

    private void UpdateTrackerVisualsAndHud(float dt)
    {
        Vector2 playerPos = _playerTf.position;
        Transform nearestAlien = null;
        float nearestDist = float.MaxValue;

        for (int i = 0; i < _aliens.Count; i++)
        {
            Transform a = _aliens[i];
            if (a == null || !a.gameObject.activeInHierarchy) continue;

            float d = Vector2.Distance(playerPos, a.position);
            if (d < nearestDist)
            {
                nearestDist = d;
                nearestAlien = a;
            }
        }

        // Compute Danger Color (#00ff88 -> #ffaa00 -> #ff1e42)
        Color safeCol = new Color(0f, 1f, 0.533f, 1f);
        Color warnCol = new Color(1f, 0.667f, 0f, 1f);
        Color dangerCol = new Color(1f, 0.118f, 0.259f, 1f);

        float t = nearestAlien != null
            ? Mathf.Clamp01(Mathf.InverseLerp(ScannerRangeMax, ScannerRangeMin, nearestDist))
            : 0f;

        Color trackerColor = t < 0.5f
            ? Color.Lerp(safeCol, warnCol, t * 2f)
            : Color.Lerp(warnCol, dangerCol, (t - 0.5f) * 2f);

        // Animate Expanding World Wave Ring
        if (_pulseRingSr != null)
        {
            float pulseSpeed = Mathf.Lerp(0.85f, 2.4f, t);
            _pulseAnimTimer = (_pulseAnimTimer + dt * pulseSpeed) % 1f;
            float ringScale = Mathf.Lerp(1.2f, 9.5f, _pulseAnimTimer);
            _pulseRingSr.transform.localScale = new Vector3(ringScale, ringScale, 1f);
            _pulseRingSr.color = new Color(trackerColor.r, trackerColor.g, trackerColor.b, (1f - _pulseAnimTimer) * 0.28f);
        }

        // Update Direction Pointer around Player
        if (_dirArcSr != null)
        {
            if (nearestAlien != null && nearestDist <= ScannerRangeMax * 1.3f)
            {
                _dirArcSr.enabled = true;
                Vector2 dir = ((Vector2)nearestAlien.position - playerPos).normalized;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                _dirArcSr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                _dirArcSr.transform.position = (Vector3)(playerPos + dir * 1.45f);
                _dirArcSr.color = trackerColor;
            }
            else
            {
                _dirArcSr.enabled = false;
            }
        }

        // Keep Repair Bar upright regardless of player rotation
        if (_repairBarBgSr != null)
        {
            _repairBarBgSr.transform.rotation = Quaternion.identity;
            _repairBarBgSr.transform.position = _playerTf.position + new Vector3(0f, 1.35f, 0f);
        }

        // Update Top-Left HUD Text
        if (_trackerStatusText != null)
        {
            _trackerStatusText.color = trackerColor;
            _trackerStatusText.text = t >= 0.7f
                ? "MOTION TRACKER : DANGER!!"
                : (t >= 0.35f ? "MOTION TRACKER : WARNING" : "MOTION TRACKER : CLEAR");
        }

        if (_nearestDistText != null)
        {
            if (nearestAlien != null)
            {
                _nearestDistText.text = $"최근접 생체 신호: {(nearestDist * 2.5f):F1}m";
                _nearestDistText.color = trackerColor;
            }
            else
            {
                _nearestDistText.text = "최근접 생체 신호: 없음";
                _nearestDistText.color = safeCol;
            }
        }

        if (_flareStatusText != null)
        {
            if (_flareCooldown > 0f)
            {
                _flareStatusText.text = $"[SPACE] EMP 플레어: 재충전 {_flareCooldown:F1}s";
                _flareStatusText.color = new Color(0.60f, 0.70f, 0.80f, 1f);
            }
            else
            {
                _flareStatusText.text = "[SPACE] EMP 플레어: 준비 완료";
                _flareStatusText.color = new Color(0.35f, 0.88f, 1f, 1f);
            }
        }
    }
}
