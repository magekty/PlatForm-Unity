using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSeaRoguelike
{
    public enum LifeType
    {
        FishSchool,
        Jellyfish
    }

    [RequireComponent(typeof(Collider2D))]
    public class MarineLife : MonoBehaviour
    {
        public static event Action<MarineLife, SubmarineController> OnAnyJellyfishSlowApplied;
        public static event Action<MarineLife> OnAnyFishSchoolFled;

        [Header("해양 생물 유형")]
        [SerializeField] private LifeType lifeType = LifeType.FishSchool;

        [Header("군집 물고기 떼 (FishSchool) 설정")]
        [Tooltip("초기 위치 기준 좌우 순찰 반경 거리")]
        [SerializeField] [Min(0.5f)] private float patrolDistance = 6.0f;

        [Tooltip("평상시 좌우 순찰 이동 속도")]
        [SerializeField] [Min(0.2f)] private float patrolSpeed = 2.4f;

        [Tooltip("Sin 곡선 기반 상하 유영 진폭")]
        [SerializeField] [Min(0f)] private float waveAmplitude = 0.65f;

        [Tooltip("Sin 곡선 기반 상하 유영 주파수")]
        [SerializeField] [Min(0.1f)] private float waveFrequency = 2.2f;

        [Tooltip("잠수정 접근을 감지하는 반경")]
        [SerializeField] [Min(1f)] private float detectRadius = 5.5f;

        [Tooltip("잠수정 감지 시 반대 방향으로 도망치는 속도")]
        [SerializeField] [Min(1f)] private float fleeSpeed = 6.8f;

        [Tooltip("도망 상태 지속 시간 (초)")]
        [SerializeField] [Min(0.2f)] private float fleeDuration = 2.5f;

        [Tooltip("자식 스프라이트가 없을 경우 삼각형 물고기 떼를 자동 생성합니다.")]
        [SerializeField] private bool autoBuildVisualsIfEmpty = true;

        [SerializeField] [Range(5, 8)] private int schoolFishCount = 6;
        [SerializeField] private Color fishColor = new Color(0.42f, 0.85f, 0.96f, 0.92f);

        [Header("해파리 (Jellyfish) 설정")]
        [Tooltip("수축·팽창 및 추진 한 주기 시간 (초)")]
        [SerializeField] [Min(0.6f)] private float pulseCycleDuration = 2.4f;

        [Tooltip("수축 후 위로 솟구치는 상승 속도")]
        [SerializeField] [Min(0.2f)] private float surgeUpSpeed = 3.2f;

        [Tooltip("팽창 후 천천히 가라앉는 하강 속도")]
        [SerializeField] [Min(0.1f)] private float sinkSpeed = 0.95f;

        [Tooltip("최대 수축 시 목표 스케일 배율")]
        [SerializeField] private Vector2 contractedScaleRatio = new Vector2(1.24f, 0.72f);

        [Tooltip("최대 팽창 시 목표 스케일 배율")]
        [SerializeField] private Vector2 expandedScaleRatio = new Vector2(0.86f, 1.22f);

        [Tooltip("잠수정 접촉 시 감속 지속 시간 (초)")]
        [SerializeField] [Min(0.2f)] private float slowDuration = 2.0f;

        [Tooltip("감속 상태일 때 잠수정 최고 속도 비율 (0.45 = 45% 속도로 제한)")]
        [SerializeField] [Range(0.15f, 0.9f)] private float slowSpeedMultiplier = 0.45f;

        [SerializeField] private Color jellyfishColor = new Color(0.84f, 0.56f, 0.98f, 0.78f);

        public LifeType CurrentLifeType => lifeType;
        public bool IsFleeing => _fleeTimer > 0f;

        private Collider2D _col;
        private Vector3 _originPosition;
        private Vector3 _baseScale;
        private float _phaseOffset;

        // FishSchool Runtime State
        private int _patrolDirection = 1;
        private float _fleeTimer;
        private Vector2 _fleeDirection = Vector2.right;
        private readonly List<Transform> _fishMembers = new List<Transform>();

        // Jellyfish Runtime State
        private float _cycleTimer;
        private float _verticalVelocity;
        private float _slowTimer;
        private SubmarineController _slowedSubmarine;
        private Rigidbody2D _slowedSubRb;

        private Transform _cachedSubmarineTransform;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (_col != null)
            {
                _col.isTrigger = true;
            }

            _originPosition = transform.position;
            _baseScale = transform.localScale;
            _phaseOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            _patrolDirection = UnityEngine.Random.value >= 0.5f ? 1 : -1;

            EnsureVisualRepresentation();
        }

        private void OnEnable()
        {
            _originPosition = transform.position;
            _fleeTimer = 0f;
            _cycleTimer = UnityEngine.Random.Range(0f, pulseCycleDuration);
            _verticalVelocity = 0f;
            _slowTimer = 0f;
            _slowedSubmarine = null;
            _slowedSubRb = null;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (lifeType == LifeType.FishSchool)
            {
                UpdateFishSchoolBehavior();
            }
            else
            {
                UpdateJellyfishBehavior();
            }
        }

        private void FixedUpdate()
        {
            if (_slowTimer <= 0f || _slowedSubmarine == null || _slowedSubRb == null)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            _slowTimer -= Time.fixedDeltaTime;

            float slowedMaxSpeed = Mathf.Max(1.2f, _slowedSubmarine.FinalMaxSpeed * slowSpeedMultiplier);
            if (_slowedSubRb.linearVelocity.sqrMagnitude > slowedMaxSpeed * slowedMaxSpeed)
            {
                _slowedSubRb.linearVelocity = Vector2.ClampMagnitude(_slowedSubRb.linearVelocity, slowedMaxSpeed);
            }

            if (_slowTimer <= 0f)
            {
                _slowedSubmarine = null;
                _slowedSubRb = null;
            }
        }

        public void ConfigureAsFishSchool(float distance, float speed, float detectRange)
        {
            lifeType = LifeType.FishSchool;
            patrolDistance = Mathf.Max(0.5f, distance);
            patrolSpeed = Mathf.Max(0.2f, speed);
            detectRadius = Mathf.Max(1f, detectRange);
            EnsureVisualRepresentation();
        }

        public void ConfigureAsJellyfish(float cycleTime, float surgeSpeed, float debuffSeconds)
        {
            lifeType = LifeType.Jellyfish;
            pulseCycleDuration = Mathf.Max(0.6f, cycleTime);
            surgeUpSpeed = Mathf.Max(0.2f, surgeSpeed);
            slowDuration = Mathf.Max(0.2f, debuffSeconds);
            EnsureVisualRepresentation();
        }

        #region FishSchool AI

        private void UpdateFishSchoolBehavior()
        {
            Transform sub = ResolveSubmarineTransform();
            Vector3 pos = transform.position;

            if (_fleeTimer > 0f)
            {
                _fleeTimer -= Time.deltaTime;
                pos += (Vector3)(_fleeDirection * (fleeSpeed * Time.deltaTime));

                if (_fleeTimer <= 0f)
                {
                    _originPosition = pos;
                    _patrolDirection = _fleeDirection.x >= 0f ? 1 : -1;
                }

                UpdateFacingDirection(_fleeDirection.x);
            }
            else
            {
                if (sub != null)
                {
                    Vector2 toSub = (Vector2)sub.position - (Vector2)pos;
                    if (toSub.sqrMagnitude <= detectRadius * detectRadius)
                    {
                        _fleeTimer = fleeDuration;
                        _fleeDirection = toSub.sqrMagnitude > 0.001f ? (-toSub).normalized : Vector2.right;
                        OnAnyFishSchoolFled?.Invoke(this);
                        return;
                    }
                }

                float nextX = pos.x + (_patrolDirection * patrolSpeed * Time.deltaTime);
                float minX = _originPosition.x - patrolDistance;
                float maxX = _originPosition.x + patrolDistance;

                if (nextX >= maxX)
                {
                    nextX = maxX;
                    _patrolDirection = -1;
                }
                else if (nextX <= minX)
                {
                    nextX = minX;
                    _patrolDirection = 1;
                }

                float waveY = _originPosition.y + Mathf.Sin((Time.time * waveFrequency) + _phaseOffset) * waveAmplitude;
                pos = new Vector3(nextX, waveY, pos.z);

                UpdateFacingDirection(_patrolDirection);
            }

            transform.position = pos;
            AnimateSchoolMembers();
        }

        private void AnimateSchoolMembers()
        {
            for (int i = 0; i < _fishMembers.Count; i++)
            {
                Transform fish = _fishMembers[i];
                if (fish == null)
                {
                    continue;
                }

                Vector3 lp = fish.localPosition;
                float individualWave = Mathf.Sin((Time.time * (waveFrequency * 1.8f)) + (i * 1.1f)) * 0.08f;
                fish.localPosition = new Vector3(lp.x, lp.y + individualWave * Time.deltaTime * 4f, lp.z);
            }
        }

        private void UpdateFacingDirection(float moveX)
        {
            if (Mathf.Abs(moveX) > 0.02f)
            {
                Vector3 scale = transform.localScale;
                scale.x = moveX >= 0f ? Mathf.Abs(_baseScale.x) : -Mathf.Abs(_baseScale.x);
                transform.localScale = scale;
            }
        }

        #endregion

        #region Jellyfish AI & Slow Debuff

        private void UpdateJellyfishBehavior()
        {
            _cycleTimer += Time.deltaTime;
            if (_cycleTimer >= pulseCycleDuration)
            {
                _cycleTimer -= pulseCycleDuration;
            }

            float normalizedPhase = _cycleTimer / Mathf.Max(0.1f, pulseCycleDuration);
            Vector2 targetRatio;

            if (normalizedPhase < 0.35f)
            {
                float t = normalizedPhase / 0.35f;
                float smooth = Mathf.SmoothStep(0f, 1f, t);
                targetRatio = Vector2.Lerp(expandedScaleRatio, contractedScaleRatio, smooth);
                _verticalVelocity = Mathf.Lerp(surgeUpSpeed * 0.4f, surgeUpSpeed, smooth);
            }
            else
            {
                float t = (normalizedPhase - 0.35f) / 0.65f;
                float smooth = Mathf.SmoothStep(0f, 1f, t);
                targetRatio = Vector2.Lerp(contractedScaleRatio, expandedScaleRatio, smooth);
                _verticalVelocity = Mathf.Lerp(surgeUpSpeed * 0.35f, -sinkSpeed, smooth);
            }

            transform.localScale = new Vector3(
                _baseScale.x * targetRatio.x,
                _baseScale.y * targetRatio.y,
                _baseScale.z
            );

            Vector3 pos = transform.position;
            pos.y += _verticalVelocity * Time.deltaTime;

            float maxDrift = 4.5f;
            if (pos.y > _originPosition.y + maxDrift)
            {
                pos.y = _originPosition.y + maxDrift;
            }
            else if (pos.y < _originPosition.y - maxDrift)
            {
                pos.y = _originPosition.y - maxDrift;
            }

            float gentleSwayX = Mathf.Sin((Time.time * 1.1f) + _phaseOffset) * 0.25f;
            pos.x += gentleSwayX * Time.deltaTime;
            transform.position = pos;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryApplyJellyfishSlow(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryApplyJellyfishSlow(other);
        }

        private void TryApplyJellyfishSlow(Collider2D other)
        {
            if (lifeType != LifeType.Jellyfish)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            SubmarineController sub = other.GetComponentInParent<SubmarineController>();
            if (sub == null)
            {
                return;
            }

            Rigidbody2D subRb = sub.GetComponent<Rigidbody2D>();
            if (subRb == null)
            {
                return;
            }

            bool wasNotSlowed = _slowTimer <= 0f;
            _slowedSubmarine = sub;
            _slowedSubRb = subRb;
            _slowTimer = slowDuration;

            if (wasNotSlowed)
            {
                OnAnyJellyfishSlowApplied?.Invoke(this, sub);
            }
        }

        #endregion

        #region Procedural Fallback Visuals & Helpers

        private void EnsureVisualRepresentation()
        {
            if (!autoBuildVisualsIfEmpty || transform.childCount > 0 || GetComponent<SpriteRenderer>() != null)
            {
                _fishMembers.Clear();
                for (int i = 0; i < transform.childCount; i++)
                {
                    _fishMembers.Add(transform.GetChild(i));
                }
                return;
            }

            if (lifeType == LifeType.FishSchool)
            {
                BuildProceduralFishSchool();
            }
            else
            {
                BuildProceduralJellyfish();
            }
        }

        private void BuildProceduralFishSchool()
        {
            Sprite triSprite = CreateTriangleSprite();
            _fishMembers.Clear();

            for (int i = 0; i < schoolFishCount; i++)
            {
                GameObject fishObj = new GameObject("SchoolFish_" + (i + 1));
                fishObj.transform.SetParent(transform, false);

                float offsetX = UnityEngine.Random.Range(-1.1f, 1.1f);
                float offsetY = UnityEngine.Random.Range(-0.55f, 0.55f);
                fishObj.transform.localPosition = new Vector3(offsetX, offsetY, 0f);
                fishObj.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);

                float scaleVal = UnityEngine.Random.Range(0.26f, 0.40f);
                fishObj.transform.localScale = new Vector3(scaleVal, scaleVal * 1.4f, 1f);

                SpriteRenderer sr = fishObj.AddComponent<SpriteRenderer>();
                sr.sprite = triSprite;
                sr.color = fishColor;
                sr.sortingOrder = 2;

                _fishMembers.Add(fishObj.transform);
            }
        }

        private void BuildProceduralJellyfish()
        {
            Sprite domeSprite = CreateSemiCircleSprite();

            GameObject bellObj = new GameObject("Jellyfish_Bell");
            bellObj.transform.SetParent(transform, false);
            bellObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            bellObj.transform.localScale = new Vector3(1.1f, 0.85f, 1f);

            SpriteRenderer bellSr = bellObj.AddComponent<SpriteRenderer>();
            bellSr.sprite = domeSprite;
            bellSr.color = jellyfishColor;
            bellSr.sortingOrder = 2;

            Sprite tentacleSprite = CreateQuadSprite();
            for (int i = -1; i <= 1; i++)
            {
                GameObject tentacle = new GameObject("Tentacle_" + (i + 2));
                tentacle.transform.SetParent(transform, false);
                tentacle.transform.localPosition = new Vector3(i * 0.22f, -0.35f, 0f);
                tentacle.transform.localScale = new Vector3(0.08f, 0.65f, 1f);

                SpriteRenderer tSr = tentacle.AddComponent<SpriteRenderer>();
                tSr.sprite = tentacleSprite;
                Color tCol = jellyfishColor;
                tCol.a *= 0.75f;
                tSr.color = tCol;
                tSr.sortingOrder = 1;
            }
        }

        private Sprite CreateTriangleSprite()
        {
            int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);

            for (int y = 0; y < size; y++)
            {
                float progressY = (float)y / (size - 1);
                float halfWidth = (1f - progressY) * (size * 0.5f);
                float center = size * 0.5f;

                for (int x = 0; x < size; x++)
                {
                    bool inside = Mathf.Abs(x - center) <= halfWidth;
                    tex.SetPixel(x, y, inside ? Color.white : clear);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        private Sprite CreateSemiCircleSprite()
        {
            int size = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);
            float radius = size * 0.48f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.25f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    bool inside = (y >= center.y) && (dist <= radius);
                    tex.SetPixel(x, y, inside ? Color.white : clear);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        private Sprite CreateQuadSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int i = 0; i < cols.Length; i++)
            {
                cols[i] = Color.white;
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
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

        private void OnDrawGizmosSelected()
        {
            if (lifeType == LifeType.FishSchool)
            {
                Gizmos.color = new Color(0.3f, 0.85f, 1f, 0.55f);
                Vector3 center = Application.isPlaying ? _originPosition : transform.position;
                Gizmos.DrawLine(center + Vector3.left * patrolDistance, center + Vector3.right * patrolDistance);
                Gizmos.DrawWireSphere(transform.position, detectRadius);
            }
            else
            {
                Gizmos.color = new Color(0.85f, 0.5f, 1f, 0.55f);
                Gizmos.DrawWireSphere(transform.position, 1.5f);
            }
        }

        #endregion
    }
}
