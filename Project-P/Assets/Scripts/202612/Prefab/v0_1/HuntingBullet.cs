using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class HuntingBullet : MonoBehaviour
{
    [Header("Bullet Stats")]
    public int damage = 25;
    public float lifeTime = 2.5f;

    private Rigidbody2D rb;
    private bool hasHit;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    public void Initialize(Vector2 direction, float speed)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        hasHit = false;
        rb.linearVelocity = direction.normalized * speed;
        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        ProcessHit(other.gameObject, other.isTrigger);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        ProcessHit(collision.gameObject, collision.collider.isTrigger);
    }

    private void ProcessHit(GameObject target, bool isTargetTrigger)
    {
        if (hasHit || target == null) return;

        // 플레이어 본체 및 자식 오브젝트 무시
        if (target.GetComponentInParent<PlayerHuntingController>() != null) return;

        // 확장 초식동물 (HerbivoreExpanded) 명중 처리
        HerbivoreExpanded expandedAnimal = target.GetComponentInParent<HerbivoreExpanded>();
        if (expandedAnimal != null)
        {
            hasHit = true;
            expandedAnimal.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        // 기존 초식동물 (HerbivoreBase) 명중 처리
        HerbivoreBase legacyAnimal = target.GetComponentInParent<HerbivoreBase>();
        if (legacyAnimal != null)
        {
            hasHit = true;
            legacyAnimal.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        // BiomeZone 같은 배경 트리거는 통과하고, 실체 벽에 부딪히면 소멸
        if (!isTargetTrigger)
        {
            hasHit = true;
            Destroy(gameObject);
        }
    }
}
