using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ModAlienWeapons : MonoBehaviour
{
    private class PulseBolt
    {
        public GameObject Go;
        public Vector2 Pos;
        public Vector2 Dir;
        public float Speed;
        public float Life;
        public float Damage;
    }

    private class BezierMissile
    {
        public GameObject Go;
        public Vector2 P0;
        public Vector2 P1;
        public Vector2 P2;
        public Vector2 P3;
        public Transform Target;
        public float T;
        public float Duration;
        public float Damage;
    }

    private class ClusterShell
    {
        public GameObject Go;
        public Vector2 StartPos;
        public Vector2 EndPos;
        public float T;
        public float Duration;
        public float MaxHeight;
        public float Damage;
    }

    private class EnergyArcSlash
    {
        public GameObject Root;
        public float Life;
        public float MaxLife;
    }

    private Transform _playerTf;
    private readonly List<Transform> _aliens = new List<Transform>();

    private readonly List<PulseBolt> _bolts = new List<PulseBolt>();
    private readonly List<BezierMissile> _missiles = new List<BezierMissile>();
    private readonly List<ClusterShell> _clusters = new List<ClusterShell>();
    private readonly List<EnergyArcSlash> _slashes = new List<EnergyArcSlash>();

    private float _fireCooldown;
    private int _specialAmmo;
    private int _lastWeaponIndex;

    // Lock-On Reticle
    private Transform _lockReticleTf;
    private SpriteRenderer _lockReticleSr;

    // Top-Right Weapon HUD
    private Canvas _canvas;
    private GameObject _hudPanel;
    private Text _weaponNameText;
    private Text _ammoText;
    private Text _hintText;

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
        ClearAllProjectiles();
        _playerTf = null;
        _aliens.Clear();
        _fireCooldown = 0f;
        _specialAmmo = 0;
        _lastWeaponIndex = 0;
        GameData.ActiveWeaponIndex = 0;
        SetHudVisible(true);
        UpdateWeaponHud();
    }

    private void OnStageReady(EvtStageReady evt)
    {
        CacheEntities();
        CreateLockReticle();
        SetHudVisible(true);
    }

    private void OnGameOver(EvtGameOver evt)
    {
        ClearAllProjectiles();
        if (_lockReticleTf != null)
        {
            Destroy(_lockReticleTf.gameObject);
            _lockReticleTf = null;
        }
        SetHudVisible(false);
    }

    private void CacheEntities()
    {
        _aliens.Clear();
        Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform tf = all[i];
            if (tf == null) continue;

            if (tf.gameObject.name == "alien_player")
            {
                _playerTf = tf;
            }
            else if (tf.gameObject.name.StartsWith("alien_monster_"))
            {
                _aliens.Add(tf);
            }
        }
    }

    private void CreateLockReticle()
    {
        if (GameCore.Instance == null) return;
        if (_rectSprite == null) _rectSprite = GameCore.Instance.CreateRectSprite(32, 32, Color.white);
        if (_circleSprite == null) _circleSprite = GameCore.Instance.CreateCircleSprite(32, Color.white);

        if (_lockReticleTf != null)
        {
            Destroy(_lockReticleTf.gameObject);
        }

        GameObject go = new GameObject("alien_proj_lock_reticle");
        _lockReticleTf = go.transform;
        _lockReticleTf.localScale = new Vector3(1.6f, 1.6f, 1f);

        _lockReticleSr = go.AddComponent<SpriteRenderer>();
        _lockReticleSr.sprite = _circleSprite;
        _lockReticleSr.color = new Color(1f, 0.25f, 0.35f, 0.45f);
        _lockReticleSr.sortingOrder = 12;
        go.SetActive(false);
    }

    private void BuildUI()
    {
        if (GameCore.Instance == null) return;

        _canvas = GameCore.Instance.CreateCanvas("Canvas_ModAlienWeapons", 92);

        _hudPanel = new GameObject("WeaponHudPanel");
        _hudPanel.transform.SetParent(_canvas.transform, false);
        RectTransform rt = _hudPanel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -24f);
        rt.sizeDelta = new Vector2(390f, 130f);

        Image bg = _hudPanel.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.06f, 0.09f, 0.78f);

        _weaponNameText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "무장: 펄스 블래스터",
            21,
            TextAnchor.MiddleRight,
            new Color(0.25f, 0.95f, 1f, 1f)
        );
        SetRect(_weaponNameText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-195f, -26f), new Vector2(358f, 32f));

        _ammoText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "탄약: ∞ (기본 제식)",
            19,
            TextAnchor.MiddleRight,
            new Color(0.88f, 0.96f, 1f, 1f)
        );
        SetRect(_ammoText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-195f, -60f), new Vector2(358f, 28f));

        _hintText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "[좌클릭] 사격   |   보급 포드로 특수무장 획득",
            16,
            TextAnchor.MiddleRight,
            new Color(0.65f, 0.78f, 0.88f, 1f)
        );
        SetRect(_hintText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-195f, -96f), new Vector2(358f, 26f));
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
            CacheEntities();
            if (_playerTf == null) return;
            CreateLockReticle();
        }

        SyncSpecialWeaponUnlock();
        UpdateLockOnReticle(dt);
        HandleWeaponFire(dt);
        UpdateProjectiles(dt);
        UpdateWeaponHud();
    }

    private void SyncSpecialWeaponUnlock()
    {
        int idx = GameData.ActiveWeaponIndex;
        if (idx != _lastWeaponIndex)
        {
            _lastWeaponIndex = idx;
            if (idx == 1) _specialAmmo = 5;      // BEZIER_MISSILE
            else if (idx == 2) _specialAmmo = 6; // CROSS_ARC
            else if (idx == 3) _specialAmmo = 5; // CLUSTER_3D
            else _specialAmmo = 0;
        }
    }

    private Vector2 GetMouseWorldPos()
    {
        Camera cam = Camera.main;
        Mouse mouse = Mouse.current;
        if (cam == null || mouse == null)
        {
            return (Vector2)_playerTf.position + (Vector2)_playerTf.up * 6f;
        }

        Vector2 screen = mouse.position.ReadValue();
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        return new Vector2(world.x, world.y);
    }

    private Transform FindSmartLockTarget(Vector2 cursorWorld)
    {
        Vector2 playerPos = _playerTf.position;
        Transform best = null;
        float bestCursorDist = 6.8f;

        for (int i = 0; i < _aliens.Count; i++)
        {
            Transform a = _aliens[i];
            if (a == null || !a.gameObject.activeInHierarchy) continue;

            float dCursor = Vector2.Distance(a.position, cursorWorld);
            float dPlayer = Vector2.Distance(a.position, playerPos);

            if (dCursor <= bestCursorDist && dPlayer <= 16.5f)
            {
                bestCursorDist = dCursor;
                best = a;
            }
        }

        if (best != null) return best;

        float bestPlayerDist = 15.0f;
        for (int i = 0; i < _aliens.Count; i++)
        {
            Transform a = _aliens[i];
            if (a == null || !a.gameObject.activeInHierarchy) continue;

            float dPlayer = Vector2.Distance(a.position, playerPos);
            if (dPlayer <= bestPlayerDist)
            {
                bestPlayerDist = dPlayer;
                best = a;
            }
        }

        return best;
    }

    private void UpdateLockOnReticle(float dt)
    {
        if (_lockReticleTf == null) return;

        if (GameData.ActiveWeaponIndex != 1)
        {
            _lockReticleTf.gameObject.SetActive(false);
            return;
        }

        Vector2 cursor = GetMouseWorldPos();
        Transform target = FindSmartLockTarget(cursor);
        if (target != null)
        {
            _lockReticleTf.gameObject.SetActive(true);
            _lockReticleTf.position = target.position;
            _lockReticleTf.Rotate(0f, 0f, 180f * dt);
        }
        else
        {
            _lockReticleTf.gameObject.SetActive(false);
        }
    }

    private void HandleWeaponFire(float dt)
    {
        if (_fireCooldown > 0f)
        {
            _fireCooldown = Mathf.Max(0f, _fireCooldown - dt);
        }

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.isPressed || _fireCooldown > 0f) return;

        Vector2 playerPos = _playerTf.position;
        Vector2 cursorPos = GetMouseWorldPos();
        Vector2 aimDir = (cursorPos - playerPos).sqrMagnitude > 0.001f
            ? (cursorPos - playerPos).normalized
            : (Vector2)_playerTf.up;

        int wIdx = GameData.ActiveWeaponIndex;

        if (wIdx == 1 && _specialAmmo > 0)
        {
            FireBezierMissiles(playerPos, cursorPos, aimDir);
            _fireCooldown = 0.65f;
            ConsumeSpecialAmmo();
        }
        else if (wIdx == 2 && _specialAmmo > 0)
        {
            FireCrossArcSlash(playerPos, aimDir);
            _fireCooldown = 0.50f;
            ConsumeSpecialAmmo();
        }
        else if (wIdx == 3 && _specialAmmo > 0)
        {
            FireCluster3D(playerPos, cursorPos);
            _fireCooldown = 0.60f;
            ConsumeSpecialAmmo();
        }
        else
        {
            FirePulseBlaster(playerPos, aimDir);
            _fireCooldown = 0.22f;
        }
    }

    private void ConsumeSpecialAmmo()
    {
        _specialAmmo--;
        if (_specialAmmo <= 0)
        {
            _specialAmmo = 0;
            GameData.ActiveWeaponIndex = 0;
            _lastWeaponIndex = 0;
        }
    }

    // Weapon 0: Default Pulse Blaster
    private void FirePulseBlaster(Vector2 origin, Vector2 dir)
    {
        if (_rectSprite == null) _rectSprite = GameCore.Instance.CreateRectSprite(32, 32, Color.white);

        GameObject go = new GameObject("alien_proj_pulse");
        go.transform.position = origin + dir * 0.7f;
        go.transform.localScale = new Vector3(0.18f, 0.55f, 1f);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _rectSprite;
        sr.color = new Color(0.20f, 0.95f, 1f, 1f);
        sr.sortingOrder = 8;

        _bolts.Add(new PulseBolt
        {
            Go = go,
            Pos = go.transform.position,
            Dir = dir,
            Speed = 24f,
            Life = 0.95f,
            Damage = 24f
        });
    }

    // Weapon 1: 6 Cubic-Bezier Homing Missiles
    private void FireBezierMissiles(Vector2 origin, Vector2 cursorPos, Vector2 aimDir)
    {
        if (_circleSprite == null) _circleSprite = GameCore.Instance.CreateCircleSprite(32, Color.white);

        Transform lockedTarget = FindSmartLockTarget(cursorPos);
        Vector2 endPoint = lockedTarget != null ? (Vector2)lockedTarget.position : cursorPos;
        Vector2 perp = new Vector2(-aimDir.y, aimDir.x);

        float[] spreads = new float[] { -4.2f, -2.6f, -1.1f, 1.1f, 2.6f, 4.2f };
        for (int i = 0; i < 6; i++)
        {
            float side = spreads[i];
            Vector2 p0 = origin + aimDir * 0.5f;
            Vector2 p1 = origin + aimDir * 2.5f + perp * (side * 1.45f);
            Vector2 p2 = Vector2.Lerp(origin, endPoint, 0.65f) + perp * (side * 0.85f);

            GameObject go = new GameObject("alien_proj_bezier");
            go.transform.position = p0;
            go.transform.localScale = new Vector3(0.28f, 0.28f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = new Color(1f, 0.45f, 0.15f, 1f);
            sr.sortingOrder = 9;

            _missiles.Add(new BezierMissile
            {
                Go = go,
                P0 = p0,
                P1 = p1,
                P2 = p2,
                P3 = endPoint,
                Target = lockedTarget,
                T = 0f,
                Duration = 0.55f + Mathf.Abs(side) * 0.03f,
                Damage = 28f
            });
        }
    }

    // Weapon 2: Vector Cross-Product Frontal Energy Arc (Heavy Hitstop)
    private void FireCrossArcSlash(Vector2 origin, Vector2 aimDir)
    {
        if (_rectSprite == null) _rectSprite = GameCore.Instance.CreateRectSprite(32, 32, Color.white);

        float arcRange = 4.6f;
        float arcHalfAngleDeg = 68f;
        float cosThreshold = Mathf.Cos(arcHalfAngleDeg * Mathf.Deg2Rad);

        // Visual Energy Arc Segments
        GameObject root = new GameObject("alien_proj_cross_arc");
        root.transform.position = origin;
        float baseAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;

        for (int s = -4; s <= 4; s++)
        {
            float segAngleDeg = baseAngle + s * 15f;
            float rad = segAngleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            GameObject seg = new GameObject("ArcSeg");
            seg.transform.SetParent(root.transform, false);
            seg.transform.localPosition = dir * (arcRange * 0.72f);
            seg.transform.localRotation = Quaternion.Euler(0f, 0f, segAngleDeg - 90f);
            seg.transform.localScale = new Vector3(1.15f, 0.35f, 1f);

            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = _rectSprite;
            sr.color = new Color(0.95f, 0.25f, 1f, 0.95f);
            sr.sortingOrder = 10;
        }

        _slashes.Add(new EnergyArcSlash
        {
            Root = root,
            Life = 0.18f,
            MaxLife = 0.18f
        });

        // 2D Cross-Product & Dot-Product Sector Check
        bool hitAny = false;
        for (int i = 0; i < _aliens.Count; i++)
        {
            Transform a = _aliens[i];
            if (a == null || !a.gameObject.activeInHierarchy) continue;

            Vector2 toEnemy = (Vector2)a.position - origin;
            float dist = toEnemy.magnitude;
            if (dist > arcRange || dist <= 0.001f) continue;

            Vector2 dirToEnemy = toEnemy / dist;
            float dot = Vector2.Dot(aimDir, dirToEnemy);
            float crossZ = aimDir.x * dirToEnemy.y - aimDir.y * dirToEnemy.x;

            if (dot >= cosThreshold && Mathf.Abs(crossZ) <= Mathf.Sin(arcHalfAngleDeg * Mathf.Deg2Rad))
            {
                hitAny = true;
                EventBus.Publish(new EvtWeaponImpact
                {
                    pos = a.position,
                    damage = 95f,
                    isHeavy = true
                });
            }
        }

        if (!hitAny)
        {
            EventBus.Publish(new EvtWeaponImpact
            {
                pos = origin + aimDir * 2.5f,
                damage = 0f,
                isHeavy = true
            });
        }
    }

    // Weapon 3: 4 Parabolic 3D-Arc Cluster Shells
    private void FireCluster3D(Vector2 origin, Vector2 cursorPos)
    {
        if (_circleSprite == null) _circleSprite = GameCore.Instance.CreateCircleSprite(32, Color.white);

        Vector2[] offsets = new Vector2[]
        {
            new Vector2(-1.4f, 1.1f),
            new Vector2(1.4f, 1.1f),
            new Vector2(-1.4f, -1.1f),
            new Vector2(1.4f, -1.1f)
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject go = new GameObject("alien_proj_cluster");
            go.transform.position = origin;
            go.transform.localScale = new Vector3(0.32f, 0.32f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = new Color(1f, 0.82f, 0.18f, 1f);
            sr.sortingOrder = 9;

            _clusters.Add(new ClusterShell
            {
                Go = go,
                StartPos = origin,
                EndPos = cursorPos + offsets[i],
                T = 0f,
                Duration = 0.55f + i * 0.05f,
                MaxHeight = 2.6f,
                Damage = 55f
            });
        }
    }

    private void UpdateProjectiles(float dt)
    {
        // 1. Pulse Bolts
        for (int i = _bolts.Count - 1; i >= 0; i--)
        {
            PulseBolt b = _bolts[i];
            if (b.Go == null)
            {
                _bolts.RemoveAt(i);
                continue;
            }

            b.Life -= dt;
            Vector2 nextPos = b.Pos + b.Dir * (b.Speed * dt);

            bool hit = false;
            RaycastHit2D[] hits = Physics2D.LinecastAll(b.Pos, nextPos);
            for (int h = 0; h < hits.Length; h++)
            {
                Collider2D col = hits[h].collider;
                if (col == null || col.isTrigger) continue;

                string n = col.gameObject.name;
                if (n.StartsWith("alien_wall"))
                {
                    EventBus.Publish(new EvtWeaponImpact { pos = hits[h].point, damage = 0f, isHeavy = false });
                    hit = true;
                    break;
                }
                if (n.StartsWith("alien_monster_"))
                {
                    EventBus.Publish(new EvtWeaponImpact { pos = hits[h].point, damage = b.Damage, isHeavy = false });
                    hit = true;
                    break;
                }
            }

            if (hit || b.Life <= 0f)
            {
                Destroy(b.Go);
                _bolts.RemoveAt(i);
            }
            else
            {
                b.Pos = nextPos;
                b.Go.transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
            }
        }

        // 2. Bezier Homing Missiles
        for (int i = _missiles.Count - 1; i >= 0; i--)
        {
            BezierMissile m = _missiles[i];
            if (m.Go == null)
            {
                _missiles.RemoveAt(i);
                continue;
            }

            if (m.Target != null && m.Target.gameObject.activeInHierarchy)
            {
                m.P3 = m.Target.position;
            }

            m.T += dt / m.Duration;
            float u = Mathf.Clamp01(m.T);
            float inv = 1f - u;

            Vector2 pos =
                (inv * inv * inv) * m.P0 +
                (3f * inv * inv * u) * m.P1 +
                (3f * inv * u * u) * m.P2 +
                (u * u * u) * m.P3;

            m.Go.transform.position = new Vector3(pos.x, pos.y, 0f);

            if (u >= 1f)
            {
                EventBus.Publish(new EvtWeaponImpact { pos = pos, damage = m.Damage, isHeavy = false });
                Destroy(m.Go);
                _missiles.RemoveAt(i);
            }
        }

        // 3. Parabolic 3D Cluster Shells
        for (int i = _clusters.Count - 1; i >= 0; i--)
        {
            ClusterShell c = _clusters[i];
            if (c.Go == null)
            {
                _clusters.RemoveAt(i);
                continue;
            }

            c.T += dt / c.Duration;
            float u = Mathf.Clamp01(c.T);
            Vector2 groundPos = Vector2.Lerp(c.StartPos, c.EndPos, u);
            float zHeight = 4f * c.MaxHeight * u * (1f - u);

            c.Go.transform.position = new Vector3(groundPos.x, groundPos.y + zHeight * 0.55f, 0f);
            float scale = 0.32f + zHeight * 0.14f;
            c.Go.transform.localScale = new Vector3(scale, scale, 1f);

            if (u >= 1f)
            {
                EventBus.Publish(new EvtWeaponImpact { pos = c.EndPos, damage = c.Damage, isHeavy = true });
                Destroy(c.Go);
                _clusters.RemoveAt(i);
            }
        }

        // 4. Energy Arc Visual Decay
        for (int i = _slashes.Count - 1; i >= 0; i--)
        {
            EnergyArcSlash s = _slashes[i];
            if (s.Root == null)
            {
                _slashes.RemoveAt(i);
                continue;
            }

            s.Life -= dt;
            if (s.Life <= 0f)
            {
                Destroy(s.Root);
                _slashes.RemoveAt(i);
            }
            else
            {
                float alpha = Mathf.Clamp01(s.Life / s.MaxLife);
                SpriteRenderer[] renderers = s.Root.GetComponentsInChildren<SpriteRenderer>();
                for (int r = 0; r < renderers.Length; r++)
                {
                    Color col = renderers[r].color;
                    col.a = alpha;
                    renderers[r].color = col;
                }
            }
        }
    }

    private void UpdateWeaponHud()
    {
        if (_weaponNameText == null || _ammoText == null) return;

        int idx = GameData.ActiveWeaponIndex;
        if (idx == 1)
        {
            _weaponNameText.text = "무장: 6연장 베지어 유도 미사일";
            _weaponNameText.color = new Color(1f, 0.55f, 0.20f, 1f);
            _ammoText.text = $"특수 탄약: {_specialAmmo} 발 (자동 록온 활성)";
        }
        else if (idx == 2)
        {
            _weaponNameText.text = "무장: 외적 에너지 아크 절단기";
            _weaponNameText.color = new Color(0.95f, 0.35f, 1f, 1f);
            _ammoText.text = $"특수 탄약: {_specialAmmo} 회 (전방 136° 중량 타격)";
        }
        else if (idx == 3)
        {
            _weaponNameText.text = "무장: 3D 곡사 집속 폭격탄";
            _weaponNameText.color = new Color(1f, 0.85f, 0.22f, 1f);
            _ammoText.text = $"특수 탄약: {_specialAmmo} 발 (4연장 광역 폭격)";
        }
        else
        {
            _weaponNameText.text = "무장: 펄스 블래스터";
            _weaponNameText.color = new Color(0.25f, 0.95f, 1f, 1f);
            _ammoText.text = "탄약: ∞ (기본 제식)";
        }
    }

    private void ClearAllProjectiles()
    {
        for (int i = 0; i < _bolts.Count; i++) if (_bolts[i].Go != null) Destroy(_bolts[i].Go);
        _bolts.Clear();

        for (int i = 0; i < _missiles.Count; i++) if (_missiles[i].Go != null) Destroy(_missiles[i].Go);
        _missiles.Clear();

        for (int i = 0; i < _clusters.Count; i++) if (_clusters[i].Go != null) Destroy(_clusters[i].Go);
        _clusters.Clear();

        for (int i = 0; i < _slashes.Count; i++) if (_slashes[i].Root != null) Destroy(_slashes[i].Root);
        _slashes.Clear();
    }
}
