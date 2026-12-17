using System.Collections.Generic;
using UnityEngine;

public class ModAlienStation : MonoBehaviour
{
    public class AlienEntity
    {
        public GameObject Root;
        public Rigidbody2D Rb;
        public SpriteRenderer BodySr;
        public SpriteRenderer AlertRingSr;
        public SpriteRenderer AlertDotSr;

        public int State; // 0: Patrol, 1: AlertWindup, 2: Chase, 3: Stunned
        public float StateTimer;
        public Vector2 TargetPos;
        public Vector2[] Waypoints;
        public int WaypointIndex;
        public float Hp;
        public float MaxHp;
        public float RespawnTimer;
        public Vector2 SpawnPos;
    }

    private const float MapHalfW = 25f;
    private const float MapHalfH = 18.75f;

    private Transform _stationRoot;
    private Transform _playerTf;
    private SpriteRenderer _exitSr;
    private bool _lastExitOpenState;

    private readonly List<AlienEntity> _aliens = new List<AlienEntity>();
    private readonly List<Vector2> _genPositions = new List<Vector2>();

    private Sprite _rectSprite;
    private Sprite _circleSprite;

    private void OnEnable()
    {
        EventBus.Subscribe<EvtStartStage>(OnStartStage);
        EventBus.Subscribe<EvtFlarePulse>(OnFlarePulse);
        EventBus.Subscribe<EvtWeaponImpact>(OnWeaponImpact);
        EventBus.Subscribe<EvtScannerPulse>(OnScannerPulse);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<EvtStartStage>(OnStartStage);
        EventBus.Unsubscribe<EvtFlarePulse>(OnFlarePulse);
        EventBus.Unsubscribe<EvtWeaponImpact>(OnWeaponImpact);
        EventBus.Unsubscribe<EvtScannerPulse>(OnScannerPulse);
    }

    private void OnStartStage(EvtStartStage evt)
    {
        BuildStation();
    }

