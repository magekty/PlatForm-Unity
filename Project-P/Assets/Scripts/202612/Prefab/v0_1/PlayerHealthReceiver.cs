using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerHealthReceiver : MonoBehaviour
{
    [Header("Player Health Settings")]
    public int maxHealth = 100;
    public float invulnerableDuration = 0.8f;
    public float knockbackForce = 7.0f;

    private int currentHealth;
    private float invulnTimer;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    public int CurrentHealth => currentHealth;

    private void Awake()
    {
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (invulnTimer > 0f)
        {
            invulnTimer -= Time.deltaTime;
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = Mathf.PingPong(Time.time * 16f, 0.6f) + 0.4f;
                spriteRenderer.color = c;
            }
        }
        else if (spriteRenderer != null && spriteRenderer.color.a < 0.99f)
        {
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }
    }

    public void TakeDamage(int amount, Vector2 knockbackDirection)
    {
        if (invulnTimer > 0f) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        invulnTimer = invulnerableDuration;

        if (rb != null && knockbackDirection.sqrMagnitude > 0.001f)
        {
            rb.linearVelocity = knockbackDirection.normalized * knockbackForce;
        }

        if (currentHealth <= 0)
        {
            currentHealth = maxHealth;
            transform.position = Vector3.zero;
        }
    }

    private void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 15;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.MiddleLeft;

        GUI.Box(new Rect(15, 58, 210, 32), $" 플레이어 HP: {currentHealth} / {maxHealth}", style);
    }
}
