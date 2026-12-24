using System;
using UnityEngine;

namespace DeepSeaRoguelike
{
    public enum HazardType
    {
        Mine,
        CurrentZone,
        Predator
    }

    [RequireComponent(typeof(Collider2D))]
    public class HazardObstacle : MonoBehaviour
    {
        public static event Action<HazardObstacle, SubmarineController, float> OnAnyHazardHitSubmarine;

        [Header("장애물 유형 선택")]
        [SerializeField] private HazardType hazardType = HazardType.Mine;

        [Header("부유 기뢰 (Mine) 설정")]
        [Tooltip("기뢰 충돌 시 잠수정 선체 내구도 피해량")]
        [SerializeField] [Min(0f)] private float mineDamage = 28f;

        [Tooltip("기뢰 충돌 시 반대 방향으로 밀어내는 넉백 충격량")]
        [SerializeField] [Min(0f)] private float mineKnockbackImpulse = 14f;

        [Tooltip("체크 시 기폭 후 기뢰 오브젝트를 비활성화합니다.")]
        [SerializeField] private bool deactivateMineOnDetonate = true;

        [SerializeField] private float mineBobAmplitude = 0.25f;
        [SerializeField] private float mineBobSpeed = 1.6f;

        [Header("해류 구역 (CurrentZone) 설정")]
        [Tooltip("해류가 잠수정을 밀어내는 방향 벡터 (자동 정규화됨)")]
        [SerializeField] private Vector2 currentDirection = Vector2.left;

        [Tooltip("해류 구역 내부에서 지속적으로 가해지는 물리 힘 크기")]
        [SerializeField] [Min(0f)] private float currentForce = 18f;

        [Header("심해 포식자 (Predator) 설정")]
        [Tooltip("잠수정을 감지하고 추적을 시작하는 반경")]
        [SerializeField] [Min(1f)] private float detectionRadius = 11f;

        [Tooltip("추적 시 포식자의 최대 이동 속도")]
        [SerializeField] [Min(0.5f)] private float chaseSpeed = 5.2f;

        [Tooltip("추적 방향 전환 가속도")]
        [SerializeField] [Min(1f)] private float chaseAcceleration = 12f;

        [Tooltip("포식자 접촉 시 선체 내구도 피해량")]
        [SerializeField] [Min(0f)] private float predatorBiteDamage = 18f;

        [Tooltip("포식자 접촉 시 밀쳐내는 넉백 충격량")]
        [SerializeField] [Min(0f)] private float predatorKnockbackImpulse = 10f;

        [Tooltip("포식자 연속 피격 방지 쿨타임 (초)")]
        [SerializeField] [Min(0.1f)] private float predatorAttackCooldown = 1.2f;

        [Tooltip("잠수정이 감지 범위를 벗어났을 때 초기 위치로 복귀할지 여부")]
        [SerializeField] private bool returnToOriginWhenLost = true;

        public HazardType Type => hazardType;

        private Collider2D _col;
        private Rigidbody2D _rb;
        private Vector3 _originPosition;
        private float _phaseOffset;
        private float _attackCooldownTimer;
        private bool _isDetonated;
        private Transform _cachedSubmarineTransform;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            _rb = GetComponent<Rigidbody2D>();
            _originPosition = transform.position;
            _phaseOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            ConfigureComponentsForHazardType();
        }

