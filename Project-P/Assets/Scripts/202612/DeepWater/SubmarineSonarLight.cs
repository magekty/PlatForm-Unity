using System.Collections;
using UnityEngine;

namespace DeepSeaRoguelike
{
    public class SubmarineSonarLight : MonoBehaviour
    {
        public static SubmarineSonarLight Instance { get; private set; }

        [Header("데이터 및 컨트롤러 참조 (미할당 시 자동 탐색)")]
        [SerializeField] private SubmarineController submarineController;
        [SerializeField] private SubmarineDataSO submarineData;
        [SerializeField] private SubmarineDataSO[] submarineRoster;

        [Header("전방 탐조등 (Headlight) 설정")]
        [Tooltip("탐조등 삼각형 오브젝트 (비워두면 Headlight_Cone 탐색 또는 자동 생성)")]
        [SerializeField] private Transform headlightTransform;

        [Tooltip("탐조등 기본 스케일 (headlightScale = 1.0 기준)")]
        [SerializeField] private Vector3 baseHeadlightScale = new Vector3(2.8f, 2.2f, 1f);

        [Tooltip("탐조등 전방 로컬 오프셋 위치")]
        [SerializeField] private Vector3 headlightLocalOffset = new Vector3(2.3f, 0f, 0f);

        [Tooltip("탐조등 반투명 노란색")]
        [SerializeField] private Color headlightColor = new Color(1f, 0.92f, 0.35f, 0.26f);

        [Header("음파 탐지 (Sonar) 파동 이펙트 설정")]
        [Tooltip("음파 파동 최대 반경 (World Units)")]
        [SerializeField] [Min(2f)] private float maxSonarRadius = 18.0f;

        [Tooltip("음파 파동이 최대 반경까지 퍼지고 사라지는 시간 (초)")]
        [SerializeField] [Min(0.15f)] private float sonarExpandDuration = 0.85f;

        [Tooltip("음파 원형 파동 색상 및 초기 투명도")]
        [SerializeField] private Color sonarWaveColor = new Color(0.30f, 0.92f, 1.0f, 0.55f);

        [Tooltip("SubmarineController의 Space 음파 이벤트와 자동 연동할지 여부")]
        [SerializeField] private bool autoTriggerOnSubmarineSonar = true;

        private SpriteRenderer _headlightRenderer;
        private Sprite _triangleSprite;
        private Sprite _sonarCircleSprite;

        private GameManager _gameManager;
        private GameState _previousObservedState = GameState.Title;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (submarineController == null)
            {
                submarineController = GetComponentInParent<SubmarineController>();
            }

            CreateProceduralSprites();
            EnsureHeadlightObject();
        }

        private void OnEnable()
        {
            if (autoTriggerOnSubmarineSonar)
            {
                SubmarineController.OnAnySonarTriggered += HandleSubmarineSonarTriggered;
            }

            BindGameManager();
        }

        private void Start()
        {
            BindGameManager();
            RefreshHeadlightFromData();
        }

