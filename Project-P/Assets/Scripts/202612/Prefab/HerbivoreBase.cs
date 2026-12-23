using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
public class HerbivoreBase : MonoBehaviour
{
    public enum AIState
    {
        Idle,
        Wander,
        Flee
    }

    [Header("Variant Override Stats")]
    public string speciesName = "Base Herbivore";
    public int maxHealth = 50;
    public float wanderSpeed = 2.0f;
    public float fleeSpeed = 5.5f;
    public float detectionRadius = 5.0f;
    public float bodyScale = 1.0f;
    public Color bodyColor = Color.white;

    [Header("Wander Behavior Settings")]
    public float minStateDuration = 1.2f;
    public float maxStateDuration = 3.0f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform playerTransform;

    private AIState currentState = AIState.Idle;
    private Vector2 moveDirection;
    private float stateTimer;
    private int currentHealth;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        ApplyVisualOverrides();
        currentHealth = maxHealth;
    }

    private void OnValidate()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
        ApplyVisualOverrides();
    }

    public void ApplyVisualOverrides()
    {
        transform.localScale = new Vector3(bodyScale, bodyScale, 1f);
        if (spriteRenderer != null)
        {
            spriteRenderer.color = bodyColor;
        }
    }

    private void Start()
    {
        PlayerHuntingController player = FindFirstObjectByType<PlayerHuntingController>();
        if (player != null)
        {
            playerTransform = player.transform;
        }

        PickNextIdleOrWanderState();
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            PlayerHuntingController player = FindFirstObjectByType<PlayerHuntingController>();
            if (player != null) playerTransform = player.transform;
        }

        float distToPlayer = playerTransform != null
            ? Vector2.Distance(transform.position, playerTransform.position)
            : float.MaxValue;

        if (distToPlayer <= detectionRadius)
        {
            currentState = AIState.Flee;
            Vector2 awayFromPlayer = ((Vector2)transform.position - (Vector2)playerTransform.position);
            moveDirection = awayFromPlayer.sqrMagnitude > 0.0001f ? awayFromPlayer.normalized : Random.insideUnitCircle.normalized;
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
        switch (currentState)
        {
            case AIState.Idle:
                rb.linearVelocity = Vector2.zero;
                break;

            case AIState.Wander:
                rb.linearVelocity = moveDirection * wanderSpeed;
                break;

            case AIState.Flee:
                rb.linearVelocity = moveDirection * fleeSpeed;
                break;
        }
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
        if (currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (currentState == AIState.Wander && collision.contactCount > 0)
        {
            Vector2 normal = collision.GetContact(0).normal;
            moveDirection = Vector2.Reflect(moveDirection, normal).normalized;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
