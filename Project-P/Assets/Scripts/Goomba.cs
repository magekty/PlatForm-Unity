using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Goomba : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float stompThreshold = 0.5f;

    [Header("Wall Detection")]
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float wallCheckDistance = 0.55f;

    private Rigidbody2D rb;
    private Collider2D col;
    private int direction = -1; // 처음에 왼쪽으로 이동
    private bool isDead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rb.freezeRotation = true;
    }

    private void FixedUpdate()
    {
        if (isDead) return;

        // 앞쪽 벽 감지 시 방향 전환
        Vector2 origin = col.bounds.center;
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.right * direction, wallCheckDistance, wallLayer);
        if (hit.collider != null && hit.collider != col)
        {
            Flip();
        }

        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
    }

    private void Flip()
    {
        direction *= -1;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * direction;
        transform.localScale = scale;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead) return;

        // 벽과 물리적으로 부딪혔을 때도 방향 전환
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (Mathf.Abs(contact.normal.x) > 0.7f && !collision.gameObject.CompareTag("Player"))
            {
                Flip();
                return;
            }
        }

        // 플레이어 충돌 처리 (밟기 vs 측면 피격)
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerController player = collision.gameObject.GetComponent<PlayerController>();

            bool stomped = false;
            foreach (ContactPoint2D contact in collision.contacts)
            {
                // 위에서 내려와 부딪혔는지 판정 (법선 벡터가 아래쪽을 향함)
                if (contact.normal.y < -stompThreshold)
                {
                    stomped = true;
                    break;
                }
            }

            if (stomped)
            {
                Die(player);
            }
            else
            {
                Debug.Log("플레이어가 굼바에게 피격되었습니다!");
            }
        }
    }

    private void Die(PlayerController player)
    {
        isDead = true;

        if (player != null)
        {
            player.Bounce();
        }

        // 납작하게 눌리는 연출 후 제거
        transform.localScale = new Vector3(transform.localScale.x, transform.localScale.y * 0.3f, transform.localScale.z);
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        col.enabled = false;
        Destroy(gameObject, 0.3f);
    }

    private void OnDrawGizmosSelected()
    {
        if (col == null) col = GetComponent<Collider2D>();
        Vector2 origin = col != null ? (Vector2)col.bounds.center : (Vector2)transform.position;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, origin + Vector2.right * direction * wallCheckDistance);
    }
}
