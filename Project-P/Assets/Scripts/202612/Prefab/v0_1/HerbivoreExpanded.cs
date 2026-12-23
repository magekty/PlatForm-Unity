using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
public class HerbivoreExpanded : MonoBehaviour
{
    public enum AIState
    {
        Idle,
        Wander,
        Flee,
        Charge,
        ReturnHome
    }

    [Header("ScriptableObject Data Asset")]
    public HerbivoreData data;

    [Header("Wander Timing")]
    public float minStateDuration = 1.2f;
    public float maxStateDuration = 3.0f;

    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private SpriteRenderer shadowRenderer;
    private Transform playerTransform;
    private BiomeManager biomeManager;
    private EntityBiomeState localBiomeState;

    private AIState currentState = AIState.Idle;
    private Vector2 moveDirection;
    private Vector2 smoothedVelocity;
    private Vector2 homeAnchorPosition;
    private bool hasHomeAnchor;
    private float stateTimer;
    private float chargeTimer;
    private float chargeCooldownTimer;
    private float hitFlashTimer;
    private float outOfBoundsTimer;
    private int currentHealth;
    private bool wasProvoked;

    public HerbivoreData Data => data;
    public AIState CurrentState => currentState;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        localBiomeState = GetComponent<EntityBiomeState>();

        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        if (data != null)
        {
            Initialize(data);
        }
        else
        {
            currentHealth = 50;
        }
    }

    private void OnValidate()
    {
        if (data == null) return;
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        transform.localScale = new Vector3(data.bodyScale, data.bodyScale, 1f);
        if (spriteRenderer != null)
        {
            spriteRenderer.color = data.bodyColor;
        }
    }

    public void Initialize(HerbivoreData herbivoreData)
    {
        Initialize(herbivoreData, transform.position);
    }

    public void Initialize(HerbivoreData herbivoreData, Vector2 assignedHomePos)
    {
        data = herbivoreData;
        if (data == null) return;

        gameObject.name = $"Herbivore_{data.speciesName}";
        currentHealth = data.maxHealth;
        wasProvoked = false;
        chargeTimer = 0f;
        chargeCooldownTimer = 0f;
        hitFlashTimer = 0f;
        outOfBoundsTimer = 0f;

        homeAnchorPosition = assignedHomePos;
        hasHomeAnchor = true;

        transform.localScale = new Vector3(data.bodyScale, data.bodyScale, 1f);
        if (spriteRenderer != null)
        {
            spriteRenderer.color = data.bodyColor;
            spriteRenderer.sortingOrder = data.isFlying ? 12 : 2;
        }

        SetupFlightVisualsAndCollision();
        PickNextIdleOrWanderState();
    }

    private void SetupFlightVisualsAndCollision()
    {
        if (data == null) return;

        Transform existingShadow = transform.Find("FlightShadow");
        if (data.isFlying)
        {
            if (existingShadow == null)
            {
                GameObject shadowObj = new GameObject("FlightShadow");
                shadowObj.transform.SetParent(transform, false);
                shadowObj.transform.localPosition = data.shadowOffset;
                shadowObj.transform.localScale = new Vector3(0.85f, 0.45f, 1f);

                shadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
                shadowRenderer.sprite = spriteRenderer.sprite;
                shadowRenderer.color = new Color(0f, 0f, 0f, data.shadowAlpha);
                shadowRenderer.sortingOrder = 11;
            }
            else
            {
                existingShadow.gameObject.SetActive(true);
            }
        }
        else if (existingShadow != null)
        {
            existingShadow.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        FindReferences();
        if (!hasHomeAnchor)
        {
            homeAnchorPosition = transform.position;
            hasHomeAnchor = true;
        }

        if (data != null && currentHealth <= 0)
        {
            Initialize(data, homeAnchorPosition);
        }
        else
        {
            PickNextIdleOrWanderState();
        }
    }

    private void FindReferences()
    {
        if (playerTransform == null)
        {
            PlayerHuntingController player = FindFirstObjectByType<PlayerHuntingController>();
            if (player != null) playerTransform = player.transform;
        }

        if (biomeManager == null)
        {
            biomeManager = FindFirstObjectByType<BiomeManager>();
        }

        if (localBiomeState == null)
        {
            localBiomeState = GetComponent<EntityBiomeState>();
        }
    }

    private void Update()
    {
        if (data == null) return;
        FindReferences();

        if (chargeCooldownTimer > 0f) chargeCooldownTimer -= Time.deltaTime;

        float distToPlayer = playerTransform != null
            ? Vector2.Distance(transform.position, playerTransform.position)
            : float.MaxValue;

        UpdateAIState(distToPlayer);
        UpdateCamouflageVisuals();
    }

    private void UpdateAIState(float distToPlayer)
    {
        // 1. 비행 개체가 벽 너머(맵 외곽)로 너무 멀리 나가거나 오래 머문 경우 강제 귀환
        if (data.isFlying && CheckFlightOutOfBounds(out bool forcedRecall))
        {
            if (forcedRecall)
            {
                currentState = AIState.ReturnHome;
                Vector2 toHome = homeAnchorPosition - (Vector2)transform.position;
                moveDirection = toHome.sqrMagnitude > 0.001f ? toHome.normalized : Vector2.zero;
                return;
            }
        }

        // 2. 반격 돌진 상태 유지
        if (currentState == AIState.Charge)
        {
            chargeTimer -= Time.deltaTime;
            if (chargeTimer <= 0f)
            {
                chargeCooldownTimer = data.chargeCooldown;
                currentState = AIState.Flee;
            }
            return;
        }

        // 3. 비행 개체 강제 복귀 중이면 서식지 중심 근처에 도달할 때까지 선회 복귀 유지
        if (currentState == AIState.ReturnHome)
        {
            Vector2 toHome = homeAnchorPosition - (Vector2)transform.position;
            if (toHome.magnitude <= 2.5f)
            {
                outOfBoundsTimer = 0f;
                PickNextIdleOrWanderState();
            }
            else
            {
                moveDirection = toHome.normalized;
            }
            return;
        }

        bool playerInRange = distToPlayer <= data.detectionRadius;

        // 4. 플레이어 감지 시: 반격 또는 도주
        if (playerInRange)
        {
            bool shouldCharge = data.canRetaliate &&
                                chargeCooldownTimer <= 0f &&
                                (!data.retaliateOnlyWhenHit || wasProvoked);

            if (shouldCharge && playerTransform != null)
            {
                currentState = AIState.Charge;
                chargeTimer = data.chargeDuration;
                Vector2 toPlayer = (Vector2)playerTransform.position - (Vector2)transform.position;
                moveDirection = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : Random.insideUnitCircle.normalized;
                return;
            }

            currentState = AIState.Flee;
            if (playerTransform != null)
            {
                Vector2 away = (Vector2)transform.position - (Vector2)playerTransform.position;
                moveDirection = away.sqrMagnitude > 0.001f ? away.normalized : Random.insideUnitCircle.normalized;
            }
        }
        else
        {
            // 5. 추격에서 벗어났을 때: 선호 서식지 이탈 시 귀환 본능 작동
            if (currentState == AIState.Flee)
            {
                PickNextIdleOrWanderState();
            }

            if (IsAwayFromPreferredHabitat())
            {
                currentState = AIState.Wander;
                Vector2 toHome = homeAnchorPosition - (Vector2)transform.position;
                Vector2 randomJitter = Random.insideUnitCircle * (1f - data.homingStrength);
                moveDirection = (toHome.normalized + randomJitter).normalized;
                return;
            }

            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                PickNextIdleOrWanderState();
            }
        }
    }

    private bool CheckFlightOutOfBounds(out bool forcedRecall)
    {
        forcedRecall = false;
        FourBiomeMapGenerator mapGen = FindFirstObjectByType<FourBiomeMapGenerator>();
        float halfW = mapGen != null ? mapGen.mapWidth * 0.5f : 24f;
        float halfH = mapGen != null ? mapGen.mapHeight * 0.5f : 14f;

        Vector2 pos = transform.position;
        float overX = Mathf.Max(0f, Mathf.Abs(pos.x) - halfW);
        float overY = Mathf.Max(0f, Mathf.Abs(pos.y) - halfH);
        float maxOver = Mathf.Max(overX, overY);

        if (maxOver > 0f)
        {
            outOfBoundsTimer += Time.deltaTime;
            if (maxOver >= data.maxOutOfBoundsDistance || outOfBoundsTimer >= data.maxOutOfBoundsDuration)
            {
                forcedRecall = true;
            }
            return true;
        }

        outOfBoundsTimer = Mathf.Max(0f, outOfBoundsTimer - Time.deltaTime * 2f);
        return false;
    }

    private bool IsAwayFromPreferredHabitat()
    {
        if (!data.hasPreferredBiome || !hasHomeAnchor) return false;

        if (localBiomeState != null && localBiomeState.HasActiveZone)
        {
            return localBiomeState.CurrentZoneBiome != data.preferredBiome;
        }

        return Vector2.Distance(transform.position, homeAnchorPosition) > 8.0f;
    }

    private void FixedUpdate()
    {
        if (data == null) return;

        float baseTargetSpeed = currentState switch
        {
            AIState.Idle => 0f,
            AIState.Wander => IsAwayFromPreferredHabitat() ? Mathf.Lerp(data.wanderSpeed, data.fleeSpeed * 0.7f, data.homingStrength) : data.wanderSpeed,
            AIState.Flee => data.fleeSpeed,
            AIState.Charge => data.chargeSpeed,
            AIState.ReturnHome => data.fleeSpeed * 0.85f,
            _ => 0f
        };

        float terrainMultiplier = GetCurrentEnvironmentSpeedMultiplier();
        Vector2 desiredVelocity = moveDirection * (baseTargetSpeed * terrainMultiplier);

        if (IsIceEnvironment())
        {
            float response = data.hasIceGrip ? data.iceGripResponse : 2.2f;
            smoothedVelocity = Vector2.Lerp(smoothedVelocity, desiredVelocity, Time.fixedDeltaTime * response);
            rb.linearVelocity = smoothedVelocity;
        }
        else
        {
            smoothedVelocity = desiredVelocity;
            rb.linearVelocity = desiredVelocity;
        }
    }

    private BiomeManager.BiomeType GetActiveBiome()
    {
        if (localBiomeState != null && localBiomeState.HasActiveZone)
        {
            return localBiomeState.CurrentZoneBiome;
        }
        if (biomeManager != null)
        {
            return biomeManager.currentBiome;
        }
        return BiomeManager.BiomeType.Grassland;
    }

    private float GetCurrentEnvironmentSpeedMultiplier()
    {
        if (data.isFlying) return 1.0f;

        if (IsWetlandEnvironment())
        {
            return data.canSwim ? data.wetlandSpeedMultiplier : 0.6f;
        }

        return 1.0f;
    }

    private bool IsWetlandEnvironment()
    {
        return GetActiveBiome() == BiomeManager.BiomeType.Wetland;
    }

    private bool IsDesertEnvironment()
    {
        return GetActiveBiome() == BiomeManager.BiomeType.Desert;
    }

    private bool IsIceEnvironment()
    {
        return GetActiveBiome() == BiomeManager.BiomeType.Ice;
    }

    private void UpdateCamouflageVisuals()
    {
        if (spriteRenderer == null || data == null) return;

        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            spriteRenderer.color = new Color(1f, 0.25f, 0.25f, 1f);
            return;
        }

        float targetAlpha = 1.0f;
        bool isStationary = currentState == AIState.Idle || rb.linearVelocity.sqrMagnitude < 0.05f;

        if (data.hasDesertCamouflage && IsDesertEnvironment() && isStationary)
        {
            targetAlpha = data.camouflageAlpha;
        }

        Color c = data.bodyColor;
        c.a = Mathf.Lerp(spriteRenderer.color.a, targetAlpha, Time.deltaTime * data.camouflageFadeSpeed);
        spriteRenderer.color = c;
    }

    private void PickNextIdleOrWanderState()
    {
        stateTimer = Random.Range(minStateDuration, maxStateDuration);

        if (IsAwayFromPreferredHabitat())
        {
            currentState = AIState.Wander;
            Vector2 toHome = homeAnchorPosition - (Vector2)transform.position;
            moveDirection = toHome.sqrMagnitude > 0.001f ? toHome.normalized : Random.insideUnitCircle.normalized;
            return;
        }

        if (Random.value < 0.45f)
        {
            currentState = AIState.Idle;
            moveDirection = Vector2.zero;
        }
        else
        {
            currentState = AIState.Wander;
            Vector2 randDir = Random.insideUnitCircle.normalized;
            // 서식지 중심에서 너무 멀어지지 않도록 약한 구심력 보정
            if (hasHomeAnchor)
            {
                Vector2 pullToHome = (homeAnchorPosition - (Vector2)transform.position) * 0.08f;
                randDir = (randDir + pullToHome).normalized;
            }
            moveDirection = randDir;
        }
    }

    public void TakeDamage(int damageAmount)
    {
        currentHealth -= damageAmount;
        wasProvoked = true;
        hitFlashTimer = 0.12f;

        if (currentHealth <= 0)
        {
            Destroy(gameObject);
            return;
        }

        if (data != null && data.canRetaliate && chargeCooldownTimer <= 0f && playerTransform != null)
        {
            currentState = AIState.Charge;
            chargeTimer = data.chargeDuration;
            Vector2 toPlayer = (Vector2)playerTransform.position - (Vector2)transform.position;
            moveDirection = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : Random.insideUnitCircle.normalized;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (data == null) return;

        // 비행 개체는 외곽 벽 및 지형 장애물 충돌을 무시하고 벽 너머로 비행 가능
        if (data.isFlying && data.ignoreObstacleCollisions && collision.gameObject.GetComponent<PlayerHuntingController>() == null)
        {
            Physics2D.IgnoreCollision(bodyCollider, collision.collider, true);
            return;
        }

        PlayerHuntingController player = collision.gameObject.GetComponent<PlayerHuntingController>();
        if (player != null && data.canRetaliate && currentState == AIState.Charge)
        {
            PlayerHealthReceiver health = player.GetComponent<PlayerHealthReceiver>();
            if (health != null)
            {
                Vector2 knockDir = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
                health.TakeDamage(data.contactDamage, knockDir);
            }

            chargeCooldownTimer = data.chargeCooldown;
            currentState = AIState.Flee;
            return;
        }

        if ((currentState == AIState.Wander || currentState == AIState.Flee) && collision.contactCount > 0)
        {
            Vector2 normal = collision.GetContact(0).normal;
            moveDirection = Vector2.Reflect(moveDirection, normal).normalized;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (data == null) return;
        Gizmos.color = data.canRetaliate ? new Color(1f, 0.25f, 0.25f, 0.7f) : new Color(1f, 0.85f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, data.detectionRadius);

        if (hasHomeAnchor)
        {
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.5f);
            Gizmos.DrawLine(transform.position, homeAnchorPosition);
        }
    }
}
