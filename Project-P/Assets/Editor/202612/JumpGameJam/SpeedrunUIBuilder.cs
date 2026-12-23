#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class SpeedrunUIBuilder
{
    private static Font _defaultFont;

    public static void BuildAllUI(SpeedrunGameManager gm)
    {
        if (gm == null)
        {
            Debug.LogError("[SpeedrunUIBuilder] SpeedrunGameManager 참조가 null입니다.");
            return;
        }

        _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject oldCanvas = GameObject.Find("SpeedrunCanvas");
        if (oldCanvas != null)
        {
            Object.DestroyImmediate(oldCanvas);
        }

        GameObject oldEventSystem = GameObject.Find("EventSystem");
        if (oldEventSystem != null)
        {
            Object.DestroyImmediate(oldEventSystem);
        }

        GameObject canvasObj = new GameObject("SpeedrunCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject eventSystemObj = new GameObject("EventSystem");
        eventSystemObj.AddComponent<EventSystem>();
        eventSystemObj.AddComponent<InputSystemUIInputModule>();

        Transform root = canvasObj.transform;

        // 1. TitlePanel
        GameObject titlePanel = CreatePanel(root, "TitlePanel", new Color(0.05f, 0.07f, 0.14f, 0.94f));
        CreateText(titlePanel.transform, "TitleText", "DIMENSION BREAKER 90°", 68, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), new Vector2(1200f, 120f), Color.cyan);
        CreateText(titlePanel.transform, "SubTitleText", "90도 차원 회전 가속 스피드런", 28, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 105f), new Vector2(900f, 60f), new Color(0.8f, 0.9f, 1f));
        CreateButton(titlePanel.transform, "StartButton", "게임 시작", new Vector2(0f, -10f), new Vector2(340f, 68f),
            new Color(0.15f, 0.55f, 0.9f), gm.OnClickStartGame);
        CreateButton(titlePanel.transform, "SettingsButton", "설정", new Vector2(0f, -95f), new Vector2(340f, 68f),
            new Color(0.25f, 0.32f, 0.45f), gm.OnClickOpenSettings);
        CreateButton(titlePanel.transform, "LeaderboardButton", "최고 스코어", new Vector2(0f, -180f), new Vector2(340f, 68f),
            new Color(0.25f, 0.32f, 0.45f), gm.OnClickOpenLeaderboard);

        // 2. SettingsPanel
        GameObject settingsPanel = CreatePanel(root, "SettingsPanel", new Color(0.06f, 0.08f, 0.16f, 0.96f));
        CreateText(settingsPanel.transform, "SettingsHeader", "환경 설정", 52, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 210f), new Vector2(800f, 90f), Color.white);
        CreateText(settingsPanel.transform, "ZoomLabel", "카메라 줌 배율 (0.7 ~ 1.4)", 28, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 105f), new Vector2(600f, 50f), Color.white);
        Slider zoomSlider = CreateSlider(settingsPanel.transform, "ZoomSlider", new Vector2(0f, 50f), new Vector2(460f, 36f), 0.7f, 1.4f, 1.0f);
        Toggle shakeToggle = CreateToggle(settingsPanel.transform, "ShakeToggle", "카메라 쉐이크 연출 활성화", new Vector2(0f, -35f), new Vector2(460f, 48f), true);
        CreateButton(settingsPanel.transform, "SettingsBackButton", "돌아가기", new Vector2(0f, -160f), new Vector2(320f, 64f),
            new Color(0.3f, 0.38f, 0.5f), gm.OnClickBackToTitle);

        // 3. LeaderboardPanel
        GameObject leaderboardPanel = CreatePanel(root, "LeaderboardPanel", new Color(0.06f, 0.08f, 0.16f, 0.96f));
        CreateText(leaderboardPanel.transform, "LeaderboardHeader", "최고 스코어 TOP 5", 52, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 240f), new Vector2(900f, 90f), Color.yellow);
        Text leaderboardListText = CreateText(leaderboardPanel.transform, "LeaderboardListText", "1. --- 0 pts", 30, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(950f, 320f), Color.white);
        CreateButton(leaderboardPanel.transform, "LeaderboardBackButton", "돌아가기", new Vector2(0f, -210f), new Vector2(320f, 64f),
            new Color(0.3f, 0.38f, 0.5f), gm.OnClickBackToTitle);

        // 4. NarrationPanel
        GameObject narrationPanel = CreatePanel(root, "NarrationPanel", new Color(0.02f, 0.03f, 0.07f, 0.98f));
        Text narrationText = CreateText(narrationPanel.transform, "NarrationText",
            "균열된 차원의 경계선... 중력을 비틀어 끝없는 심연을 돌파하라.", 36, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 160f), Color.white);

        // 5. TutorialPanel
        GameObject tutorialPanel = CreatePanel(root, "TutorialPanel", new Color(0.04f, 0.06f, 0.12f, 0.88f));
        CreateText(tutorialPanel.transform, "TutorialHeader", "차원 조작 가이드", 48, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 175f), new Vector2(1000f, 80f), Color.cyan);
        CreateText(tutorialPanel.transform, "TutorialBody",
            "[← / →] 가속 이동    |    [Space] 점프" + 
            "[↑] 시계 방향 90° 회전 (벽 → 바닥)" + 
            "[↓] 반시계 방향 90° 회전 (절벽 → 바닥)" + 
            "목표: 적 머리 밟기 콤보와 최단 시간으로 차원 게이트에 도달하라!" +
            "※ 화살표 키(← ↑ ↓ →) 중 하나를 누르면 즉시 출발합니다.", 28, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1250f, 300f), Color.white);

        // 6. HudPanel (투명 오버레이, 좌상단 정보 배치)
        GameObject hudPanel = CreatePanel(root, "HudPanel", new Color(0f, 0f, 0f, 0f));
        Image hudBg = hudPanel.GetComponent<Image>();
        if (hudBg != null) hudBg.raycastTarget = false;

        Text hudLivesText = CreateText(hudPanel.transform, "HudLivesText", "생명: ♥♥♥", 30, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(260f, -45f), new Vector2(440f, 48f), new Color(1f, 0.4f, 0.45f));
        Text hudSpeedText = CreateText(hudPanel.transform, "HudSpeedText", "속도: 0.0 m/s (0%)", 26, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(260f, -92f), new Vector2(440f, 44f), Color.white);
        Text hudTimerText = CreateText(hudPanel.transform, "HudTimerText", "시간: 00.00s", 26, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(260f, -136f), new Vector2(440f, 44f), Color.cyan);
        Text hudComboText = CreateText(hudPanel.transform, "HudComboText", "콤보: 0x", 26, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(260f, -180f), new Vector2(440f, 44f), Color.yellow);

        // 7. PausePanel
        GameObject pausePanel = CreatePanel(root, "PausePanel", new Color(0.04f, 0.06f, 0.12f, 0.88f));
        CreateText(pausePanel.transform, "PauseHeader", "일시 정지", 54, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(800f, 90f), Color.white);
        CreateText(pausePanel.transform, "PauseGuideText", "[ESC] 계속하기    |    [R] 처음부터 다시 시작", 28, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(900f, 70f), new Color(0.85f, 0.92f, 1f));
        CreateButton(pausePanel.transform, "PauseToTitleButton", "타이틀로", new Vector2(0f, -90f), new Vector2(320f, 64f),
            new Color(0.3f, 0.38f, 0.5f), gm.OnClickBackToTitle);

        // 8. GameOverPanel
        GameObject gameOverPanel = CreatePanel(root, "GameOverPanel", new Color(0.14f, 0.03f, 0.05f, 0.92f));
        CreateText(gameOverPanel.transform, "GameOverHeader", "GAME OVER", 68, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(900f, 110f), new Color(1f, 0.35f, 0.35f));
        CreateText(gameOverPanel.transform, "GameOverSubText", "차원 붕괴로 생명이 모두 소진되었습니다. ([R] 키로 즉시 재도전)", 26, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 25f), new Vector2(1050f, 60f), Color.white);
        CreateButton(gameOverPanel.transform, "GameOverToTitleButton", "타이틀로", new Vector2(0f, -95f), new Vector2(320f, 64f),
            new Color(0.35f, 0.25f, 0.3f), gm.OnClickBackToTitle);

        // 9. VictoryPanel
        GameObject victoryPanel = CreatePanel(root, "VictoryPanel", new Color(0.04f, 0.12f, 0.1f, 0.94f));
        CreateText(victoryPanel.transform, "VictoryHeader", "DIMENSION CLEARED!", 60, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1000f, 100f), new Color(0.35f, 1f, 0.65f));
        Text finalScoreText = CreateText(victoryPanel.transform, "FinalScoreText", "최종 점수: 0 pts", 34, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(1000f, 110f), Color.white);
        InputField playerNameInput = CreateInputField(victoryPanel.transform, "PlayerNameInput", "이니셜 입력 (예: RUNNER)",
            new Vector2(0f, -5f), new Vector2(420f, 60f));
        CreateButton(victoryPanel.transform, "SubmitScoreButton", "점수 등록", new Vector2(0f, -95f), new Vector2(320f, 64f),
            new Color(0.15f, 0.68f, 0.45f), gm.OnClickSubmitScore);
        CreateButton(victoryPanel.transform, "VictoryToTitleButton", "타이틀로", new Vector2(0f, -175f), new Vector2(320f, 64f),
            new Color(0.25f, 0.35f, 0.42f), gm.OnClickBackToTitle);

        // 패널 초기 활성 상태 설정
        titlePanel.SetActive(true);
        settingsPanel.SetActive(false);
        leaderboardPanel.SetActive(false);
        narrationPanel.SetActive(false);
        tutorialPanel.SetActive(false);
        hudPanel.SetActive(false);
        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);

        // SpeedrunGameManager 필드 자동 연결
        gm.titlePanel = titlePanel;
        gm.settingsPanel = settingsPanel;
        gm.leaderboardPanel = leaderboardPanel;
        gm.narrationPanel = narrationPanel;
        gm.tutorialPanel = tutorialPanel;
        gm.hudPanel = hudPanel;
        gm.pausePanel = pausePanel;
        gm.gameOverPanel = gameOverPanel;
        gm.victoryPanel = victoryPanel;

        gm.narrationText = narrationText;
        gm.hudLivesText = hudLivesText;
        gm.hudSpeedText = hudSpeedText;
        gm.hudTimerText = hudTimerText;
        gm.hudComboText = hudComboText;
        gm.leaderboardListText = leaderboardListText;
        gm.finalScoreText = finalScoreText;
        gm.playerNameInput = playerNameInput;

        gm.zoomSlider = zoomSlider;
        gm.shakeToggle = shakeToggle;

        EditorUtility.SetDirty(gm);
        Undo.RegisterCreatedObjectUndo(canvasObj, "Build Speedrun UI");
        Undo.RegisterCreatedObjectUndo(eventSystemObj, "Build Speedrun EventSystem");
    }

    private static GameObject CreatePanel(Transform parent, string name, Color bgColor)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);

        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image img = panel.AddComponent<Image>();
        img.color = bgColor;

        return panel;
    }

    private static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor alignment,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Text text = obj.AddComponent<Text>();
        text.font = _defaultFont;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size,
        Color bgColor, UnityAction onClickAction)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);

        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;

        if (onClickAction != null)
        {
            UnityEventTools.AddPersistentListener(btn.onClick, onClickAction);
        }

        CreateText(btnObj.transform, "Label", label, 28, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);

        return btn;
    }

    private static InputField CreateInputField(Transform parent, string name, string placeholderText, Vector2 anchoredPos, Vector2 size)
    {
        GameObject inputObj = new GameObject(name);
        inputObj.transform.SetParent(parent, false);

        RectTransform rect = inputObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Image bg = inputObj.AddComponent<Image>();
        bg.color = new Color(0.12f, 0.16f, 0.24f, 1f);

        InputField inputField = inputObj.AddComponent<InputField>();

        Text placeholder = CreateText(inputObj.transform, "Placeholder", placeholderText, 24, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20f, -10f), new Color(0.6f, 0.65f, 0.75f));

        Text textComp = CreateText(inputObj.transform, "Text", "", 26, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20f, -10f), Color.white);
        textComp.supportRichText = false;

        inputField.textComponent = textComp;
        inputField.placeholder = placeholder;
        inputField.characterLimit = 12;

        return inputField;
    }

    private static Slider CreateSlider(Transform parent, string name, Vector2 anchoredPos, Vector2 size, float minVal, float maxVal, float defaultVal)
    {
        GameObject sliderObj = new GameObject(name);
        sliderObj.transform.SetParent(parent, false);

        RectTransform rect = sliderObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.25f);
        bgRect.anchorMax = new Vector2(1f, 0.75f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.2f, 0.25f, 0.35f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
        fillAreaRect.offsetMin = Vector2.zero;
        fillAreaRect.offsetMax = Vector2.zero;

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.color = Color.cyan;

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform handleAreaRect = handleArea.AddComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = Vector2.zero;
        handleAreaRect.offsetMax = Vector2.zero;

        GameObject handleObj = new GameObject("Handle");
        handleObj.transform.SetParent(handleArea.transform, false);
        RectTransform handleRect = handleObj.AddComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(28f, 36f);
        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.color = Color.white;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = minVal;
        slider.maxValue = maxVal;
        slider.value = defaultVal;

        return slider;
    }

    private static Toggle CreateToggle(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, bool defaultOn)
    {
        GameObject toggleObj = new GameObject(name);
        toggleObj.transform.SetParent(parent, false);

        RectTransform rect = toggleObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(toggleObj.transform, false);
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.5f);
        bgRect.anchorMax = new Vector2(0f, 0.5f);
        bgRect.anchoredPosition = new Vector2(24f, 0f);
        bgRect.sizeDelta = new Vector2(36f, 36f);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.2f, 0.25f, 0.35f);

        GameObject checkObj = new GameObject("Checkmark");
        checkObj.transform.SetParent(bgObj.transform, false);
        RectTransform checkRect = checkObj.AddComponent<RectTransform>();
        checkRect.anchorMin = new Vector2(0.15f, 0.15f);
        checkRect.anchorMax = new Vector2(0.85f, 0.85f);
        checkRect.offsetMin = Vector2.zero;
        checkRect.offsetMax = Vector2.zero;
        Image checkImg = checkObj.AddComponent<Image>();
        checkImg.color = Color.cyan;

        CreateText(toggleObj.transform, "Label", label, 26, TextAnchor.MiddleLeft,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(30f, 0f), new Vector2(-60f, 0f), Color.white);

        Toggle toggle = toggleObj.AddComponent<Toggle>();
        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;
        toggle.isOn = defaultOn;

        return toggle;
    }
}
#endif