    private void BuildStation()
    {
        if (GameCore.Instance == null) return;

        if (_stationRoot != null)
        {
            Destroy(_stationRoot.gameObject);
            _stationRoot = null;
        }
        _aliens.Clear();
        _genPositions.Clear();
        _lastExitOpenState = false;

        if (_rectSprite == null)
        {
            _rectSprite = GameCore.Instance.CreateRectSprite(32, 32, Color.white);
        }
        if (_circleSprite == null)
        {
            _circleSprite = GameCore.Instance.CreateCircleSprite(32, Color.white);
        }

        GameObject rootObj = new GameObject("alien_station_root");
        _stationRoot = rootObj.transform;

        // 1. Floor & Grid
        CreateRectVisual(_stationRoot, "FloorBase", Vector2.zero, new Vector2(MapHalfW * 2f, MapHalfH * 2f), new Color(0.05f, 0.08f, 0.11f, 1f), -10);

        for (float x = -24f; x <= 24f; x += 4f)
        {
            CreateRectVisual(_stationRoot, "GridV", new Vector2(x, 0f), new Vector2(0.06f, MapHalfH * 2f), new Color(0.09f, 0.14f, 0.19f, 0.6f), -9);
        }
        for (float y = -18f; y <= 18f; y += 4f)
        {
            CreateRectVisual(_stationRoot, "GridH", new Vector2(0f, y), new Vector2(MapHalfW * 2f, 0.06f), new Color(0.09f, 0.14f, 0.19f, 0.6f), -9);
        }

        // 2. Outer Walls
        CreateWall("alien_wall_top", new Vector2(0f, MapHalfH + 0.5f), new Vector2(MapHalfW * 2f + 2f, 1f));
        CreateWall("alien_wall_bottom", new Vector2(0f, -MapHalfH - 0.5f), new Vector2(MapHalfW * 2f + 2f, 1f));
        CreateWall("alien_wall_left", new Vector2(-MapHalfW - 0.5f, 0f), new Vector2(1f, MapHalfH * 2f + 2f));
        CreateWall("alien_wall_right", new Vector2(MapHalfW + 0.5f, 0f), new Vector2(1f, MapHalfH * 2f + 2f));

        // 3. Interior Bulkheads (Tactical Maze Layout)
        CreateWall("alien_wall_b1", new Vector2(-13f, 8f), new Vector2(8f, 1.2f));
        CreateWall("alien_wall_b2", new Vector2(-9f, 4.5f), new Vector2(1.2f, 6f));
        CreateWall("alien_wall_b3", new Vector2(13f, 8f), new Vector2(8f, 1.2f));
        CreateWall("alien_wall_b4", new Vector2(9f, 4.5f), new Vector2(1.2f, 6f));

        CreateWall("alien_wall_b5", new Vector2(-13f, -8f), new Vector2(8f, 1.2f));
        CreateWall("alien_wall_b6", new Vector2(-9f, -4.5f), new Vector2(1.2f, 6f));
        CreateWall("alien_wall_b7", new Vector2(13f, -8f), new Vector2(8f, 1.2f));
        CreateWall("alien_wall_b8", new Vector2(9f, -4.5f), new Vector2(1.2f, 6f));

        CreateWall("alien_wall_center_l", new Vector2(-3.2f, 0f), new Vector2(1.2f, 6.5f));
        CreateWall("alien_wall_center_r", new Vector2(3.2f, 0f), new Vector2(1.2f, 6.5f));
        CreateWall("alien_wall_north_bar", new Vector2(0f, 11.5f), new Vector2(7f, 1.2f));
        CreateWall("alien_wall_south_bar", new Vector2(0f, -11.5f), new Vector2(7f, 1.2f));

        // 4. 3 Bulkhead Generators
        SpawnGenerator("alien_gen_01", new Vector2(-19f, 13f));
        SpawnGenerator("alien_gen_02", new Vector2(19f, 13f));
        SpawnGenerator("alien_gen_03", new Vector2(0f, -14.5f));

        // 5. Airlock Exit (North Center)
        SpawnExit(new Vector2(0f, 16.5f));

        // 6. Player Entity (South-West Safe Bay)
        SpawnPlayer(new Vector2(-18f, -13.5f));

        // 7. 2 Stalker Aliens
        SpawnAlien(
            "alien_monster_01",
            new Vector2(18f, -13f),
            new Vector2[]
            {
                new Vector2(18f, -13f),
                new Vector2(18f, 2f),
                new Vector2(0f, 5f),
                new Vector2(-5f, -5f)
            }
        );

        SpawnAlien(
            "alien_monster_02",
            new Vector2(0f, 13.5f),
            new Vector2[]
            {
                new Vector2(0f, 13.5f),
                new Vector2(-15f, 11f),
                new Vector2(-15f, -1f),
                new Vector2(6f, 0f)
            }
        );

        EventBus.Publish(new EvtStageReady());
    }

