using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class HuntingBullet : MonoBehaviour
{
    [Header("Bullet Stats")]
    public int damage = 25;
    public float lifeTime = 2.5f;

    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    public void Initialize(Vector2 direction, float speed)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = direction.normalized * speed;
        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerHuntingController>() != null) return;

        HerbivoreExpanded expandedAnimal = other.GetComponent<HerbivoreExpanded>();
        if (expandedAnimal != null)
        {
            expandedAnimal.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        HerbivoreBase legacyAnimal = other.GetComponent<HerbivoreBase>();
        if (legacyAnimal != null)
        {
            legacyAnimal.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger)
        {
            Destroy(gameObject);
        }
    }
}