        private void OnDisable()
        {
            SubmarineController.OnAnySonarTriggered -= HandleSubmarineSonarTriggered;
            UnbindGameManager();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void BindGameManager()
        {
            if (_gameManager != null)
            {
                return;
            }

            _gameManager = GameManager.Instance != null
                ? GameManager.Instance
                : FindFirstObjectByType<GameManager>();

            if (_gameManager != null)
            {
                _previousObservedState = _gameManager.CurrentState;
                _gameManager.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void UnbindGameManager()
        {
            if (_gameManager == null)
            {
                return;
            }

            _gameManager.OnStateChanged -= HandleGameStateChanged;
            _gameManager = null;
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState == GameState.Playing && _previousObservedState != GameState.Paused)
            {
                RefreshHeadlightFromData();
            }

            _previousObservedState = newState;
        }

        #region Headlight Setup & Scaling

        private void EnsureHeadlightObject()
        {
            if (headlightTransform == null)
            {
                Transform existing = transform.Find("Headlight_Cone");
                if (existing != null)
                {
                    headlightTransform = existing;
                }
            }

            if (headlightTransform == null)
            {
                GameObject coneObj = new GameObject("Headlight_Cone");
                coneObj.transform.SetParent(transform, false);
                coneObj.transform.localPosition = headlightLocalOffset;
                coneObj.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                headlightTransform = coneObj.transform;

                _headlightRenderer = coneObj.AddComponent<SpriteRenderer>();
                _headlightRenderer.sprite = _triangleSprite;
                _headlightRenderer.sortingOrder = 1;
            }
            else
            {
                _headlightRenderer = headlightTransform.GetComponent<SpriteRenderer>();
                if (_headlightRenderer != null && _headlightRenderer.sprite == null)
                {
                    _headlightRenderer.sprite = _triangleSprite;
                }
            }

            if (_headlightRenderer != null)
            {
                _headlightRenderer.color = headlightColor;
            }
        }

        public void RefreshHeadlightFromData()
        {
            EnsureHeadlightObject();
            ResolveCurrentSubmarineData();

            float scaleMultiplier = submarineData != null ? Mathf.Max(0.2f, submarineData.headlightScale) : 1.0f;
            ApplyHeadlightScale(scaleMultiplier);
        }

        public void ApplyHeadlightScale(float scaleMultiplier)
        {
            EnsureHeadlightObject();
            if (headlightTransform == null)
            {
                return;
            }

            float clampedMult = Mathf.Max(0.2f, scaleMultiplier);
            headlightTransform.localScale = baseHeadlightScale * clampedMult;

            // Keep cone apex anchored near the submarine nose as length scales
            Vector3 adjustedOffset = headlightLocalOffset;
            adjustedOffset.x = headlightLocalOffset.x * clampedMult;
            headlightTransform.localPosition = adjustedOffset;

            if (_headlightRenderer != null)
            {
                _headlightRenderer.color = headlightColor;
            }
        }

        private void ResolveCurrentSubmarineData()
        {
            if (submarineRoster != null && submarineRoster.Length > 0)
            {
                GameplayUIManager uiMgr = GameplayUIManager.Instance != null
                    ? GameplayUIManager.Instance
                    : FindFirstObjectByType<GameplayUIManager>();

                if (uiMgr != null)
                {
                    int idx = Mathf.Clamp(uiMgr.SelectedSubmarineIndex, 0, submarineRoster.Length - 1);
                    if (submarineRoster[idx] != null)
                    {
                        submarineData = submarineRoster[idx];
                    }
                }
            }
        }

        #endregion

        #region Sonar Wave Effect

        private void HandleSubmarineSonarTriggered(Vector2 origin, float scanRadius)
        {
            float effectiveRadius = scanRadius > 0.1f ? scanRadius : maxSonarRadius;
            PlaySonarEffectAt(origin, effectiveRadius);
        }

        public void PlaySonarEffect()
        {
            Vector2 origin = submarineController != null
                ? (Vector2)submarineController.transform.position
                : (Vector2)transform.position;

            PlaySonarEffectAt(origin, maxSonarRadius);
        }

        public void PlaySonarEffectAt(Vector2 worldOrigin, float targetMaxRadius)
        {
            GameObject waveObj = new GameObject("SonarPulseWave");
            waveObj.transform.position = new Vector3(worldOrigin.x, worldOrigin.y, 0f);
            waveObj.transform.localScale = Vector3.one * 0.4f;

            SpriteRenderer sr = waveObj.AddComponent<SpriteRenderer>();
            sr.sprite = _sonarCircleSprite;
            sr.color = sonarWaveColor;
            sr.sortingOrder = 5;

            StartCoroutine(AnimateAndDestroySonarWave(waveObj, sr, Mathf.Max(1f, targetMaxRadius), sonarExpandDuration));
        }

        private IEnumerator AnimateAndDestroySonarWave(GameObject waveObj, SpriteRenderer sr, float targetRadius, float duration)
        {
            float elapsed = 0f;
            float startDiameter = 0.4f;
            float endDiameter = targetRadius * 2f;
            Color startColor = sonarWaveColor;

            while (elapsed < duration)
            {
                if (waveObj == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float easedT = 1f - Mathf.Pow(1f - t, 2.2f);

                float currentDiameter = Mathf.Lerp(startDiameter, endDiameter, easedT);
                waveObj.transform.localScale = new Vector3(currentDiameter, currentDiameter, 1f);

                if (sr != null)
                {
                    Color c = startColor;
                    c.a = Mathf.Lerp(startColor.a, 0f, t);
                    sr.color = c;
                }

                yield return null;
            }

            if (waveObj != null)
            {
                Destroy(waveObj);
            }
        }

        #endregion

        #region Procedural Sprites

        private void CreateProceduralSprites()
        {
            _triangleSprite = BuildHeadlightTriangleSprite();
            _sonarCircleSprite = BuildSonarCircleSprite();
        }

        private Sprite BuildHeadlightTriangleSprite()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);
            float centerX = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float progressY = (float)y / (size - 1);
                float halfWidth = (1f - progressY) * (size * 0.5f);
                float edgeSoftness = Mathf.Lerp(1f, 0.35f, 1f - progressY);

                for (int x = 0; x < size; x++)
                {
                    float distFromCenter = Mathf.Abs(x - centerX);
                    if (distFromCenter <= halfWidth)
                    {
                        float radialFade = halfWidth > 0.01f ? 1f - Mathf.Pow(distFromCenter / halfWidth, 2f) : 1f;
                        float alpha = Mathf.Clamp01(radialFade * edgeSoftness);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private Sprite BuildSonarCircleSprite()
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float outerRadius = size * 0.49f;
            float innerRimStart = outerRadius * 0.84f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    if (dist <= outerRadius)
                    {
                        float alpha;
                        if (dist >= innerRimStart)
                        {
                            float rimT = (dist - innerRimStart) / Mathf.Max(0.01f, outerRadius - innerRimStart);
                            alpha = Mathf.Lerp(0.45f, 1.0f, rimT);
                        }
                        else
                        {
                            alpha = Mathf.Lerp(0.06f, 0.22f, dist / Mathf.Max(0.01f, innerRimStart));
                        }

                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        #endregion
    }
}