    private void CreateRectVisual(Transform parent, string objName, Vector2 pos, Vector2 size, Color color, int sortingOrder)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _rectSprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
    }

    private void CreateWall(string objName, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(objName);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _rectSprite;
        sr.color = new Color(0.18f, 0.25f, 0.32f, 1f);
        sr.sortingOrder = 2;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
    }

    private void SpawnGenerator(string objName, Vector2 pos)
    {
        _genPositions.Add(pos);

        GameObject go = new GameObject(objName);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);

        SpriteRenderer baseSr = go.AddComponent<SpriteRenderer>();
        baseSr.sprite = _rectSprite;
        baseSr.color = new Color(0.95f, 0.55f, 0.12f, 1f);
        baseSr.sortingOrder = 3;
        go.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
        col.isTrigger = true;

        GameObject coreGlow = new GameObject("CoreGlow");
        coreGlow.transform.SetParent(go.transform, false);
        coreGlow.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
        SpriteRenderer glowSr = coreGlow.AddComponent<SpriteRenderer>();
        glowSr.sprite = _circleSprite;
        glowSr.color = new Color(1f, 0.85f, 0.25f, 0.95f);
        glowSr.sortingOrder = 4;
    }

    private void SpawnExit(Vector2 pos)
    {
        GameObject go = new GameObject("alien_exit_airlock");
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(3.2f, 1.4f, 1f);

        _exitSr = go.AddComponent<SpriteRenderer>();
        _exitSr.sprite = _rectSprite;
        _exitSr.color = new Color(0.55f, 0.15f, 0.18f, 1f);
        _exitSr.sortingOrder = 3;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
        col.isTrigger = true;
    }

    private void SpawnPlayer(Vector2 pos)
    {
        GameObject go = new GameObject("alien_player");
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        _playerTf = go.transform;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _circleSprite;
        sr.color = new Color(0.18f, 0.92f, 0.85f, 1f);
        sr.sortingOrder = 6;
        go.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.85f;

        // Flashlight Cone Visual
        GameObject cone = new GameObject("FlashlightCone");
        cone.transform.SetParent(go.transform, false);
        cone.transform.localPosition = new Vector3(0f, 3.2f, 0f);
        cone.transform.localScale = new Vector3(3.8f, 6.2f, 1f);

        SpriteRenderer coneSr = cone.AddComponent<SpriteRenderer>();
        coneSr.sprite = _circleSprite;
        coneSr.color = new Color(0.75f, 0.96f, 1f, 0.11f);
        coneSr.sortingOrder = 1;
    }

    private void SpawnAlien(string objName, Vector2 pos, Vector2[] waypoints)
    {
        GameObject go = new GameObject(objName);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

        SpriteRenderer bodySr = go.AddComponent<SpriteRenderer>();
        bodySr.sprite = _circleSprite;
        bodySr.color = new Color(0.95f, 0.14f, 0.28f, 1f);
        bodySr.sortingOrder = 7;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.85f;

        // Alert Windup Wave Ring
        GameObject ringObj = new GameObject("AlertRing");
        ringObj.transform.SetParent(go.transform, false);
        ringObj.transform.localScale = Vector3.one * 0.5f;
        SpriteRenderer ringSr = ringObj.AddComponent<SpriteRenderer>();
        ringSr.sprite = _circleSprite;
        ringSr.color = new Color(1f, 0.18f, 0.28f, 0f);
        ringSr.sortingOrder = 5;

        // Alert Indicator Dot (!)
        GameObject dotObj = new GameObject("AlertIndicator");
        dotObj.transform.SetParent(go.transform, false);
        dotObj.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        dotObj.transform.localScale = new Vector3(0.35f, 0.75f, 1f);
        SpriteRenderer dotSr = dotObj.AddComponent<SpriteRenderer>();
        dotSr.sprite = _rectSprite;
        dotSr.color = new Color(1f, 0.85f, 0.15f, 0f);
        dotSr.sortingOrder = 8;

        AlienEntity alien = new AlienEntity
        {
            Root = go,
            Rb = rb,
            BodySr = bodySr,
            AlertRingSr = ringSr,
            AlertDotSr = dotSr,
            State = 0,
            StateTimer = 0f,
            Waypoints = waypoints,
            WaypointIndex = 0,
            TargetPos = waypoints[0],
            Hp = 100f,
            MaxHp = 100f,
            RespawnTimer = 0f,
            SpawnPos = pos
        };

        _aliens.Add(alien);
    }

    private void Update()
    {
        if (GameCore.Instance == null || GameCore.Instance.State != GameState.Play) return;

        float dt = GameCore.Instance.Dt;
        if (dt <= 0f) return;

        UpdateExitVisual();
        UpdateCameraFollow(dt);
        UpdateAliens(dt);
    }

    private void UpdateExitVisual()
    {
        if (_exitSr == null) return;
        if (GameData.IsExitOpen != _lastExitOpenState)
        {
            _lastExitOpenState = GameData.IsExitOpen;
            _exitSr.color = GameData.IsExitOpen
                ? new Color(0.15f, 0.98f, 0.48f, 1f)
                : new Color(0.55f, 0.15f, 0.18f, 1f);
        }
    }

    private void UpdateCameraFollow(float dt)
    {
        if (_playerTf == null)
        {
            GameObject p = GameObject.Find("alien_player");
            if (p != null) _playerTf = p.transform;
            return;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 target = new Vector3(
            Mathf.Clamp(_playerTf.position.x, -MapHalfW + 10f, MapHalfW - 10f),
            Mathf.Clamp(_playerTf.position.y, -MapHalfH + 6f, MapHalfH - 6f),
            -10f
        );
        cam.transform.position = Vector3.Lerp(cam.transform.position, target, 1f - Mathf.Exp(-10f * dt));
    }

    private void UpdateAliens(float dt)
    {
        float minPlayerDist = 999f;
        Vector2 playerPos = _playerTf != null ? (Vector2)_playerTf.position : new Vector2(999f, 999f);

        for (int i = 0; i < _aliens.Count; i++)
        {
            AlienEntity a = _aliens[i];
            if (a.Root == null) continue;

            if (a.RespawnTimer > 0f)
            {
                a.RespawnTimer -= dt;
                a.Rb.linearVelocity = Vector2.zero;
                if (a.RespawnTimer <= 0f)
                {
                    a.Root.SetActive(true);
                    a.Root.transform.position = new Vector3(a.SpawnPos.x, a.SpawnPos.y, 0f);
                    a.Hp = a.MaxHp;
                    a.State = 0;
                }
                continue;
            }

            Vector2 pos = a.Rb.position;
            float distToPlayer = Vector2.Distance(pos, playerPos);
            if (distToPlayer < minPlayerDist)
            {
                minPlayerDist = distToPlayer;
            }

            // Catch Check
            if (a.State != 3 && distToPlayer <= 0.95f)
            {
                a.Rb.linearVelocity = Vector2.zero;
                EventBus.Publish(new EvtGameOver
                {
                    isVictory = false,
                    reason = "에일리언에게 포획되었습니다."
                });
                return;
            }

            bool canSeePlayer = distToPlayer <= 8.8f && HasLineOfSight(pos, playerPos);

            switch (a.State)
            {
                case 0: // PATROL
                    a.BodySr.color = new Color(0.95f, 0.14f, 0.28f, 1f);
                    a.AlertRingSr.color = new Color(1f, 0.18f, 0.28f, 0f);
                    a.AlertDotSr.color = new Color(1f, 0.85f, 0.15f, 0f);

                    if (canSeePlayer)
                    {
                        a.State = 1;
                        a.StateTimer = 0.8f;
                        a.TargetPos = playerPos;
                        a.Rb.linearVelocity = Vector2.zero;
                        break;
                    }

                    Vector2 wp = a.Waypoints[a.WaypointIndex];
                    if (Vector2.Distance(pos, wp) <= 0.7f)
                    {
                        a.WaypointIndex = (a.WaypointIndex + 1) % a.Waypoints.Length;
                        wp = a.Waypoints[a.WaypointIndex];
                    }
                    MoveTowards(a, wp, 3.8f);
                    break;

                case 1: // ALERT_WINDUP (0.8s)
                    a.Rb.linearVelocity = Vector2.zero;
                    a.StateTimer -= dt;
                    float progress = 1f - Mathf.Clamp01(a.StateTimer / 0.8f);
                    a.AlertRingSr.transform.localScale = Vector3.one * Mathf.Lerp(1f, 5.5f, progress);
                    a.AlertRingSr.color = new Color(1f, 0.20f, 0.30f, (1f - progress) * 0.65f);
                    a.AlertDotSr.color = new Color(1f, 0.88f, 0.18f, 1f);

                    if (a.StateTimer <= 0f)
                    {
                        a.State = 2;
                        a.StateTimer = 4.5f;
                        a.AlertRingSr.color = new Color(1f, 0.18f, 0.28f, 0f);
                    }
                    break;

                case 2: // CHASE
                    a.BodySr.color = new Color(1f, 0.08f, 0.20f, 1f);
                    a.AlertDotSr.color = new Color(1f, 0.25f, 0.25f, 1f);

                    if (canSeePlayer)
                    {
                        a.TargetPos = playerPos;
                        a.StateTimer = 4.0f;
                    }
                    else
                    {
                        a.StateTimer -= dt;
                        if (a.StateTimer <= 0f || Vector2.Distance(pos, a.TargetPos) <= 0.6f)
                        {
                            a.State = 0;
                            break;
                        }
                    }

                    MoveTowards(a, a.TargetPos, 6.7f);
                    break;

                case 3: // STUNNED
                    a.Rb.linearVelocity = Vector2.Lerp(a.Rb.linearVelocity, Vector2.zero, 1f - Mathf.Exp(-8f * dt));
                    a.BodySr.color = new Color(0.35f, 0.78f, 1f, 1f);
                    a.AlertRingSr.color = new Color(1f, 0.18f, 0.28f, 0f);
                    a.AlertDotSr.color = new Color(1f, 0.85f, 0.15f, 0f);

                    a.StateTimer -= dt;
                    if (a.StateTimer <= 0f)
                    {
                        a.State = 0;
                    }
                    break;
            }
        }

        GameData.CurrentDangerLevel = Mathf.Clamp01(Mathf.InverseLerp(16f, 2f, minPlayerDist));
    }

    private void MoveTowards(AlienEntity a, Vector2 target, float speed)
    {
        Vector2 dir = target - a.Rb.position;
        if (dir.sqrMagnitude > 0.001f)
        {
            dir.Normalize();
            a.Rb.linearVelocity = dir * speed;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            a.Root.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
        else
        {
            a.Rb.linearVelocity = Vector2.zero;
        }
    }

    private bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        Vector2 dir = to - from;
        float dist = dir.magnitude;
        if (dist <= 0.05f) return true;

        RaycastHit2D[] hits = Physics2D.RaycastAll(from, dir.normalized, dist);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;
            if (col == null || col.isTrigger) continue;
            if (col.gameObject.name.StartsWith("alien_wall"))
            {
                return false;
            }
        }
        return true;
    }

    private void OnFlarePulse(EvtFlarePulse evt)
    {
        for (int i = 0; i < _aliens.Count; i++)
        {
            AlienEntity a = _aliens[i];
            if (a.Root == null || !a.Root.activeSelf) continue;

            Vector2 pos = a.Rb.position;
            float dist = Vector2.Distance(pos, evt.pos);
            if (dist <= evt.radius)
            {
                a.State = 3;
                a.StateTimer = 3.5f;
                Vector2 knockDir = (pos - evt.pos).sqrMagnitude > 0.001f
                    ? (pos - evt.pos).normalized
                    : Vector2.up;
                a.Rb.linearVelocity = knockDir * 9f;
            }
        }
    }

    private void OnWeaponImpact(EvtWeaponImpact evt)
    {
        float hitRadius = evt.isHeavy ? 2.8f : 1.4f;
        for (int i = 0; i < _aliens.Count; i++)
        {
            AlienEntity a = _aliens[i];
            if (a.Root == null || !a.Root.activeSelf) continue;

            Vector2 pos = a.Rb.position;
            float dist = Vector2.Distance(pos, evt.pos);
            if (dist <= hitRadius)
            {
                a.Hp -= evt.damage;
                Vector2 pushDir = (pos - evt.pos).sqrMagnitude > 0.001f ? (pos - evt.pos).normalized : Vector2.up;
                a.Rb.linearVelocity = pushDir * (evt.isHeavy ? 10f : 5f);

                if (a.Hp <= 0f)
                {
                    a.Root.SetActive(false);
                    a.RespawnTimer = 14f;
                }
                else if (evt.isHeavy)
                {
                    a.State = 3;
                    a.StateTimer = 1.5f;
                }
                else if (a.State == 0)
                {
                    a.State = 2;
                    a.TargetPos = evt.pos;
                    a.StateTimer = 4f;
                }
            }
        }
    }

    private void OnScannerPulse(EvtScannerPulse evt)
    {
        // Attract nearby aliens to decoy/scanner acoustic source
        for (int i = 0; i < _aliens.Count; i++)
        {
            AlienEntity a = _aliens[i];
            if (a.Root == null || !a.Root.activeSelf || a.State == 3) continue;

            float dist = Vector2.Distance(a.Rb.position, evt.pos);
            if (dist <= evt.radius)
            {
                a.State = 2;
                a.TargetPos = evt.pos;
                a.StateTimer = 4.5f;
            }
        }
    }
}
