using UnityEngine;

public class Platform : MonoBehaviour
{
    [Header("Platform Movement")]
    [SerializeField] private float moveDistance = 3f;
    [SerializeField] private float moveSpeed = 2f;

    private Vector3 startPosition;
    private float direction = 1f;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        // 좌우 왕복 이동
        transform.Translate(Vector2.right * (direction * moveSpeed * Time.deltaTime));

        float offsetX = transform.position.x - startPosition.x;
        if (offsetX >= moveDistance)
        {
            transform.position = new Vector3(startPosition.x + moveDistance, transform.position.y, transform.position.z);
            direction = -1f;
        }
        else if (offsetX <= -moveDistance)
        {
            transform.position = new Vector3(startPosition.x - moveDistance, transform.position.y, transform.position.z);
            direction = 1f;
        }
    }

    // 플레이어가 플랫폼 위에 올라갔을 때 함께 움직이도록 부모-자식 연결
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (contact.normal.y < -0.5f)
                {
                    collision.transform.SetParent(transform);
                    break;
                }
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            collision.transform.SetParent(null);
        }
    }
}
