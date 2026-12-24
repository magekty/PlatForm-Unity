using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSeaRoguelike
{
    public class SubmarineFeedback : MonoBehaviour
    {
        [Header("데이터 및 컨트롤러 참조 (미할당 시 자동 탐색)")]
        [SerializeField] private SubmarineController submarineController;
        [SerializeField] private SubmarineDataSO submarineData;
        [SerializeField] private SubmarineDataSO[] submarineRoster;

        [Header("후미 추진 기포 파티클 (Bubble ParticleSystem)")]
        [Tooltip("잠수정 후미에 연결된 기포 ParticleSystem (비워두면 자동 생성)")]
        [SerializeField] private ParticleSystem bubbleParticleSystem;

        [Tooltip("후미 기포 생성 로컬 위치 (왼쪽 뒤편 기준)")]
        [SerializeField] private Vector3 rearExhaustOffset = new Vector3(-1.35f, -0.05f, 0f);

        [Tooltip("기포가 방출되기 시작하는 최소 이동 속도 임계값")]
        [SerializeField] [Min(0.05f)] private float minMoveSpeedForBubbles = 0.45f;

        [Tooltip("정지 시 초당 기포 방출량")]
        [SerializeField] [Min(0f)] private float idleEmissionRate = 0f;

        [Tooltip("최대 속도 이동 시 초당 기포 방출량")]
        [SerializeField] [Min(1f)] private float maxMoveEmissionRate = 28f;

        [Header("기체 기울기 (Z축 Rotation Tilt) 설정")]
        [Tooltip("기울기를 적용할 대상 Transform (비워두면 잠수정 루트 사용)")]
        [SerializeField] private Transform tiltTargetTransform;

        [Tooltip("상하 이동 속도에 따른 최대 기울기 각도 (도)")]
        [SerializeField] [Range(5f, 45f)] private float maxPitchAngle = 22f;

        [Tooltip("기울기 회전 보간 속도")]
        [SerializeField] [Min(1f)] private float tiltSmoothSpeed = 7.5f;

        [Header("피격 및 보물 획득 색상 플래시 설정")]
        [Tooltip("피격 시 반짝이는 경고 색상 (빨간색)")]
        [SerializeField] private Color damageFlashColor = new Color(1.0f, 0.20f, 0.20f, 1f);

        [Tooltip("보물 획득 시 반짝이는 강조 색상 (밝은 금색)")]
        [SerializeField] private Color treasureFlashColor = new Color(1.0f, 0.88f, 0.22f, 1f);

        [Tooltip("플래시 지속 및 원래 색상 복귀 시간 (초)")]
        [SerializeField] [Min(0.08f)] private float flashDuration = 0.28f;

        private Rigidbody2D _rb;
        private GameManager _gameManager;
        private GameState _previousObservedState = GameState.Title;

        private readonly List<SpriteRenderer> _hullRenderers = new List<SpriteRenderer>();
        private Color _baseBodyColor = new Color(0.95f, 0.72f, 0.18f, 1f);
        private Coroutine _flashCoroutine;
        private Sprite _bubbleCircleSprite;

        private void Awake()
        {
            if (submarineController == null)
            {
                submarineController = GetComponentInParent<SubmarineController>();
            }

            _rb = submarineController != null
                ? submarineController.GetComponent<Rigidbody2D>()
                : GetComponent<Rigidbody2D>();

            if (tiltTargetTransform == null)
            {
                tiltTargetTransform = transform;
            }

            CollectHullSpriteRenderers();
            EnsureBubbleParticleSystem();
        }

        private void OnEnable()
        {
            SubmarineController.OnAnyHullDamaged += HandleHullDamaged;
            TreasureItem.OnAnyTreasureCollected += HandleTreasureCollected;
            BindGameManager();
        }

        private void Start()
        {
            BindGameManager();
            RefreshBaseBodyColor();
            SetBubbleEmissionRate(idleEmissionRate);
        }

        private void OnDisable()
        {
            SubmarineController.OnAnyHullDamaged -= HandleHullDamaged;
            TreasureItem.OnAnyTreasureCollected -= HandleTreasureCollected;
            UnbindGameManager();
        }

        private void Update()
        {
            if (_gameManager != null && _gameManager.CurrentState != GameState.Playing)
            {
                SetBubbleEmissionRate(0f);
                ResetTiltSmoothly();
                return;
            }

            UpdateBubbleParticles();
            UpdateHullTilt();
        }

        #region Initialization & Color Sync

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
                RefreshBaseBodyColor();
            }

            _previousObservedState = newState;
        }

        private void CollectHullSpriteRenderers()
        {
            _hullRenderers.Clear();
            string[] partNames = new string[] { "Hull_Body", "Conning_Tower", "Tail_Fin" };

            for (int i = 0; i < partNames.Length; i++)
            {
                Transform part = transform.Find(partNames[i]);
                if (part != null)
                {
                    SpriteRenderer sr = part.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        _hullRenderers.Add(sr);
                    }
                }
            }

            if (_hullRenderers.Count == 0)
            {
                SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
                if (rootSr != null)
                {
                    _hullRenderers.Add(rootSr);
                }
            }

            if (_hullRenderers.Count > 0)
            {
                _baseBodyColor = _hullRenderers[0].color;
            }
        }

        public void RefreshBaseBodyColor()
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

            if (submarineData != null)
            {
                _baseBodyColor = submarineData.bodyColor;
            }
            else if (_hullRenderers.Count > 0)
            {
                _baseBodyColor = _hullRenderers[0].color;
            }

            ApplyHullTint(_baseBodyColor);
        }

        private void ApplyHullTint(Color targetColor)
        {
            for (int i = 0; i < _hullRenderers.Count; i++)
            {
                if (_hullRenderers[i] != null)
                {
                    _hullRenderers[i].color = targetColor;
                }
            }
        }

        #endregion

        #region 1. Rear Bubble Particle Control

        private void EnsureBubbleParticleSystem()
        {
            if (bubbleParticleSystem == null)
            {
                bubbleParticleSystem = GetComponentInChildren<ParticleSystem>();
            }

            if (bubbleParticleSystem != null)
            {
                return;
            }

            CreateBubbleSprite();

            GameObject psObj = new GameObject("RearBubbleParticles");
            psObj.transform.SetParent(transform, false);
            psObj.transform.localPosition = rearExhaustOffset;
            psObj.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);

            bubbleParticleSystem = psObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer psRenderer = psObj.GetComponent<ParticleSystemRenderer>();

            Material particleMat = new Material(Shader.Find("Sprites/Default"));
            particleMat.mainTexture = _bubbleCircleSprite.texture;
            psRenderer.material = particleMat;
            psRenderer.sortingOrder = 1;

            var main = bubbleParticleSystem.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            main.startColor = new Color(0.92f, 0.98f, 1.0f, 0.72f);
            main.gravityModifier = -0.22f;

            var emission = bubbleParticleSystem.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            var shape = bubbleParticleSystem.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.12f;

            var sizeOverLifetime = bubbleParticleSystem.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve shrinkCurve = new AnimationCurve(
                new Keyframe(0f, 0.7f),
                new Keyframe(0.4f, 1.0f),
                new Keyframe(1f, 0.1f)
            );
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, shrinkCurve);
        }

        private void UpdateBubbleParticles()
        {
            if (bubbleParticleSystem == null || _rb == null)
            {
                return;
            }

            float currentSpeed = _rb.linearVelocity.magnitude;
            if (currentSpeed >= minMoveSpeedForBubbles)
            {
                float maxSpd = submarineController != null ? Mathf.Max(1f, submarineController.FinalMaxSpeed) : 8f;
                float speedRatio = Mathf.Clamp01(currentSpeed / maxSpd);
                float rate = Mathf.Lerp(maxMoveEmissionRate * 0.35f, maxMoveEmissionRate, speedRatio);
                SetBubbleEmissionRate(rate);
            }
            else
            {
                SetBubbleEmissionRate(idleEmissionRate);
            }
        }

        private void SetBubbleEmissionRate(float rate)
        {
            if (bubbleParticleSystem == null)
            {
                return;
            }

            var emission = bubbleParticleSystem.emission;
            emission.enabled = rate > 0.01f;
            emission.rateOverTime = rate;
        }

        private void CreateBubbleSprite()
        {
            int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    if (dist <= radius)
                    {
                        float alpha = dist >= radius * 0.65f ? 0.9f : 0.45f;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            _bubbleCircleSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        #endregion

        #region 2. Velocity-Based Hull Tilt (Z-Rotation)

        private void UpdateHullTilt()
        {
            if (tiltTargetTransform == null || _rb == null)
            {
                return;
            }

            Vector2 velocity = _rb.linearVelocity;
            float maxSpd = submarineController != null ? Mathf.Max(1f, submarineController.FinalMaxSpeed) : 8f;

            // Vertical velocity pitches the nose up/down; horizontal velocity adds subtle forward dive lean
            float verticalRatio = Mathf.Clamp(velocity.y / maxSpd, -1f, 1f);
            float horizontalSpeedRatio = Mathf.Clamp01(Mathf.Abs(velocity.x) / maxSpd);

            float rawAngle = (verticalRatio * maxPitchAngle) - (horizontalSpeedRatio * 4.0f);

            // Account for X-scale flip when facing left so positive pitch always tilts the nose upward
            float facingSign = tiltTargetTransform.localScale.x >= 0f ? 1f : -1f;
            float targetZAngle = Mathf.Clamp(rawAngle, -maxPitchAngle, maxPitchAngle) * facingSign;

            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetZAngle);
            tiltTargetTransform.localRotation = Quaternion.Lerp(
                tiltTargetTransform.localRotation,
                targetRotation,
                Time.deltaTime * tiltSmoothSpeed
            );
        }

        private void ResetTiltSmoothly()
        {
            if (tiltTargetTransform == null)
            {
                return;
            }

            tiltTargetTransform.localRotation = Quaternion.Lerp(
                tiltTargetTransform.localRotation,
                Quaternion.identity,
                Time.deltaTime * tiltSmoothSpeed
            );
        }

        #endregion

        #region 3. Hit & Treasure Color Flash Coroutine

        private void HandleHullDamaged(float damageAmount)
        {
            if (damageAmount <= 0.05f)
            {
                return;
            }

            TriggerColorFlash(damageFlashColor, flashDuration);
        }

        private void HandleTreasureCollected(TreasureItem item, SubmarineController collector)
        {
            if (submarineController != null && collector != submarineController)
            {
                return;
            }

            TriggerColorFlash(treasureFlashColor, flashDuration);
        }

        public void TriggerColorFlash(Color flashColor, float duration)
        {
            if (_hullRenderers.Count == 0)
            {
                CollectHullSpriteRenderers();
            }

            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
            }

            _flashCoroutine = StartCoroutine(FlashColorRoutine(flashColor, Mathf.Max(0.05f, duration)));
        }

        private IEnumerator FlashColorRoutine(Color flashColor, float duration)
        {
            ApplyHullTint(flashColor);

            float holdTime = duration * 0.35f;
            float fadeTime = duration * 0.65f;

            if (holdTime > 0f)
            {
                yield return new WaitForSeconds(holdTime);
            }

            float elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, fadeTime));
                Color lerped = Color.Lerp(flashColor, _baseBodyColor, t);
                ApplyHullTint(lerped);
                yield return null;
            }

            ApplyHullTint(_baseBodyColor);
            _flashCoroutine = null;
        }

        #endregion
    }
}
