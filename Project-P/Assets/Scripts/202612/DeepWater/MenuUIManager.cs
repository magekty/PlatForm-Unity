using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DeepSeaRoguelike
{
    public class MenuUIManager : MonoBehaviour
    {
        [Header("Canvas & Reference Resolution")]
        [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
        [SerializeField] private int canvasSortingOrder = 100;

        [Header("Title Panel Texts")]
        [SerializeField] private string gameTitleText = "ABYSSAL CARGO : 심해 잠수정 탐사";
        [SerializeField] private string gameSubtitleText = "무게 페널티 기반 심해 탐사-귀환 로그라이크";
        [SerializeField] private string startButtonLabel = "게임 시작";
        [SerializeField] private string settingsButtonLabel = "설정";
        [SerializeField] private string quitButtonLabel = "게임 종료";

        [Header("Paused Panel Texts")]
        [SerializeField] private string pausedTitleText = "일시정지";
        [SerializeField] private string resumeButtonLabel = "계속하기";
        [SerializeField] private string returnTitleButtonLabel = "타이틀로 돌아가기";

        [Header("Settings Panel Texts")]
        [SerializeField] private string settingsTitleText = "환경 설정";
        [SerializeField] private string volumeLabelPrefix = "마스터 볼륨";
        [SerializeField] private string screenShakeLabelText = "화면 흔들림 효과";
        [SerializeField] private string closeSettingsButtonLabel = "닫기";

        [Header("UI Theme Colors")]
        [SerializeField] private Color titleBackdropColor = new Color(0.03f, 0.09f, 0.16f, 0.96f);
        [SerializeField] private Color overlayBackdropColor = new Color(0.02f, 0.05f, 0.10f, 0.82f);
        [SerializeField] private Color cardPanelColor = new Color(0.07f, 0.16f, 0.26f, 0.98f);
        [SerializeField] private Color buttonNormalColor = new Color(0.12f, 0.30f, 0.46f, 1f);
        [SerializeField] private Color buttonHighlightColor = new Color(0.18f, 0.44f, 0.66f, 1f);
        [SerializeField] private Color buttonPressedColor = new Color(0.08f, 0.20f, 0.32f, 1f);
        [SerializeField] private Color accentColor = new Color(0.22f, 0.78f, 0.92f, 1f);
        [SerializeField] private Color primaryTextColor = new Color(0.94f, 0.98f, 1f, 1f);
        [SerializeField] private Color secondaryTextColor = new Color(0.68f, 0.84f, 0.94f, 1f);

        [Header("Layout & Typography Sizes")]
        [SerializeField] private Vector2 menuCardSize = new Vector2(560f, 520f);
        [SerializeField] private Vector2 settingsCardSize = new Vector2(640f, 480f);
        [SerializeField] private Vector2 standardButtonSize = new Vector2(360f, 64f);
        [SerializeField] private int titleFontSize = 54;
        [SerializeField] private int headerFontSize = 40;
        [SerializeField] private int bodyFontSize = 26;

        private GameManager _gameManager;
        private Canvas _targetCanvas;
        private Font _uiFont;
        private Sprite _whiteSprite;

        private GameObject _titlePanel;
        private GameObject _pausedPanel;
        private GameObject _settingsPanel;

        private Slider _volumeSlider;
        private Text _volumeValueText;
        private Toggle _screenShakeToggle;

        private InputAction _escapeAction;
        private int _lastStateChangeFrame = -1;
        private bool _isSyncingSettingsUI;

        private void Awake()
        {
            ResolveFontAndSprite();
            EnsureEventSystem();
            EnsureCanvas();
            BuildAllPanels();
            InitializeEmbeddedInput();
        }

        private void OnEnable()
        {
            if (_escapeAction != null)
            {
                _escapeAction.Enable();
            }

            BindGameManager();
        }

        private void Start()
        {
            BindGameManager();
            if (_gameManager != null)
            {
                HandleStateChanged(_gameManager.CurrentState);
                SyncSettingsControlsFromManager();
            }
            else
            {
                HandleStateChanged(GameState.Title);
            }
        }

        private void OnDisable()
        {
            if (_escapeAction != null)
            {
                _escapeAction.Disable();
            }

            UnbindGameManager();
        }

        private void OnDestroy()
        {
            if (_escapeAction != null)
            {
                _escapeAction.performed -= OnEscapePressed;
                _escapeAction.Dispose();
            }

            if (_whiteSprite != null)
            {
                if (_whiteSprite.texture != null)
                {
                    Destroy(_whiteSprite.texture);
                }
                Destroy(_whiteSprite);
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
                GameObject canvasObj = new GameObject("MenuCanvas");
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

        private void InitializeEmbeddedInput()
        {
            _escapeAction = new InputAction("MenuEscapeToggle", InputActionType.Button);
            _escapeAction.AddBinding("<Keyboard>/escape");
            _escapeAction.performed += OnEscapePressed;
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
                _gameManager.OnSettingsChanged += SyncSettingsControlsFromManager;
            }
        }

        private void UnbindGameManager()
        {
            if (_gameManager == null)
            {
                return;
            }

            _gameManager.OnStateChanged -= HandleStateChanged;
            _gameManager.OnSettingsChanged -= SyncSettingsControlsFromManager;
            _gameManager = null;
        }

        #endregion

        #region Input & State Synchronization

        private void OnEscapePressed(InputAction.CallbackContext context)
        {
            BindGameManager();
            if (_gameManager == null)
            {
                return;
            }

            if (_lastStateChangeFrame == Time.frameCount)
            {
                return;
            }

            if (_gameManager.CurrentState == GameState.Playing)
            {
                _gameManager.ChangeState(GameState.Paused);
            }
            else if (_gameManager.CurrentState == GameState.Paused)
            {
                _gameManager.ChangeState(GameState.Playing);
            }
        }

        private void HandleStateChanged(GameState newState)
        {
            _lastStateChangeFrame = Time.frameCount;

            if (_titlePanel != null)
            {
                _titlePanel.SetActive(newState == GameState.Title);
            }

            if (_pausedPanel != null)
            {
                _pausedPanel.SetActive(newState == GameState.Paused);
            }

            if (_settingsPanel != null)
            {
                bool showSettings = (newState == GameState.Settings);
                _settingsPanel.SetActive(showSettings);
                if (showSettings)
                {
                    SyncSettingsControlsFromManager();
                }
            }
        }

        private void SyncSettingsControlsFromManager()
        {
            if (_gameManager == null)
            {
                return;
            }

            _isSyncingSettingsUI = true;

            if (_volumeSlider != null)
            {
                _volumeSlider.SetValueWithoutNotify(_gameManager.MasterVolume);
            }

            UpdateVolumeText(_gameManager.MasterVolume);

            if (_screenShakeToggle != null)
            {
                _screenShakeToggle.SetIsOnWithoutNotify(_gameManager.EnableScreenShake);
            }

            _isSyncingSettingsUI = false;
        }

        #endregion

        #region Panel Construction

        private void BuildAllPanels()
        {
            Transform parent = _targetCanvas.transform;

            Transform existingTitle = parent.Find("TitlePanel");
            if (existingTitle != null) Destroy(existingTitle.gameObject);

            Transform existingPaused = parent.Find("PausedPanel");
            if (existingPaused != null) Destroy(existingPaused.gameObject);

            Transform existingSettings = parent.Find("SettingsPanel");
            if (existingSettings != null) Destroy(existingSettings.gameObject);

            BuildTitlePanel(parent);
            BuildPausedPanel(parent);
            BuildSettingsPanel(parent);
        }

        private void BuildTitlePanel(Transform canvasTransform)
        {
            _titlePanel = CreateFullScreenPanel("TitlePanel", canvasTransform, titleBackdropColor);

            RectTransform contentBox = CreateCenteredContainer("TitleContent", _titlePanel.transform, new Vector2(960f, 680f), Color.clear);

            Text title = CreateText("TitleText", contentBox, gameTitleText, titleFontSize, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(title.rectTransform, new Vector2(0f, 210f), new Vector2(920f, 90f));

            Text subtitle = CreateText("SubtitleText", contentBox, gameSubtitleText, bodyFontSize, FontStyle.Normal, secondaryTextColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(subtitle.rectTransform, new Vector2(0f, 135f), new Vector2(820f, 50f));

            Button startBtn = CreateButton("StartButton", contentBox, startButtonLabel, new Vector2(0f, 15f), standardButtonSize);
            startBtn.onClick.AddListener(OnClickStartGame);

            Button settingsBtn = CreateButton("SettingsButton", contentBox, settingsButtonLabel, new Vector2(0f, -75f), standardButtonSize);
            settingsBtn.onClick.AddListener(OnClickOpenSettings);

            Button quitBtn = CreateButton("QuitButton", contentBox, quitButtonLabel, new Vector2(0f, -165f), standardButtonSize);
            quitBtn.onClick.AddListener(OnClickQuitGame);
        }

        private void BuildPausedPanel(Transform canvasTransform)
        {
            _pausedPanel = CreateFullScreenPanel("PausedPanel", canvasTransform, overlayBackdropColor);

            RectTransform card = CreateCenteredContainer("PausedCard", _pausedPanel.transform, menuCardSize, cardPanelColor);
            AddOutline(card.gameObject, accentColor, 2f);

            Text header = CreateText("PausedHeader", card, pausedTitleText, headerFontSize, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(header.rectTransform, new Vector2(0f, 165f), new Vector2(480f, 65f));

            Button resumeBtn = CreateButton("ResumeButton", card, resumeButtonLabel, new Vector2(0f, 55f), standardButtonSize);
            resumeBtn.onClick.AddListener(OnClickResumeGame);

            Button settingsBtn = CreateButton("PausedSettingsButton", card, settingsButtonLabel, new Vector2(0f, -35f), standardButtonSize);
            settingsBtn.onClick.AddListener(OnClickOpenSettings);

            Button titleBtn = CreateButton("ReturnTitleButton", card, returnTitleButtonLabel, new Vector2(0f, -125f), standardButtonSize);
            titleBtn.onClick.AddListener(OnClickReturnToTitle);
        }

        private void BuildSettingsPanel(Transform canvasTransform)
        {
            _settingsPanel = CreateFullScreenPanel("SettingsPanel", canvasTransform, overlayBackdropColor);

            RectTransform card = CreateCenteredContainer("SettingsCard", _settingsPanel.transform, settingsCardSize, cardPanelColor);
            AddOutline(card.gameObject, accentColor, 2f);

            Text header = CreateText("SettingsHeader", card, settingsTitleText, headerFontSize, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleCenter);
            SetAnchoredBox(header.rectTransform, new Vector2(0f, 170f), new Vector2(540f, 65f));

            // Volume Control Group
            _volumeValueText = CreateText("VolumeLabel", card, volumeLabelPrefix + " : 80%", bodyFontSize, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleLeft);
            SetAnchoredBox(_volumeValueText.rectTransform, new Vector2(0f, 85f), new Vector2(480f, 40f));

            _volumeSlider = CreateSlider("MasterVolumeSlider", card, new Vector2(0f, 35f), new Vector2(480f, 32f));
            _volumeSlider.minValue = 0f;
            _volumeSlider.maxValue = 1f;
            _volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);

            // Screen Shake Toggle Group
            _screenShakeToggle = CreateToggle("ScreenShakeToggle", card, screenShakeLabelText, new Vector2(0f, -45f), new Vector2(480f, 48f));
            _screenShakeToggle.onValueChanged.AddListener(OnScreenShakeToggleChanged);

            // Close Button
            Button closeBtn = CreateButton("CloseSettingsButton", card, closeSettingsButtonLabel, new Vector2(0f, -155f), standardButtonSize);
            closeBtn.onClick.AddListener(OnClickCloseSettings);
        }

        #endregion

        #region UI Button & Control Callbacks

        private void OnClickStartGame()
        {
            BindGameManager();
            if (_gameManager != null)
            {
                _gameManager.OpenSelectScreen();
            }
        }

        private void OnClickResumeGame()
        {
            BindGameManager();
            if (_gameManager != null)
            {
                _gameManager.ChangeState(GameState.Playing);
            }
        }

        private void OnClickOpenSettings()
        {
            BindGameManager();
            if (_gameManager != null)
            {
                _gameManager.OpenSettings();
            }
        }

        private void OnClickCloseSettings()
        {
            BindGameManager();
            if (_gameManager != null)
            {
                _gameManager.CloseSettings();
            }
        }

        private void OnClickReturnToTitle()
        {
            BindGameManager();
            if (_gameManager != null)
            {
                _gameManager.ReturnToTitle();
            }
        }

        private void OnClickQuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnVolumeSliderChanged(float value)
        {
            UpdateVolumeText(value);
            if (_isSyncingSettingsUI)
            {
                return;
            }

            BindGameManager();
            if (_gameManager != null)
            {
                _gameManager.SetMasterVolume(value);
            }
        }

        private void OnScreenShakeToggleChanged(bool isOn)
        {
            if (_isSyncingSettingsUI)
            {
                return;
            }

            BindGameManager();
            if (_gameManager != null)
            {
                _gameManager.SetScreenShake(isOn);
            }
        }

        private void UpdateVolumeText(float normalizedVolume)
        {
            if (_volumeValueText != null)
            {
                int percent = Mathf.RoundToInt(Mathf.Clamp01(normalizedVolume) * 100f);
                _volumeValueText.text = volumeLabelPrefix + " : " + percent + "%";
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

        private Button CreateButton(string objName, Transform parent, string label, Vector2 anchoredPos, Vector2 size)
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

            ColorBlock colors = btn.colors;
            colors.normalColor = buttonNormalColor;
            colors.highlightedColor = buttonHighlightColor;
            colors.pressedColor = buttonPressedColor;
            colors.selectedColor = buttonHighlightColor;
            colors.colorMultiplier = 1f;
            btn.colors = colors;

            AddOutline(btnObj, accentColor, 1.5f);

            Text labelTxt = CreateText("Label", btnObj.transform, label, bodyFontSize, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleCenter);
            labelTxt.rectTransform.anchorMin = Vector2.zero;
            labelTxt.rectTransform.anchorMax = Vector2.one;
            labelTxt.rectTransform.offsetMin = Vector2.zero;
            labelTxt.rectTransform.offsetMax = Vector2.zero;

            return btn;
        }

        private Slider CreateSlider(string objName, Transform parent, Vector2 anchoredPos, Vector2 size)
        {
            GameObject sliderObj = new GameObject(objName);
            sliderObj.transform.SetParent(parent, false);

            RectTransform rootRt = sliderObj.AddComponent<RectTransform>();
            SetAnchoredBox(rootRt, anchoredPos, size);

            Slider slider = sliderObj.AddComponent<Slider>();

            // Background
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(sliderObj.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = _whiteSprite;
            bgImg.color = buttonPressedColor;

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRt.offsetMin = new Vector2(5f, 0f);
            fillAreaRt.offsetMax = new Vector2(-5f, 0f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.sprite = _whiteSprite;
            fillImg.color = accentColor;

            // Handle Slide Area
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(12f, 0f);
            handleAreaRt.offsetMax = new Vector2(-12f, 0f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleArea.transform, false);
            RectTransform handleRt = handleObj.AddComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(24f, size.y + 8f);
            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.sprite = _whiteSprite;
            handleImg.color = primaryTextColor;

            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;

            return slider;
        }

        private Toggle CreateToggle(string objName, Transform parent, string label, Vector2 anchoredPos, Vector2 size)
        {
            GameObject toggleObj = new GameObject(objName);
            toggleObj.transform.SetParent(parent, false);

            RectTransform rootRt = toggleObj.AddComponent<RectTransform>();
            SetAnchoredBox(rootRt, anchoredPos, size);

            Toggle toggle = toggleObj.AddComponent<Toggle>();

            // Checkbox Background
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(toggleObj.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(0f, 0.5f);
            bgRt.pivot = new Vector2(0f, 0.5f);
            bgRt.anchoredPosition = Vector2.zero;
            bgRt.sizeDelta = new Vector2(36f, 36f);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = _whiteSprite;
            bgImg.color = buttonPressedColor;
            AddOutline(bgObj, accentColor, 1.5f);

            // Checkmark
            GameObject checkObj = new GameObject("Checkmark");
            checkObj.transform.SetParent(bgObj.transform, false);
            RectTransform checkRt = checkObj.AddComponent<RectTransform>();
            checkRt.anchorMin = new Vector2(0.18f, 0.18f);
            checkRt.anchorMax = new Vector2(0.82f, 0.82f);
            checkRt.offsetMin = Vector2.zero;
            checkRt.offsetMax = Vector2.zero;
            Image checkImg = checkObj.AddComponent<Image>();
            checkImg.sprite = _whiteSprite;
            checkImg.color = accentColor;

            // Label
            Text labelTxt = CreateText("Label", toggleObj.transform, label, bodyFontSize, FontStyle.Bold, primaryTextColor, TextAnchor.MiddleLeft);
            labelTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            labelTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            labelTxt.rectTransform.offsetMin = new Vector2(52f, 0f);
            labelTxt.rectTransform.offsetMax = Vector2.zero;

            toggle.targetGraphic = bgImg;
            toggle.graphic = checkImg;

            return toggle;
        }

        private void SetAnchoredBox(RectTransform rt, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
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
