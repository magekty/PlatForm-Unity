using System;
using UnityEngine;

namespace DeepSeaRoguelike
{
    [RequireComponent(typeof(Collider2D))]
    public class TreasureItem : MonoBehaviour
    {
        public static event Action<TreasureItem, SubmarineController> OnAnyTreasureCollected;
        public static event Action<TreasureItem, SubmarineController> OnAnyTreasureTooHeavy;

        [Header("보물 기본 정보")]
        [SerializeField] private string treasureName = "고대 황금 유물";

        [Tooltip("잠수정에 적재될 때 추가되는 무게 (kg)")]
        [SerializeField] [Min(0.1f)] private float weight = 8.0f;

        [Tooltip("해수면 귀환 시 정산되는 기본 골드 가치")]
        [SerializeField] [Min(1)] private int goldValue = 120;

        [Header("수집 및 연출 설정")]
        [Tooltip("체크 시 수집 후 오브젝트를 파괴하고, 해제 시 비활성화합니다.")]
        [SerializeField] private bool destroyOnCollect = false;

        [SerializeField] private float bobAmplitude = 0.18f;
        [SerializeField] private float bobFrequency = 1.8f;

        [Header("음파 탐지(Sonar) 강조 연출")]
        [SerializeField] private float sonarHighlightDuration = 3.0f;
        [SerializeField] private Color sonarHighlightColor = new Color(1f, 0.92f, 0.35f, 1f);

        public string TreasureName => treasureName;
        public float Weight => weight;
        public int GoldValue => goldValue;

        private Collider2D _col;
        private SpriteRenderer _spriteRenderer;
        private Color _originalColor = Color.white;
        private Vector3 _initialLocalPos;
        private float _bobPhaseOffset;
        private float _highlightTimer;
        private float _rejectFeedbackCooldown;
        private bool _isCollected;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (_col != null)
            {
                _col.isTrigger = true;
            }

            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_spriteRenderer != null)
            {
                _originalColor = _spriteRenderer.color;
            }

            _initialLocalPos = transform.localPosition;
            _bobPhaseOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void OnEnable()
        {
            _isCollected = false;
            _highlightTimer = 0f;
            _rejectFeedbackCooldown = 0f;

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _originalColor;
            }

            SubmarineController.OnAnySonarTriggered += HandleSonarPing;
        }

        private void OnDisable()
        {
            SubmarineController.OnAnySonarTriggered -= HandleSonarPing;
        }

        private void Update()
        {
            if (_isCollected)
            {
                return;
            }

            if (bobAmplitude > 0f && bobFrequency > 0f)
            {
                float yOffset = Mathf.Sin((Time.time * bobFrequency) + _bobPhaseOffset) * bobAmplitude;
                transform.localPosition = _initialLocalPos + new Vector3(0f, yOffset, 0f);
            }

            if (_rejectFeedbackCooldown > 0f)
            {
                _rejectFeedbackCooldown -= Time.deltaTime;
            }

            if (_highlightTimer > 0f)
            {
                _highlightTimer -= Time.deltaTime;
                if (_spriteRenderer != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
                    _spriteRenderer.color = Color.Lerp(_originalColor, sonarHighlightColor, pulse);
                }

                if (_highlightTimer <= 0f && _spriteRenderer != null)
                {
                    _spriteRenderer.color = _originalColor;
                }
            }
        }

        public void ConfigureTreasure(string newName, float newWeight, int newGoldValue)
        {
            treasureName = newName;
            weight = Mathf.Max(0.1f, newWeight);
            goldValue = Mathf.Max(1, newGoldValue);
        }

        public void ConfigureTreasure(string newName, float newWeight, int newGoldValue, Color tintColor)
        {
            ConfigureTreasure(newName, newWeight, newGoldValue);
            _originalColor = tintColor;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = tintColor;
            }
        }

        private void HandleSonarPing(Vector2 origin, float scanRadius)
        {
            if (_isCollected || !gameObject.activeInHierarchy)
            {
                return;
            }

            float dist = Vector2.Distance(origin, transform.position);
            if (dist <= scanRadius)
            {
                _highlightTimer = sonarHighlightDuration;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isCollected)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            SubmarineController submarine = other.GetComponentInParent<SubmarineController>();
            if (submarine == null)
            {
                return;
            }

            float projectedWeight = submarine.CurrentWeight + weight;
            if (projectedWeight > submarine.FinalMaxCargoWeight + 0.001f)
            {
                if (_rejectFeedbackCooldown <= 0f)
                {
                    _rejectFeedbackCooldown = 1.0f;
                    OnAnyTreasureTooHeavy?.Invoke(this, submarine);
                }
                return;
            }

            bool collected = submarine.TryCollectTreasure(treasureName, weight, goldValue);
            if (!collected)
            {
                return;
            }

            _isCollected = true;
            OnAnyTreasureCollected?.Invoke(this, submarine);

            if (destroyOnCollect)
            {
                Destroy(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
