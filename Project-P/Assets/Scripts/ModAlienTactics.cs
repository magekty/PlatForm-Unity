using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ModAlienTactics : MonoBehaviour
{
    private class VentNode
    {
        public GameObject Go;
        public Vector2 Pos;
    }

    private class SupplyPod
    {
        public GameObject Go;
        public Vector2 Pos;
        public bool Collected;
    }

    private class AcousticDecoy
    {
        public GameObject Go;
        public Vector2 StartPos;
        public Vector2 EndPos;
        public float FlightT;
        public float FlightDuration;
        public float MaxHeight;
        public bool Landed;
        public float PulseTimer;
        public float LifeRemaining;
    }

    private const float DashCooldownMax = 2.5f;
    private const float DashDuration = 0.22f;
    private const float DashPeakSpeed = 19.5f;

    private const float DecoyCooldownMax = 8.0f;
    private const float VentCooldownMax = 7.0f;
    private const float VentInteractRadius = 2.2f;
    private const float PodCollectRadius = 1.9f;

    private Transform _playerTf;
    private Rigidbody2D _playerRb;

    private readonly List<VentNode> _vents = new List<VentNode>();
    private readonly List<SupplyPod> _pods = new List<SupplyPod>();
    private readonly List<AcousticDecoy> _decoys = new List<AcousticDecoy>();

    private float _dashCooldown;
    private float _dashTimer;
    private Vector2 _dashDir;

    private float _decoyCooldown;
    private float _ventCooldown;

    // Shuffle-bag + 3-pull Pity System for Special Weapons (1, 2, 3)
    private readonly List<int> _weaponBag = new List<int>();
    private int _pullsWithoutRare;

    // Bottom-Left Tactical HUD
    private Canvas _canvas;
    private GameObject _hudPanel;
    private Text _dashText;
    private Text _decoyText;
    private Text _ventText;
    private Text _podPityText;

    private Sprite _rectSprite;
    private Sprite _circleSprite;

    private void OnEnable()
    {
        EventBus.Subscribe<EvtStartStage>(OnStartStage);
        EventBus.Subscribe<EvtStageReady>(OnStageReady);
        EventBus.Subscribe<EvtGameOver>(OnGameOver);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<EvtStartStage>(OnStartStage);
        EventBus.Unsubscribe<EvtStageReady>(OnStageReady);
        EventBus.Unsubscribe<EvtGameOver>(OnGameOver);
    }

    private void Start()
    {
        BuildUI();
        SetHudVisible(false);
    }

    private void OnStartStage(EvtStartStage evt)
    {
        ClearTacticalEntities();
        _playerTf = null;
        _playerRb = null;

        _dashCooldown = 0f;
        _dashTimer = 0f;
        _decoyCooldown = 0f;
        _ventCooldown = 0f;
        _pullsWithoutRare = 0;
        RefillShuffleBag();

        SetHudVisible(true);
    }

    private void OnStageReady(EvtStageReady evt)
    {
        CachePlayer();
        SpawnTacticalNodes();
        SetHudVisible(true);
    }

    private void OnGameOver(EvtGameOver evt)
    {
        ClearTacticalEntities();
        SetHudVisible(false);
    }

    private void CachePlayer()
    {
        GameObject p = GameObject.Find("alien_player");
        if (p != null)
        {
            _playerTf = p.transform;
            _playerRb = p.GetComponent<Rigidbody2D>();
        }
    }

    private void RefillShuffleBag()
    {
        _weaponBag.Clear();
        _weaponBag.Add(1); // BEZIER_MISSILE
        _weaponBag.Add(2); // CROSS_ARC
        _weaponBag.Add(3); // CLUSTER_3D

        for (int i = _weaponBag.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = _weaponBag[i];
            _weaponBag[i] = _weaponBag[j];
            _weaponBag[j] = tmp;
        }
    }

    private void SpawnTacticalNodes()
    {
        if (GameCore.Instance == null) return;
        if (_rectSprite == null) _rectSprite = GameCore.Instance.CreateRectSprite(32, 32, Color.white);
        if (_circleSprite == null) _circleSprite = GameCore.Instance.CreateCircleSprite(32, Color.white);

        ClearTacticalEntities();

        // 4 Tactical Vents placed safely away from generators (>= 7.5 units)
        Vector2[] ventCoords = new Vector2[]
        {
            new Vector2(-20f, 0f),
            new Vector2(20f, 0f),
            new Vector2(-6.5f, 14.5f),
            new Vector2(13.5f, -14.5f)
        };

        for (int i = 0; i < ventCoords.Length; i++)
        {
            GameObject go = new GameObject($"alien_vent_0{i + 1}");
            go.transform.position = new Vector3(ventCoords[i].x, ventCoords[i].y, 0f);
            go.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _rectSprite;
            sr.color = new Color(0.16f, 0.42f, 0.56f, 0.92f);
            sr.sortingOrder = 2;

            GameObject inner = new GameObject("VentGrate");
            inner.transform.SetParent(go.transform, false);
            inner.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            SpriteRenderer inSr = inner.AddComponent<SpriteRenderer>();
            inSr.sprite = _rectSprite;
            inSr.color = new Color(0.05f, 0.12f, 0.18f, 1f);
            inSr.sortingOrder = 3;

            _vents.Add(new VentNode { Go = go, Pos = ventCoords[i] });
        }

        // 4 Ceiling Supply Pods across station corridors
        Vector2[] podCoords = new Vector2[]
        {
            new Vector2(-14f, -3f),
            new Vector2(14f, 3f),
            new Vector2(0f, 0f),
            new Vector2(-6f, 6f)
        };

        for (int i = 0; i < podCoords.Length; i++)
        {
            GameObject go = new GameObject($"alien_pod_0{i + 1}");
            go.transform.position = new Vector3(podCoords[i].x, podCoords[i].y, 0f);
            go.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = new Color(0.95f, 0.78f, 0.16f, 1f);
            sr.sortingOrder = 4;

            GameObject core = new GameObject("PodCore");
            core.transform.SetParent(go.transform, false);
            core.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            SpriteRenderer coreSr = core.AddComponent<SpriteRenderer>();
            coreSr.sprite = _rectSprite;
            coreSr.color = new Color(1f, 0.98f, 0.80f, 1f);
            coreSr.sortingOrder = 5;

            _pods.Add(new SupplyPod { Go = go, Pos = podCoords[i], Collected = false });
        }
    }

    private void BuildUI()
    {
        if (GameCore.Instance == null) return;

        _canvas = GameCore.Instance.CreateCanvas("Canvas_ModAlienTactics", 91);

        _hudPanel = new GameObject("TacticsHudPanel");
        _hudPanel.transform.SetParent(_canvas.transform, false);
        RectTransform rt = _hudPanel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(24f, 24f);
        rt.sizeDelta = new Vector2(420f, 145f);

        Image bg = _hudPanel.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.06f, 0.09f, 0.78f);

        _dashText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "[SHIFT] 전술 회피 대시: 준비 완료",
            18,
            TextAnchor.MiddleLeft,
            new Color(0.25f, 0.95f, 0.75f, 1f)
        );
        SetRect(_dashText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -22f), new Vector2(388f, 26f));

        _decoyText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "[Q] 3D 음향 미끼 투척: 준비 완료",
            18,
            TextAnchor.MiddleLeft,
            new Color(0.35f, 0.88f, 1f, 1f)
        );
        SetRect(_decoyText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -52f), new Vector2(388f, 26f));

        _ventText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "[F] 대각선 환풍구 도약: 준비 완료",
            18,
            TextAnchor.MiddleLeft,
            new Color(0.55f, 0.85f, 1f, 1f)
        );
        SetRect(_ventText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -82f), new Vector2(388f, 26f));

        _podPityText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "보급 포드 천장 카운트: 0 / 3",
            17,
            TextAnchor.MiddleLeft,
            new Color(1f, 0.82f, 0.28f, 1f)
        );
        SetRect(_podPityText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -114f), new Vector2(388f, 26f));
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
        if (_hudPanel != null) _hudPanel.SetActive(visible);
    }

    private void Update()
    {
        if (GameCore.Instance == null || GameCore.Instance.State != GameState.Play) return;

        float dt = GameCore.Instance.Dt;
        if (dt <= 0f) return;

        if (_playerTf == null)
        {
            CachePlayer();
            if (_playerTf == null) return;
            SpawnTacticalNodes();
        }

        UpdateCooldowns(dt);
        HandleDash(dt);
        HandleDecoyThrow();
        HandleVentTeleport();
        UpdateDecoys(dt);
        CheckSupplyPodPickup();
        UpdateTacticsHud();
    }

    private void UpdateCooldowns(float dt)
    {
        if (_dashCooldown > 0f) _dashCooldown = Mathf.Max(0f, _dashCooldown - dt);
        if (_decoyCooldown > 0f) _decoyCooldown = Mathf.Max(0f, _decoyCooldown - dt);
        if (_ventCooldown > 0f) _ventCooldown = Mathf.Max(0f, _ventCooldown - dt);
    }

    private void HandleDash(float dt)
    {
        Keyboard kb = Keyboard.current;

        if (_dashTimer > 0f)
        {
            _dashTimer -= dt;
            float ratio = Mathf.Clamp01(_dashTimer / DashDuration);
            float easeOut = 1f - (1f - ratio) * (1f - ratio);
            if (_playerRb != null)
            {
                _playerRb.linearVelocity = _dashDir * Mathf.Lerp(6.4f, DashPeakSpeed, easeOut);
            }
            return;
        }

        if (kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame) && _dashCooldown <= 0f)
        {
            Vector2 inputDir = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) inputDir.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) inputDir.y -= 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) inputDir.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) inputDir.x += 1f;

            _dashDir = inputDir.sqrMagnitude > 0.01f ? inputDir.normalized : (Vector2)_playerTf.up;
            _dashTimer = DashDuration;
            _dashCooldown = DashCooldownMax;

            if (_playerRb != null)
            {
                _playerRb.linearVelocity = _dashDir * DashPeakSpeed;
            }
        }
    }

    private void HandleDecoyThrow()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.qKey.wasPressedThisFrame || _decoyCooldown > 0f) return;

        Vector2 startPos = _playerTf.position;
        Vector2 targetPos = startPos + (Vector2)_playerTf.up * 8.5f;

        Camera cam = Camera.main;
        Mouse mouse = Mouse.current;
        if (cam != null && mouse != null)
        {
            Vector2 screen = mouse.position.ReadValue();
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            Vector2 delta = (Vector2)world - startPos;
            float clampedDist = Mathf.Min(delta.magnitude, 12.5f);
            if (clampedDist > 0.5f)
            {
                targetPos = startPos + delta.normalized * clampedDist;
            }
        }

        // Clamp inside station interior
        targetPos.x = Mathf.Clamp(targetPos.x, -23.5f, 23.5f);
        targetPos.y = Mathf.Clamp(targetPos.y, -17.2f, 17.2f);

        if (_circleSprite == null) _circleSprite = GameCore.Instance.CreateCircleSprite(32, Color.white);

        GameObject go = new GameObject("alien_decoy_device");
        go.transform.position = startPos;
        go.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _circleSprite;
        sr.color = new Color(0.25f, 0.90f, 1f, 1f);
        sr.sortingOrder = 7;

        _decoys.Add(new AcousticDecoy
        {
            Go = go,
            StartPos = startPos,
            EndPos = targetPos,
            FlightT = 0f,
            FlightDuration = 0.55f,
            MaxHeight = 2.4f,
            Landed = false,
            PulseTimer = 0f,
            LifeRemaining = 6.5f
        });

        _decoyCooldown = DecoyCooldownMax;
    }

    private void UpdateDecoys(float dt)
    {
        for (int i = _decoys.Count - 1; i >= 0; i--)
        {
            AcousticDecoy d = _decoys[i];
            if (d.Go == null)
            {
                _decoys.RemoveAt(i);
                continue;
            }

            if (!d.Landed)
            {
                d.FlightT += dt / d.FlightDuration;
                float u = Mathf.Clamp01(d.FlightT);
                Vector2 ground = Vector2.Lerp(d.StartPos, d.EndPos, u);
                float zArc = 4f * d.MaxHeight * u * (1f - u);

                d.Go.transform.position = new Vector3(ground.x, ground.y + zArc * 0.5f, 0f);
                float s = 0.45f + zArc * 0.16f;
                d.Go.transform.localScale = new Vector3(s, s, 1f);

                if (u >= 1f)
                {
                    d.Landed = true;
                    d.Go.transform.position = new Vector3(d.EndPos.x, d.EndPos.y, 0f);
                    d.Go.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                    EmitDecoyNoise(d.EndPos);
                }
            }
            else
            {
                d.LifeRemaining -= dt;
                d.PulseTimer += dt;
                if (d.PulseTimer >= 1.2f)
                {
                    d.PulseTimer = 0f;
                    EmitDecoyNoise(d.EndPos);
                }

                if (d.LifeRemaining <= 0f)
                {
                    Destroy(d.Go);
                    _decoys.RemoveAt(i);
                }
            }
        }
    }

    private void EmitDecoyNoise(Vector2 pos)
    {
        EventBus.Publish(new EvtScannerPulse
        {
            pos = pos,
            radius = 18.0f
        });
    }

    private void HandleVentTeleport()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.fKey.wasPressedThisFrame || _ventCooldown > 0f || _vents.Count < 2) return;

        Vector2 playerPos = _playerTf.position;
        VentNode nearestVent = null;
        float nearestDist = float.MaxValue;

        for (int i = 0; i < _vents.Count; i++)
        {
            float d = Vector2.Distance(playerPos, _vents[i].Pos);
            if (d < nearestDist)
            {
                nearestDist = d;
                nearestVent = _vents[i];
            }
        }

        if (nearestVent == null || nearestDist > VentInteractRadius) return;

        // Find farthest diagonal vent
        VentNode destVent = null;
        float maxDist = -1f;
        for (int i = 0; i < _vents.Count; i++)
        {
            if (_vents[i] == nearestVent) continue;
            float d = Vector2.Distance(nearestVent.Pos, _vents[i].Pos);
            if (d > maxDist)
            {
                maxDist = d;
                destVent = _vents[i];
            }
        }

        if (destVent != null)
        {
            _ventCooldown = VentCooldownMax;
            if (_playerRb != null)
            {
                _playerRb.linearVelocity = Vector2.zero;
                _playerRb.position = destVent.Pos;
            }
            _playerTf.position = new Vector3(destVent.Pos.x, destVent.Pos.y, 0f);

            EventBus.Publish(new EvtScannerPulse
            {
                pos = destVent.Pos,
                radius = 7.5f
            });
        }
    }

    private void CheckSupplyPodPickup()
    {
        Vector2 playerPos = _playerTf.position;
        for (int i = 0; i < _pods.Count; i++)
        {
            SupplyPod pod = _pods[i];
            if (pod.Collected || pod.Go == null) continue;

            if (Vector2.Distance(playerPos, pod.Pos) <= PodCollectRadius)
            {
                pod.Collected = true;
                pod.Go.SetActive(false);
                GrantFairRandomWeapon();
            }
        }
    }

    private void GrantFairRandomWeapon()
    {
        if (_weaponBag.Count == 0)
        {
            RefillShuffleBag();
        }

        int drawnWeapon;
        if (_pullsWithoutRare >= 2)
        {
            // Pity guarantee on 3rd pull: force highest-tier Cluster (3) or Missile (1)
            drawnWeapon = _weaponBag.Contains(3) ? 3 : 1;
            _weaponBag.Remove(drawnWeapon);
            _pullsWithoutRare = 0;
        }
        else
        {
            drawnWeapon = _weaponBag[0];
            _weaponBag.RemoveAt(0);
            if (drawnWeapon == 3)
            {
                _pullsWithoutRare = 0;
            }
            else
            {
                _pullsWithoutRare++;
            }
        }

        GameData.ActiveWeaponIndex = drawnWeapon;

        // Visual scanner feedback upon pod open
        EventBus.Publish(new EvtScannerPulse
        {
            pos = _playerTf.position,
            radius = 9.0f
        });
    }

    private void UpdateTacticsHud()
    {
        if (_dashText != null)
        {
            if (_dashCooldown > 0f)
            {
                _dashText.text = $"[SHIFT] 전술 회피 대시: {_dashCooldown:F1}s";
                _dashText.color = new Color(0.55f, 0.65f, 0.75f, 1f);
            }
            else
            {
                _dashText.text = "[SHIFT] 전술 회피 대시: 준비 완료";
                _dashText.color = new Color(0.25f, 0.95f, 0.75f, 1f);
            }
        }

        if (_decoyText != null)
        {
            if (_decoyCooldown > 0f)
            {
                _decoyText.text = $"[Q] 3D 음향 미끼 투척: {_decoyCooldown:F1}s";
                _decoyText.color = new Color(0.55f, 0.65f, 0.75f, 1f);
            }
            else
            {
                _decoyText.text = "[Q] 3D 음향 미끼 투척: 준비 완료";
                _decoyText.color = new Color(0.35f, 0.88f, 1f, 1f);
            }
        }

        if (_ventText != null)
        {
            if (_ventCooldown > 0f)
            {
                _ventText.text = $"[F] 대각선 환풍구 도약: {_ventCooldown:F1}s";
                _ventText.color = new Color(0.55f, 0.65f, 0.75f, 1f);
            }
            else
            {
                _ventText.text = "[F] 대각선 환풍구 도약: 준비 완료";
                _ventText.color = new Color(0.55f, 0.85f, 1f, 1f);
            }
        }

        if (_podPityText != null)
        {
            int remainingPods = 0;
            for (int i = 0; i < _pods.Count; i++)
            {
                if (!_pods[i].Collected) remainingPods++;
            }
            _podPityText.text = $"잔여 보급 포드: {remainingPods}기  |  천장 누적: {_pullsWithoutRare} / 3";
        }
    }

    private void ClearTacticalEntities()
    {
        for (int i = 0; i < _vents.Count; i++) if (_vents[i].Go != null) Destroy(_vents[i].Go);
        _vents.Clear();

        for (int i = 0; i < _pods.Count; i++) if (_pods[i].Go != null) Destroy(_pods[i].Go);
        _pods.Clear();

        for (int i = 0; i < _decoys.Count; i++) if (_decoys[i].Go != null) Destroy(_decoys[i].Go);
        _decoys.Clear();
    }
}
