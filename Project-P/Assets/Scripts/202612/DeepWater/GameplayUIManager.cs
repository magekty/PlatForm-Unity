using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DeepSeaRoguelike
{
    [Serializable]
    public struct SubmarinePresetInfo
    {
        public string submarineName;
        public string roleTag;
        public float baseOxygen;
        public float baseHullHp;
        public float baseThrust;
        public float baseMaxWeight;
    }

    [Serializable]
    public struct ExplorerPresetInfo
    {
        public string explorerName;
        public string specialtyTag;
        public float oxygenEfficiencyBonus;
        public float thrustMultiplierBonus;
        public float weightPenaltyReduction;
    }

    public class GameplayUIManager : MonoBehaviour
    {
        public static GameplayUIManager Instance { get; private set; }

        [Header("Canvas & Reference Resolution")]
        [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
        [SerializeField] private int canvasSortingOrder = 100;

        [Header("Submarine Presets (5 Variants)")]
        [SerializeField] private SubmarinePresetInfo[] submarinePresets = new SubmarinePresetInfo[]
        {
            new SubmarinePresetInfo { submarineName = "1. 노틸러스 Mk-I (균형형)", roleTag = "표준 탐사정", baseOxygen = 100f, baseHullHp = 100f, baseThrust = 14f, baseMaxWeight = 50f },
            new SubmarinePresetInfo { submarineName = "2. 바티스카프 (중장갑형)", roleTag = "심해 내압 선체", baseOxygen = 110f, baseHullHp = 160f, baseThrust = 12f, baseMaxWeight = 65f },
            new SubmarinePresetInfo { submarineName = "3. 스팅레이 (고속형)", roleTag = "경량 고출력", baseOxygen = 85f, baseHullHp = 80f, baseThrust = 19f, baseMaxWeight = 35f },
            new SubmarinePresetInfo { submarineName = "4. 리바이어던 (화물선)", roleTag = "대용량 적재함", baseOxygen = 105f, baseHullHp = 130f, baseThrust = 13f, baseMaxWeight = 90f },
            new SubmarinePresetInfo { submarineName = "5. 심연의 눈 (장기탐사)", roleTag = "대용량 산소탱크", baseOxygen = 150f, baseHullHp = 95f, baseThrust = 15f, baseMaxWeight = 55f }
        };

        [Header("Explorer Presets (3 Variants)")]
        [SerializeField] private ExplorerPresetInfo[] explorerPresets = new ExplorerPresetInfo[]
        {
            new ExplorerPresetInfo { explorerName = "1. 베테랑 조종사", specialtyTag = "추진력 +15%", oxygenEfficiencyBonus = 0f, thrustMultiplierBonus = 0.15f, weightPenaltyReduction = 0f },
            new ExplorerPresetInfo { explorerName = "2. 심해 생물학자", specialtyTag = "산소 효율 +20%", oxygenEfficiencyBonus = 0.20f, thrustMultiplierBonus = 0f, weightPenaltyReduction = 0f },
            new ExplorerPresetInfo { explorerName = "3. 인양 전문가", specialtyTag = "무게 페널티 -25%", oxygenEfficiencyBonus = 0f, thrustMultiplierBonus = 0f, weightPenaltyReduction = 0.25f }
        };

        [Header("Roguelike Result Draft Settings")]
        [SerializeField] private Vector2 oxygenDraftRange = new Vector2(15f, 30f);
        [SerializeField] private Vector2 thrustDraftRange = new Vector2(2.0f, 4.5f);
        [SerializeField] private Vector2 cargoDraftRange = new Vector2(10f, 25f);

        [Header("UI Labels & Messages")]
        [SerializeField] private string selectHeaderTitle = "출격 준비 : 기체 및 탐험가 편성";
        [SerializeField] private string launchButtonLabel = "출격하기";
        [SerializeField] private string emergencyDropHint = "[X] 긴급 화물 투하 (무게 즉시 경량화)";
        [SerializeField] private string resultHeaderTitle = "귀환 성공 : 탐사 정산";
        [SerializeField] private string resultDraftSubtitle = "로그라이크 영구 강화 보상을 1가지 선택하세요";
        [SerializeField] private string gameOverHeaderTitle = "탐사 실패";
        [SerializeField] private string retryButtonLabel = "다시 도전";
        [SerializeField] private string defaultFailReason = "심해 압력 및 산소 한계 초과";

        [Header("UI Theme Colors")]
        [SerializeField] private Color fullScreenBackdropColor = new Color(0.03f, 0.08f, 0.14f, 0.94f);
        [SerializeField] private Color overlayBackdropColor = new Color(0.02f, 0.04f, 0.08f, 0.86f);
        [SerializeField] private Color cardBackgroundColor = new Color(0.07f, 0.15f, 0.24f, 0.98f);
        [SerializeField] private Color hudStripColor = new Color(0.04f, 0.10f, 0.18f, 0.82f);
        [SerializeField] private Color buttonNormalColor = new Color(0.11f, 0.26f, 0.40f, 1f);
        [SerializeField] private Color buttonSelectedColor = new Color(0.16f, 0.56f, 0.72f, 1f);
        [SerializeField] private Color actionButtonColor = new Color(0.14f, 0.52f, 0.36f, 1f);
        [SerializeField] private Color dangerColor = new Color(0.88f, 0.26f, 0.26f, 1f);
        [SerializeField] private Color oxygenFillColor = new Color(0.22f, 0.80f, 0.96f, 1f);
        [SerializeField] private Color hullFillColor = new Color(0.30f, 0.86f, 0.48f, 1f);
        [SerializeField] private Color accentColor = new Color(0.25f, 0.80f, 0.95f, 1f);
        [SerializeField] private Color primaryTextColor = new Color(0.95f, 0.98f, 1f, 1f);
        [SerializeField] private Color mutedTextColor = new Color(0.68f, 0.82f, 0.92f, 1f);

        // Public Selection & Status Accessors
        public int SelectedSubmarineIndex { get; private set; }
        public int SelectedExplorerIndex { get; private set; }
        public string LastFailureReason { get; private set; }

        public event Action<int, int> OnLoadoutChanged;

        private struct DraftUpgradeOption
        {
            public UpgradeStatType statType;
            public float bonusValue;
            public string title;
            public string description;
        }

        private GameManager _gameManager;
        private Canvas _targetCanvas;
        private Font _uiFont;
        private Sprite _whiteSprite;

        // 4 Panels
        private GameObject _selectPanel;
        private GameObject _hudPanel;
        private GameObject _resultPanel;
        private GameObject _gameOverPanel;

        // SelectPanel Elements
        private readonly List<Button> _submarineButtons = new List<Button>();
        private readonly List<Button> _explorerButtons = new List<Button>();
        private Text _specSummaryText;
        private Text _selectGoldInfoText;

        // HudPanel Elements
        private Text _hudDepthText;
        private Slider _hudOxygenSlider;
        private Text _hudOxygenPercentText;
        private Slider _hudHullSlider;
        private Text _hudHullPercentText;
        private Text _hudWeightText;
        private Text _hudGoldText;
        private Text _hudEmergencyDropText;

        // ResultPanel Elements
        private Text _resultSummaryText;
        private readonly Button[] _draftOptionButtons = new Button[3];
        private readonly Text[] _draftOptionTexts = new Text[3];
        private readonly DraftUpgradeOption[] _currentDraftOptions = new DraftUpgradeOption[3];
        private int _lastEarnedGoldForResult;

        // GameOverPanel Elements
        private Text _gameOverReasonText;
        private Text _gameOverMaxDepthText;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LastFailureReason = defaultFailReason;

            ResolveFontAndSprite();
            EnsureEventSystem();
            EnsureCanvas();
            BuildAllPanels();
        }

        private void OnEnable()
        {
            BindGameManager();
        }

        private void Start()
        {
            BindGameManager();
            SelectSubmarine(0);
            SelectExplorer(0);

            if (_gameManager != null)
            {
                HandleStateChanged(_gameManager.CurrentState);
            }
            else
            {
                HandleStateChanged(GameState.Title);
            }
        }

        private void OnDisable()
        {
            UnbindGameManager();
        }

        private void OnDestroy()
        {
            if (_whiteSprite != null)
            {
                if (_whiteSprite.texture != null)
                {
                    Destroy(_whiteSprite.texture);
                }
                Destroy(_whiteSprite);
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        #region Initialization & Binding

        private void ResolveFontAndSprite()
        {
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null)
            {
                _uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[] { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(pixels);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
        }

        private void EnsureEventSystem()
        {
            EventSystem existing = FindFirstObjectByType<EventSystem>();
            if (existing == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                existing = esObj.AddComponent<EventSystem>();
            }

            if (existing.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule legacyModule = existing.GetComponent<StandaloneInputModule>();
                if (legacyModule != null)
                {
                    Destroy(legacyModule);
                }
                existing.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void EnsureCanvas()
        {
            _targetCanvas = FindFirstObjectByType<Canvas>();
            if (_targetCanvas == null)
            {
                GameObject canvasObj = new GameObject("GameCanvas");
                _targetCanvas = canvasObj.AddComponent<Canvas>();
                _targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _targetCanvas.sortingOrder = canvasSortingOrder;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = referenceResolution;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                canvasObj.AddComponent<GraphicRaycaster>();
            }
            else if (_targetCanvas.GetComponent<GraphicRaycaster>() == null)
            {
                _targetCanvas.gameObject.AddComponent<GraphicRaycaster>();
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
                _gameManager.OnStateChanged += HandleStateChanged;
                _gameManager.OnProgressDataChanged += HandleProgressDataChanged;
            }
        }

        private void UnbindGameManager()
        {
            if (_gameManager == null)
            {
                return;
            }

            _gameManager.OnStateChanged -= HandleStateChanged;
            _gameManager.OnProgressDataChanged -= HandleProgressDataChanged;
            _gameManager = null;
        }

        #endregion

        #region State & Public Update API

        private void HandleStateChanged(GameState newState)
        {
            if (_selectPanel != null)
            {
                bool active = (newState == GameState.Select);
                _selectPanel.SetActive(active);
                if (active)
                {
                    RefreshSelectSummary();
                }
            }

            if (_hudPanel != null)
            {
                bool active = (newState == GameState.Playing || newState == GameState.Paused);
                _hudPanel.SetActive(active);
                if (active && _gameManager != null)
                {
                    if (_hudGoldText != null)
                    {
                        _hudGoldText.text = "보유 골드 : " + _gameManager.CurrentGold + " G";
                    }
                }
            }

            if (_resultPanel != null)
            {
                bool active = (newState == GameState.Result);
                _resultPanel.SetActive(active);
                if (active)
                {
                    PrepareResultPanel();
                }
            }

            if (_gameOverPanel != null)
            {
                bool active = (newState == GameState.GameOver);
                _gameOverPanel.SetActive(active);
                if (active)
                {
                    RefreshGameOverPanel();
                }
            }
        }

        private void HandleProgressDataChanged()
        {
            if (_gameManager != null && _gameManager.PendingRewardGold > 0)
            {
                _lastEarnedGoldForResult = _gameManager.PendingRewardGold;
            }

            if (_selectPanel != null && _selectPanel.activeSelf)
            {
                RefreshSelectSummary();
            }

            if (_hudPanel != null && _hudPanel.activeSelf && _gameManager != null && _hudGoldText != null)
            {
                _hudGoldText.text = "보유 골드 : " + _gameManager.CurrentGold + " G";
            }
        }

        public void UpdateHUD(float depth, float oxygenRatio, float hpRatio, float currentWeight, float maxWeight, int gold)
        {
            float clampedOxygen = Mathf.Clamp01(oxygenRatio);
            float clampedHp = Mathf.Clamp01(hpRatio);

            if (_hudDepthText != null)
            {
                _hudDepthText.text = "현재 수심 : " + Mathf.Max(0f, depth).ToString("F1") + " m";
            }

            if (_hudOxygenSlider != null)
            {
                _hudOxygenSlider.value = clampedOxygen;
            }

            if (_hudOxygenPercentText != null)
            {
                int oxyPct = Mathf.RoundToInt(clampedOxygen * 100f);
                _hudOxygenPercentText.text = "산소 " + oxyPct + "%";
                _hudOxygenPercentText.color = clampedOxygen <= 0.25f ? dangerColor : primaryTextColor;
            }

            if (_hudHullSlider != null)
            {
                _hudHullSlider.value = clampedHp;
            }

            if (_hudHullPercentText != null)
            {
                int hpPct = Mathf.RoundToInt(clampedHp * 100f);
                _hudHullPercentText.text = "내구도 " + hpPct + "%";
                _hudHullPercentText.color = clampedHp <= 0.25f ? dangerColor : primaryTextColor;
            }

            if (_hudWeightText != null)
            {
                bool isOverloaded = currentWeight > maxWeight;
                _hudWeightText.text = "적재 무게 : " + currentWeight.ToString("F1") + " / " + maxWeight.ToString("F1") + " kg";
                _hudWeightText.color = isOverloaded ? dangerColor : primaryTextColor;
            }

            if (_hudGoldText != null)
            {
                _hudGoldText.text = "보유 골드 : " + gold + " G";
            }
        }

        public void SetGameOverReason(string reason)
        {
            LastFailureReason = string.IsNullOrEmpty(reason) ? defaultFailReason : reason;
            if (_gameOverPanel != null && _gameOverPanel.activeSelf)
            {
                RefreshGameOverPanel();
            }
        }

        public void SetGameOverByOxygenDepleted()
        {
            SetGameOverReason("산소 고갈 (심해에서 산소가 모두 소진되었습니다)");
        }

        public void SetGameOverByHullDestroyed()
        {
            SetGameOverReason("선체 파괴 (수압 및 충돌로 잠수정이 파손되었습니다)");
        }

        public SubmarinePresetInfo GetSelectedSubmarinePreset()
        {
            if (submarinePresets == null || submarinePresets.Length == 0)
            {
                return new SubmarinePresetInfo { submarineName = "기본 잠수정", baseOxygen = 100f, baseHullHp = 100f, baseThrust = 14f, baseMaxWeight = 50f };
            }

            int safeIdx = Mathf.Clamp(SelectedSubmarineIndex, 0, submarinePresets.Length - 1);
            return submarinePresets[safeIdx];
        }

        public ExplorerPresetInfo GetSelectedExplorerPreset()
        {
            if (explorerPresets == null || explorerPresets.Length == 0)
            {
                return new ExplorerPresetInfo { explorerName = "기본 탐험가" };
            }

            int safeIdx = Mathf.Clamp(SelectedExplorerIndex, 0, explorerPresets.Length - 1);
            return explorerPresets[safeIdx];
        }

        #endregion

        #region Panel Construction

        private void BuildAllPanels()
        {
            Transform parent = _targetCanvas.transform;

            RemoveExistingChild(parent, "SelectPanel");
            RemoveExistingChild(parent, "HudPanel");
            RemoveExistingChild(parent, "ResultPanel");
            RemoveExistingChild(parent, "GameOverPanel");

            BuildSelectPanel(parent);
            BuildHudPanel(parent);
            BuildResultPanel(parent);
            BuildGameOverPanel(parent);

            // Keep gameplay panels behind PausedPanel/SettingsPanel if MenuUIManager shares this Canvas
            _hudPanel.transform.SetAsFirstSibling();
            _selectPanel.transform.SetAsFirstSibling();
            _resultPanel.transform.SetAsFirstSibling();
            _gameOverPanel.transform.SetAsFirstSibling();
        }

        private void RemoveExistingChild(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }
        }

        private void BuildSelectPanel(Transform canvasTransform)
        {
            _selectPanel = CreateFullScreenPanel("SelectPanel", canvasTransform, fullScreenBackdropColor);

            RectTransform mainCard = CreateCenteredContainer("SelectContainer", _selectPanel.transform, new Vector2(1680f, 940f), cardBackgroundColor);
            AddOutline(mainCard.gameObject, accentColor, 2f);

            Text header = CreateText("SelectHeader", mainCard, selectHeaderTitle, 38, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleLeft);
            SetAnchoredBox(header.rectTransform, new Vector2(-360f, 415f), new Vector2(860f, 56f));

            _selectGoldInfoText = CreateText("SelectGoldInfo", mainCard, "보유 골드 : 0 G  |  최고 수심 : 0.0 m", 24, FontStyle.Bold, accentColor, TextAnchor.MiddleRight);
            SetAnchoredBox(_selectGoldInfoText.rectTransform, new Vector2(430f, 415f), new Vector2(720f, 56f));

            // Left Column: 5 Submarines
            Text subColHeader = CreateText("SubmarineColumnHeader", mainCard, "[ 잠수정 기체 선택 (5종) ]", 26, FontStyle.Bold, mutedTextColor, TextAnchor.MiddleLeft);
            SetAnchoredBox(subColHeader.rectTransform, new Vector2(-530f, 340f), new Vector2(520f, 44f));

            _submarineButtons.Clear();
            int subCount = Mathf.Min(5, submarinePresets.Length);
            for (int i = 0; i < subCount; i++)
            {
                int capturedIndex = i;
                float yPos = 265f - (i * 98f);
                string label = submarinePresets[i].submarineName + "  [" + submarinePresets[i].roleTag + "]";
                Button btn = CreateButton("SubmarineBtn_" + (i + 1), mainCard, label, new Vector2(-530f, yPos), new Vector2(520f, 80f), 22);
                btn.onClick.AddListener(() => SelectSubmarine(capturedIndex));
                _submarineButtons.Add(btn);
            }

            // Center Column: 3 Explorers
            Text expColHeader = CreateText("ExplorerColumnHeader", mainCard, "[ 탐험가 승무원 선택 (3종) ]", 26, FontStyle.Bold, mutedTextColor, TextAnchor.MiddleLeft);
            SetAnchoredBox(expColHeader.rectTransform, new Vector2(10f, 340f), new Vector2(480f, 44f));

            _explorerButtons.Clear();
            int expCount = Mathf.Min(3, explorerPresets.Length);
            for (int i = 0; i < expCount; i++)
            {
                int capturedIndex = i;
                float yPos = 240f - (i * 145f);
                string label = explorerPresets[i].explorerName + System.Environment.NewLine + "(" + explorerPresets[i].specialtyTag + ")";
                Button btn = CreateButton("ExplorerBtn_" + (i + 1), mainCard, label, new Vector2(10f, yPos), new Vector2(480f, 120f), 23);
                btn.onClick.AddListener(() => SelectExplorer(capturedIndex));
                _explorerButtons.Add(btn);
            }

            // Right Column: Combined Spec Summary Card
            RectTransform summaryCard = CreateCenteredContainer("SpecSummaryBox", mainCard, new Vector2(520f, 520f), new Color(0.04f, 0.09f, 0.16f, 0.95f));
            SetAnchoredBox(summaryCard, new Vector2(545f, 85f), new Vector2(520f, 520f));
            AddOutline(summaryCard.gameObject, accentColor, 1.5f);

            Text summaryHeader = CreateText("SummaryHeader", summaryCard, "선택 조합 최종 스펙 요약", 26, FontStyle.Bold, accentColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(summaryHeader.rectTransform, new Vector2(0f, 215f), new Vector2(480f, 48f));

            _specSummaryText = CreateText("SpecSummaryText", summaryCard, string.Empty, 22, FontStyle.Normal, primaryTextColor, TextAnchor.UpperLeft);
            SetAnchoredBox(_specSummaryText.rectTransform, new Vector2(0f, -20f), new Vector2(460f, 400f));

            // Launch Button
            Button launchBtn = CreateButton("LaunchDiveButton", mainCard, launchButtonLabel, new Vector2(545f, -310f), new Vector2(520f, 92f), 32);
            SetButtonColors(launchBtn, actionButtonColor, new Color(0.18f, 0.66f, 0.46f, 1f), new Color(0.10f, 0.38f, 0.26f, 1f));
            launchBtn.onClick.AddListener(OnClickLaunchDive);
        }

        private void BuildHudPanel(Transform canvasTransform)
        {
            _hudPanel = new GameObject("HudPanel");
            _hudPanel.transform.SetParent(canvasTransform, false);

            RectTransform rootRt = _hudPanel.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Top HUD Bar
            GameObject topBar = new GameObject("TopHudBar");
            topBar.transform.SetParent(_hudPanel.transform, false);
            RectTransform topRt = topBar.AddComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = Vector2.zero;
            topRt.sizeDelta = new Vector2(0f, 110f);

            Image topImg = topBar.AddComponent<Image>();
            topImg.sprite = _whiteSprite;
            topImg.color = hudStripColor;

            // Depth (Top-Left)
            _hudDepthText = CreateText("HudDepthText", topBar.transform, "현재 수심 : 0.0 m", 28, FontStyle.Bold, accentColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(_hudDepthText.rectTransform, new Vector2(36f, -28f), new Vector2(340f, 54f));

            // Oxygen Gauge (Top-Center Left)
            _hudOxygenPercentText = CreateText("HudOxygenLabel", topBar.transform, "산소 100%", 21, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(_hudOxygenPercentText.rectTransform, new Vector2(400f, -14f), new Vector2(320f, 32f));

            _hudOxygenSlider = CreateHudSlider("HudOxygenSlider", topBar.transform, new Vector2(400f, -52f), new Vector2(320f, 28f), oxygenFillColor);

            // Hull Durability Gauge (Top-Center Right)
            _hudHullPercentText = CreateText("HudHullLabel", topBar.transform, "내구도 100%", 21, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(_hudHullPercentText.rectTransform, new Vector2(760f, -14f), new Vector2(320f, 32f));

            _hudHullSlider = CreateHudSlider("HudHullSlider", topBar.transform, new Vector2(760f, -52f), new Vector2(320f, 28f), hullFillColor);

            // Cargo Weight & Gold (Top-Right)
            _hudWeightText = CreateText("HudWeightText", topBar.transform, "적재 무게 : 0.0 / 50.0 kg", 24, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleRight);
            SetTopRightBox(_hudWeightText.rectTransform, new Vector2(-36f, -14f), new Vector2(440f, 38f));

            _hudGoldText = CreateText("HudGoldText", topBar.transform, "보유 골드 : 0 G", 24, FontStyle.Bold, accentColor, TextAnchor.MiddleRight);
            SetTopRightBox(_hudGoldText.rectTransform, new Vector2(-36f, -56f), new Vector2(440f, 38f));

            // Bottom Action Hint Bar
            GameObject bottomHintBg = new GameObject("BottomHintBar");
            bottomHintBg.transform.SetParent(_hudPanel.transform, false);
            RectTransform hintBgRt = bottomHintBg.AddComponent<RectTransform>();
            hintBgRt.anchorMin = new Vector2(0.5f, 0f);
            hintBgRt.anchorMax = new Vector2(0.5f, 0f);
            hintBgRt.pivot = new Vector2(0.5f, 0f);
            hintBgRt.anchoredPosition = new Vector2(0f, 22f);
            hintBgRt.sizeDelta = new Vector2(540f, 48f);

            Image hintImg = bottomHintBg.AddComponent<Image>();
            hintImg.sprite = _whiteSprite;
            hintImg.color = hudStripColor;
            AddOutline(bottomHintBg, accentColor, 1.5f);

            _hudEmergencyDropText = CreateText("HudEmergencyDropText", bottomHintBg.transform, emergencyDropHint, 22, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleCenter);
            _hudEmergencyDropText.rectTransform.anchorMin = Vector2.zero;
            _hudEmergencyDropText.rectTransform.anchorMax = Vector2.one;
            _hudEmergencyDropText.rectTransform.offsetMin = Vector2.zero;
            _hudEmergencyDropText.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildResultPanel(Transform canvasTransform)
        {
            _resultPanel = CreateFullScreenPanel("ResultPanel", canvasTransform, overlayBackdropColor);

            RectTransform card = CreateCenteredContainer("ResultCard", _resultPanel.transform, new Vector2(1420f, 760f), cardBackgroundColor);
            AddOutline(card.gameObject, accentColor, 2f);

            Text header = CreateText("ResultHeader", card, resultHeaderTitle, 42, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(header.rectTransform, new Vector2(0f, 305f), new Vector2(960f, 64f));

            _resultSummaryText = CreateText("ResultSummaryText", card, string.Empty, 28, FontStyle.Bold, accentColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(_resultSummaryText.rectTransform, new Vector2(0f, 215f), new Vector2(1180f, 90f));

            Text draftPrompt = CreateText("DraftPromptText", card, resultDraftSubtitle, 24, FontStyle.Normal, mutedTextColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(draftPrompt.rectTransform, new Vector2(0f, 130f), new Vector2(960f, 44f));

            for (int i = 0; i < 3; i++)
            {
                int capturedIndex = i;
                float xPos = (i - 1) * 430f;
                Button optBtn = CreateButton("DraftUpgradeBtn_" + (i + 1), card, string.Empty, new Vector2(xPos, -85f), new Vector2(390f, 330f), 24);
                optBtn.onClick.AddListener(() => OnClickSelectDraftUpgrade(capturedIndex));

                _draftOptionButtons[i] = optBtn;
                _draftOptionTexts[i] = optBtn.GetComponentInChildren<Text>();
            }
        }

        private void BuildGameOverPanel(Transform canvasTransform)
        {
            _gameOverPanel = CreateFullScreenPanel("GameOverPanel", canvasTransform, overlayBackdropColor);

            RectTransform card = CreateCenteredContainer("GameOverCard", _gameOverPanel.transform, new Vector2(860f, 560f), cardBackgroundColor);
            AddOutline(card.gameObject, dangerColor, 2.5f);

            Text header = CreateText("GameOverHeader", card, gameOverHeaderTitle, 48, FontStyle.Bold, dangerColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(header.rectTransform, new Vector2(0f, 195f), new Vector2(760f, 72f));

            _gameOverReasonText = CreateText("GameOverReasonText", card, defaultFailReason, 26, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(_gameOverReasonText.rectTransform, new Vector2(0f, 80f), new Vector2(760f, 84f));

            _gameOverMaxDepthText = CreateText("GameOverMaxDepthText", card, "최고 도달 수심 : 0.0 m", 28, FontStyle.Bold, accentColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(_gameOverMaxDepthText.rectTransform, new Vector2(0f, -20f), new Vector2(760f, 56f));

            Button retryBtn = CreateButton("RetryButton", card, retryButtonLabel, new Vector2(0f, -165f), new Vector2(400f, 76f), 28);
            retryBtn.onClick.AddListener(OnClickRetryToSelect);
        }

        #endregion

        #region Selection, Result & GameOver Logic

        public void SelectSubmarine(int index)
        {
            if (submarinePresets == null || submarinePresets.Length == 0)
            {
                return;
            }

            SelectedSubmarineIndex = Mathf.Clamp(index, 0, submarinePresets.Length - 1);
            UpdateSelectionButtonVisuals();
            RefreshSelectSummary();
            OnLoadoutChanged?.Invoke(SelectedSubmarineIndex, SelectedExplorerIndex);
        }

        public void SelectExplorer(int index)
        {
            if (explorerPresets == null || explorerPresets.Length == 0)
            {
                return;
            }

            SelectedExplorerIndex = Mathf.Clamp(index, 0, explorerPresets.Length - 1);
            UpdateSelectionButtonVisuals();
            RefreshSelectSummary();
            OnLoadoutChanged?.Invoke(SelectedSubmarineIndex, SelectedExplorerIndex);
        }

        private void UpdateSelectionButtonVisuals()
        {
            for (int i = 0; i < _submarineButtons.Count; i++)
            {
                bool isSelected = (i == SelectedSubmarineIndex);
                Color baseCol = isSelected ? buttonSelectedColor : buttonNormalColor;
                SetButtonColors(_submarineButtons[i], baseCol, buttonSelectedColor, buttonNormalColor);
            }

            for (int i = 0; i < _explorerButtons.Count; i++)
            {
                bool isSelected = (i == SelectedExplorerIndex);
                Color baseCol = isSelected ? buttonSelectedColor : buttonNormalColor;
                SetButtonColors(_explorerButtons[i], baseCol, buttonSelectedColor, buttonNormalColor);
            }
        }

        private void RefreshSelectSummary()
        {
            BindGameManager();

            SubmarinePresetInfo sub = GetSelectedSubmarinePreset();
            ExplorerPresetInfo exp = GetSelectedExplorerPreset();

            float permOxygen = _gameManager != null ? _gameManager.BonusMaxOxygen : 0f;
            float permThrust = _gameManager != null ? _gameManager.BonusThrustForce : 0f;
            float permWeight = _gameManager != null ? _gameManager.BonusMaxWeightCapacity : 0f;

            float finalOxygen = (sub.baseOxygen + permOxygen) * (1f + exp.oxygenEfficiencyBonus);
            float finalThrust = (sub.baseThrust + permThrust) * (1f + exp.thrustMultiplierBonus);
            float finalWeight = sub.baseMaxWeight + permWeight;
            float penaltyReductionPct = exp.weightPenaltyReduction * 100f;

            if (_selectGoldInfoText != null && _gameManager != null)
            {
                _selectGoldInfoText.text = "보유 골드 : " + _gameManager.CurrentGold + " G  |  최고 수심 : " + _gameManager.MaxReachedDepth.ToString("F1") + " m";
            }

            if (_specSummaryText != null)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("기체 : " + sub.submarineName);
                sb.AppendLine("승무원 : " + exp.explorerName);
                sb.AppendLine("----------------------------------------");
                sb.AppendLine("최대 산소량 : " + finalOxygen.ToString("F1") + " (영구 +" + permOxygen.ToString("F0") + ")");
                sb.AppendLine("선체 내구도 : " + sub.baseHullHp.ToString("F0"));
                sb.AppendLine("추진 출력 : " + finalThrust.ToString("F1") + " (영구 +" + permThrust.ToString("F1") + ")");
                sb.AppendLine("적재 한계 : " + finalWeight.ToString("F1") + " kg (영구 +" + permWeight.ToString("F0") + " kg)");
                sb.AppendLine("무게 감속 완화 : " + penaltyReductionPct.ToString("F0") + "%");
                _specSummaryText.text = sb.ToString();
            }
        }

        private void OnClickLaunchDive()
        {
            BindGameManager();
            _lastEarnedGoldForResult = 0;

            if (_gameManager != null)
            {
                _gameManager.StartNewDive();
            }
        }

        private void PrepareResultPanel()
        {
            BindGameManager();

            int totalGold = _gameManager != null ? _gameManager.CurrentGold : 0;
            float maxDepth = _gameManager != null ? _gameManager.MaxReachedDepth : 0f;

            if (_resultSummaryText != null)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("이번 탐사 정산 골드 : +" + _lastEarnedGoldForResult + " G   |   총 보유 골드 : " + totalGold + " G");
                sb.AppendLine("역대 최고 도달 수심 : " + maxDepth.ToString("F1") + " m");
                _resultSummaryText.text = sb.ToString();
            }

            GenerateThreeRandomUpgradeCards();
        }

        private void GenerateThreeRandomUpgradeCards()
        {
            List<UpgradeStatType> statPool = new List<UpgradeStatType>
            {
                UpgradeStatType.Oxygen,
                UpgradeStatType.Thrust,
                UpgradeStatType.CargoCapacity
            };

            // Fisher-Yates shuffle for card order
            for (int i = statPool.Count - 1; i > 0; i--)
            {
                int swapIdx = UnityEngine.Random.Range(0, i + 1);
                UpgradeStatType temp = statPool[i];
                statPool[i] = statPool[swapIdx];
                statPool[swapIdx] = temp;
            }

            for (int i = 0; i < 3; i++)
            {
                UpgradeStatType stat = statPool[i];
                DraftUpgradeOption option = CreateDraftOption(stat);
                _currentDraftOptions[i] = option;

                if (_draftOptionTexts[i] != null)
                {
                    StringBuilder cardText = new StringBuilder();
                    cardText.AppendLine("[ " + option.title + " ]");
                    cardText.AppendLine(string.Empty);
                    cardText.AppendLine(option.description);
                    cardText.AppendLine(string.Empty);
                    cardText.AppendLine("클릭하여 영구 적용");
                    _draftOptionTexts[i].text = cardText.ToString();
                }
            }
        }

        private DraftUpgradeOption CreateDraftOption(UpgradeStatType statType)
        {
            switch (statType)
            {
                case UpgradeStatType.Oxygen:
                {
                    float bonus = Mathf.Round(UnityEngine.Random.Range(oxygenDraftRange.x, oxygenDraftRange.y));
                    return new DraftUpgradeOption
                    {
                        statType = UpgradeStatType.Oxygen,
                        bonusValue = bonus,
                        title = "산소통 확장",
                        description = "최대 산소 용량 +" + bonus.ToString("F0") + " 영구 증가"
                    };
                }
                case UpgradeStatType.Thrust:
                {
                    float raw = UnityEngine.Random.Range(thrustDraftRange.x, thrustDraftRange.y);
                    float bonus = Mathf.Round(raw * 10f) / 10f;
                    return new DraftUpgradeOption
                    {
                        statType = UpgradeStatType.Thrust,
                        bonusValue = bonus,
                        title = "추진력 강화",
                        description = "잠수정 추진 출력 +" + bonus.ToString("F1") + " 영구 증가"
                    };
                }
                default:
                {
                    float bonus = Mathf.Round(UnityEngine.Random.Range(cargoDraftRange.x, cargoDraftRange.y));
                    return new DraftUpgradeOption
                    {
                        statType = UpgradeStatType.CargoCapacity,
                        bonusValue = bonus,
                        title = "적재 한계 증가",
                        description = "최대 화물 적재 한계 +" + bonus.ToString("F0") + " kg 영구 증가"
                    };
                }
            }
        }

        private void OnClickSelectDraftUpgrade(int optionIndex)
        {
            if (optionIndex < 0 || optionIndex >= _currentDraftOptions.Length)
            {
                return;
            }

            BindGameManager();
            DraftUpgradeOption chosen = _currentDraftOptions[optionIndex];

            if (_gameManager != null)
            {
                _gameManager.ApplyDirectUpgradeBonus(chosen.statType, chosen.bonusValue);
                _gameManager.OpenSelectScreen();
            }
        }

        private void RefreshGameOverPanel()
        {
            BindGameManager();

            if (_gameOverReasonText != null)
            {
                _gameOverReasonText.text = "실패 원인 : " + LastFailureReason;
            }

            if (_gameOverMaxDepthText != null)
            {
                float maxDepth = _gameManager != null ? _gameManager.MaxReachedDepth : 0f;
                _gameOverMaxDepthText.text = "최고 도달 수심 : " + maxDepth.ToString("F1") + " m";
            }
        }

        private void OnClickRetryToSelect()
        {
            BindGameManager();
            if (_gameManager != null)
            {
                _gameManager.OpenSelectScreen();
            }
        }

        #endregion

        #region uGUI Factory Helpers

        private GameObject CreateFullScreenPanel(string objName, Transform parent, Color bgColor)
        {
            GameObject panelObj = new GameObject(objName);
            panelObj.transform.SetParent(parent, false);

            RectTransform rt = panelObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = panelObj.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = bgColor;

            return panelObj;
        }

        private RectTransform CreateCenteredContainer(string objName, Transform parent, Vector2 size, Color bgColor)
        {
            GameObject container = new GameObject(objName);
            container.transform.SetParent(parent, false);

            RectTransform rt = container.AddComponent<RectTransform>();
            SetAnchoredBox(rt, Vector2.zero, size);

            if (bgColor.a > 0f)
            {
                Image img = container.AddComponent<Image>();
                img.sprite = _whiteSprite;
                img.color = bgColor;
            }

            return rt;
        }

        private Text CreateText(string objName, Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor alignment)
        {
            GameObject textObj = new GameObject(objName);
            textObj.transform.SetParent(parent, false);

            RectTransform rt = textObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            Text txt = textObj.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            return txt;
        }

        private Button CreateButton(string objName, Transform parent, string label, Vector2 anchoredPos, Vector2 size, int fontSize)
        {
            GameObject btnObj = new GameObject(objName);
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.AddComponent<RectTransform>();
            SetAnchoredBox(rt, anchoredPos, size);

            Image img = btnObj.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = Color.white;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            SetButtonColors(btn, buttonNormalColor, buttonSelectedColor, new Color(0.07f, 0.17f, 0.27f, 1f));

            AddOutline(btnObj, accentColor, 1.5f);

            Text labelTxt = CreateText("Label", btnObj.transform, label, fontSize, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleCenter);
            labelTxt.rectTransform.anchorMin = Vector2.zero;
            labelTxt.rectTransform.anchorMax = Vector2.one;
            labelTxt.rectTransform.offsetMin = new Vector2(14f, 8f);
            labelTxt.rectTransform.offsetMax = new Vector2(-14f, -8f);

            return btn;
        }

        private void SetButtonColors(Button btn, Color normal, Color highlighted, Color pressed)
        {
            ColorBlock cb = btn.colors;
            cb.normalColor = normal;
            cb.highlightedColor = highlighted;
            cb.pressedColor = pressed;
            cb.selectedColor = highlighted;
            cb.colorMultiplier = 1f;
            btn.colors = cb;
        }

        private Slider CreateHudSlider(string objName, Transform parent, Vector2 topLeftPos, Vector2 size, Color fillColor)
        {
            GameObject sliderObj = new GameObject(objName);
            sliderObj.transform.SetParent(parent, false);

            RectTransform rootRt = sliderObj.AddComponent<RectTransform>();
            SetTopLeftBox(rootRt, topLeftPos, size);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.interactable = false;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            // Background
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(sliderObj.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = _whiteSprite;
            bgImg.color = new Color(0.08f, 0.14f, 0.22f, 1f);
            AddOutline(bgObj, accentColor, 1f);

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = new Vector2(2f, 2f);
            fillAreaRt.offsetMax = new Vector2(-2f, -2f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.sprite = _whiteSprite;
            fillImg.color = fillColor;

            slider.fillRect = fillRt;
            slider.targetGraphic = fillImg;
            slider.direction = Slider.Direction.LeftToRight;

            return slider;
        }

        private void SetAnchoredBox(RectTransform rt, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        private void SetTopLeftBox(RectTransform rt, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        private void SetTopRightBox(RectTransform rt, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        private void AddOutline(GameObject target, Color outlineColor, float thickness)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }

        #endregion
    }
}
