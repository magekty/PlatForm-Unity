using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
public class HerbivoreExpanded : MonoBehaviour
{
    public enum AIState
    {
        Idle,
        Wander,
        Flee,
        Charge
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
    private float stateTimer;
    private float chargeTimer;
    private float chargeCooldownTimer;
    private float hitFlashTimer;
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
        data = herbivoreData;
        if (data == null) return;

        gameObject.name = $"Herbivore_{data.speciesName}";
        currentHealth = data.maxHealth;
        wasProvoked = false;
        chargeTimer = 0f;
        chargeCooldownTimer = 0f;
        hitFlashTimer = 0f;

        transform.localScale = new Vector3(data.bodyScale, data.bodyScale, 1f);
        if (spriteRenderer != null)
        {
            spriteRenderer.color = data.bodyColor;
            spriteRenderer.sortingOrder = data.isFlying ? 10 : 2;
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
                shadowRenderer.sortingOrder = 1;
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
        if (data != null && currentHealth <= 0)
        {
            Initialize(data);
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

        bool playerInRange = distToPlayer <= data.detectionRadius;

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
            if (currentState == AIState.Flee)
            {
                PickNextIdleOrWanderState();
            }

            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                PickNextIdleOrWanderState();
            }
        }
    }

    private void FixedUpdate()
    {
        if (data == null) return;

        float baseTargetSpeed = currentState switch
        {
            AIState.Idle => 0f,
            AIState.Wander => data.wanderSpeed,
            AIState.Flee => data.fleeSpeed,
            AIState.Charge => data.chargeSpeed,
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
        if (Random.value < 0.45f)
        {
            currentState = AIState.Idle;
            moveDirection = Vector2.zero;
        }
        else
        {
            currentState = AIState.Wander;
            moveDirection = Random.insideUnitCircle.normalized;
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

        if (currentState == AIState.Wander && collision.contactCount > 0)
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
    }
}