        private void OnEnable()
        {
            _isDetonated = false;
            _attackCooldownTimer = 0f;
            transform.position = _originPosition;

            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        private void ConfigureComponentsForHazardType()
        {
            if (_col != null && hazardType == HazardType.CurrentZone)
            {
                _col.isTrigger = true;
            }

            if (hazardType == HazardType.Predator)
            {
                if (_rb == null)
                {
                    _rb = gameObject.AddComponent<Rigidbody2D>();
                }
                _rb.gravityScale = 0f;
                _rb.linearDamping = 2.0f;
                _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
            else if (_rb != null && hazardType == HazardType.CurrentZone)
            {
                _rb.bodyType = RigidbodyType2D.Kinematic;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (_attackCooldownTimer > 0f)
            {
                _attackCooldownTimer -= Time.deltaTime;
            }

            if (hazardType == HazardType.Mine && !_isDetonated)
            {
                float offsetY = Mathf.Sin((Time.time * mineBobSpeed) + _phaseOffset) * mineBobAmplitude;
                transform.position = _originPosition + new Vector3(0f, offsetY, 0f);
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                if (_rb != null && hazardType == HazardType.Predator)
                {
                    _rb.linearVelocity = Vector2.zero;
                }
                return;
            }

            if (hazardType == HazardType.Predator)
            {
                UpdatePredatorMovement();
            }
        }

        public void ConfigureMine(float damage, float knockback, bool deactivateAfterHit = true)
        {
            hazardType = HazardType.Mine;
            mineDamage = Mathf.Max(0f, damage);
            mineKnockbackImpulse = Mathf.Max(0f, knockback);
            deactivateMineOnDetonate = deactivateAfterHit;
            ConfigureComponentsForHazardType();
        }

        public void ConfigureCurrentZone(Vector2 direction, float force)
        {
            hazardType = HazardType.CurrentZone;
            currentDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.left;
            currentForce = Mathf.Max(0f, force);
            ConfigureComponentsForHazardType();
        }

        public void ConfigurePredator(float detectRadius, float speed, float damage, float knockback)
        {
            hazardType = HazardType.Predator;
            detectionRadius = Mathf.Max(1f, detectRadius);
            chaseSpeed = Mathf.Max(0.5f, speed);
            predatorBiteDamage = Mathf.Max(0f, damage);
            predatorKnockbackImpulse = Mathf.Max(0f, knockback);
            ConfigureComponentsForHazardType();
        }

        private void UpdatePredatorMovement()
        {
            if (_rb == null)
            {
                return;
            }

            Transform target = ResolveSubmarineTransform();
            Vector2 currentPos = _rb.position;

            if (target != null)
            {
                Vector2 toTarget = (Vector2)target.position - currentPos;
                float distance = toTarget.magnitude;

                if (distance <= detectionRadius && distance > 0.05f)
                {
                    Vector2 desiredVelocity = (toTarget / distance) * chaseSpeed;
                    _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, desiredVelocity, chaseAcceleration * Time.fixedDeltaTime);
                    UpdatePredatorFacing(_rb.linearVelocity.x);
                    return;
                }
            }

            if (returnToOriginWhenLost)
            {
                Vector2 toOrigin = (Vector2)_originPosition - currentPos;
                float originDist = toOrigin.magnitude;
                if (originDist > 0.25f)
                {
                    Vector2 returnVelocity = (toOrigin / originDist) * (chaseSpeed * 0.55f);
                    _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, returnVelocity, chaseAcceleration * Time.fixedDeltaTime);
                    UpdatePredatorFacing(_rb.linearVelocity.x);
                }
                else
                {
                    _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, Vector2.zero, chaseAcceleration * Time.fixedDeltaTime);
                }
            }
            else
            {
                _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, Vector2.zero, chaseAcceleration * Time.fixedDeltaTime);
            }
        }

        private void UpdatePredatorFacing(float horizontalVelocity)
        {
            if (Mathf.Abs(horizontalVelocity) > 0.08f)
            {
                Vector3 scale = transform.localScale;
                scale.x = horizontalVelocity >= 0f ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
                transform.localScale = scale;
            }
        }

        private Transform ResolveSubmarineTransform()
        {
            if (_cachedSubmarineTransform != null && _cachedSubmarineTransform.gameObject.activeInHierarchy)
            {
                return _cachedSubmarineTransform;
            }

            if (SubmarineController.Instance != null)
            {
                _cachedSubmarineTransform = SubmarineController.Instance.transform;
                return _cachedSubmarineTransform;
            }

            SubmarineController found = FindFirstObjectByType<SubmarineController>();
            if (found != null)
            {
                _cachedSubmarineTransform = found.transform;
            }

            return _cachedSubmarineTransform;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleSubmarineContact(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (hazardType == HazardType.CurrentZone)
            {
                ApplyCurrentZoneForce(other);
            }
            else if (hazardType == HazardType.Predator)
            {
                HandleSubmarineContact(other);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandleSubmarineContact(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (hazardType == HazardType.Predator)
            {
                HandleSubmarineContact(collision.collider);
            }
        }

        private void ApplyCurrentZoneForce(Collider2D other)
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            SubmarineController submarine = other.GetComponentInParent<SubmarineController>();
            if (submarine == null)
            {
                return;
            }

            Rigidbody2D subRb = submarine.GetComponent<Rigidbody2D>();
            if (subRb != null)
            {
                Vector2 dir = currentDirection.sqrMagnitude > 0.001f ? currentDirection.normalized : Vector2.left;
                subRb.AddForce(dir * currentForce, ForceMode2D.Force);
            }
        }

        private void HandleSubmarineContact(Collider2D other)
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            SubmarineController submarine = other.GetComponentInParent<SubmarineController>();
            if (submarine == null)
            {
                return;
            }

            if (hazardType == HazardType.Mine)
            {
                TriggerMineExplosion(submarine);
            }
            else if (hazardType == HazardType.Predator)
            {
                TriggerPredatorBite(submarine);
            }
        }

        private void TriggerMineExplosion(SubmarineController submarine)
        {
            if (_isDetonated)
            {
                return;
            }

            _isDetonated = true;

            Rigidbody2D subRb = submarine.GetComponent<Rigidbody2D>();
            if (subRb != null)
            {
                Vector2 knockDir = ((Vector2)submarine.transform.position - (Vector2)transform.position).normalized;
                if (knockDir.sqrMagnitude < 0.01f)
                {
                    knockDir = Vector2.up;
                }
                subRb.AddForce(knockDir * mineKnockbackImpulse, ForceMode2D.Impulse);
            }

            submarine.TakeHullDamage(mineDamage);
            OnAnyHazardHitSubmarine?.Invoke(this, submarine, mineDamage);

            if (deactivateMineOnDetonate)
            {
                gameObject.SetActive(false);
            }
        }

        private void TriggerPredatorBite(SubmarineController submarine)
        {
            if (_attackCooldownTimer > 0f)
            {
                return;
            }

            _attackCooldownTimer = predatorAttackCooldown;

            Vector2 awayDir = ((Vector2)submarine.transform.position - (Vector2)transform.position).normalized;
            if (awayDir.sqrMagnitude < 0.01f)
            {
                awayDir = Vector2.up;
            }

            Rigidbody2D subRb = submarine.GetComponent<Rigidbody2D>();
            if (subRb != null)
            {
                subRb.AddForce(awayDir * predatorKnockbackImpulse, ForceMode2D.Impulse);
            }

            if (_rb != null)
            {
                _rb.AddForce(-awayDir * (predatorKnockbackImpulse * 0.5f), ForceMode2D.Impulse);
            }

            submarine.TakeHullDamage(predatorBiteDamage);
            OnAnyHazardHitSubmarine?.Invoke(this, submarine, predatorBiteDamage);
        }

        private void OnDrawGizmosSelected()
        {
            if (hazardType == HazardType.Predator)
            {
                Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.45f);
                Gizmos.DrawWireSphere(transform.position, detectionRadius);
            }
            else if (hazardType == HazardType.CurrentZone)
            {
                Gizmos.color = new Color(0.25f, 0.85f, 1f, 0.85f);
                Vector3 dir = (Vector3)(currentDirection.sqrMagnitude > 0.001f ? currentDirection.normalized : Vector2.left);
                Gizmos.DrawLine(transform.position, transform.position + dir * 2.5f);
            }
        }
    }
}
