#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeepSeaRoguelike
{
    public static class DeepSeaStep1AutoSetupEditor
    {
        private const string DataFolder = "Assets/Data";

        [MenuItem("DeepSeaRoguelike/1단계 UI 및 GameRoot 자동 세팅 실행")]
        public static void RunStep1AutoSetup()
        {
            SetupEventSystem();
            GameObject gameRoot = SetupGameRoot();
            GameObject canvasObj = SetupMainCanvas();

            Dictionary<string, GameObject> panels = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, Button> buttons = new Dictionary<string, Button>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, Slider> sliders = new Dictionary<string, Slider>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, Toggle> toggles = new Dictionary<string, Toggle>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, Text> texts = new Dictionary<string, Text>(StringComparer.OrdinalIgnoreCase);

            BuildAllUIPanels(canvasObj.transform, panels, buttons, sliders, toggles, texts);

            Component[] rootComponents = gameRoot.GetComponents<Component>();
            for (int i = 0; i < rootComponents.Length; i++)
            {
                Component comp = rootComponents[i];
                if (comp == null || comp is Transform)
                {
                    continue;
                }

                AutoWireSerializedFields(comp, panels, buttons, sliders, toggles, texts);
            }

            SetInitialPanelVisibility(panels);

            EditorUtility.SetDirty(gameRoot);
            EditorUtility.SetDirty(canvasObj);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "1단계 UI & GameRoot 세팅 완료",
                "빈 씬에 EventSystem(New Input System), GameRoot(GameManager / UIManager), MainCanvas 및 모든 UI 패널(Title, Select, HUD, Pause, Settings, Result, GameOver, Upgrade)이 자동 생성 및 연결되었습니다!",
                "확인"
            );
        }

        #region 1. EventSystem, GameRoot, Canvas

        private static void SetupEventSystem()
        {
            EventSystem existing = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            GameObject esObj;
            if (existing != null)
            {
                esObj = existing.gameObject;
            }
            else
            {
                esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
            }

            StandaloneInputModule oldModule = esObj.GetComponent<StandaloneInputModule>();
            if (oldModule != null)
            {
                UnityEngine.Object.DestroyImmediate(oldModule);
            }

            Type inputSystemUiType = FindTypeByName("InputSystemUIInputModule");
            if (inputSystemUiType != null && esObj.GetComponent(inputSystemUiType) == null)
            {
                esObj.AddComponent(inputSystemUiType);
            }
        }

        private static GameObject SetupGameRoot()
        {
            GameObject root = GameObject.Find("GameRoot");
            if (root == null)
            {
                root = new GameObject("GameRoot");
                root.transform.position = Vector3.zero;
            }

            EnsureComponentByName(root, "GameManager");
            EnsureComponentByName(root, "MenuUIManager");
            EnsureComponentByName(root, "GameplayUIManager");

            return root;
        }

        private static GameObject SetupMainCanvas()
        {
            GameObject existingCanvas = GameObject.Find("MainCanvas");
            if (existingCanvas != null)
            {
                UnityEngine.Object.DestroyImmediate(existingCanvas);
            }

            GameObject canvasObj = new GameObject("MainCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            return canvasObj;
        }

        #endregion

        #region 2. Build UI Hierarchy

        private static void BuildAllUIPanels(
            Transform canvasTransform,
            Dictionary<string, GameObject> panels,
            Dictionary<string, Button> buttons,
            Dictionary<string, Slider> sliders,
            Dictionary<string, Toggle> toggles,
            Dictionary<string, Text> texts)
        {
            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (defaultFont == null)
            {
                defaultFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }

            // 1) TitlePanel
            GameObject titlePanel = CreatePanel(canvasTransform, "TitlePanel", new Color(0.03f, 0.08f, 0.16f, 0.94f));
            panels["TitlePanel"] = titlePanel;
            texts["TitleText"] = CreateText(titlePanel.transform, "TitleText", "ABYSSAL DIVER : 심해 탐사 로그라이크", 54, TextAnchor.MiddleCenter, new Vector2(0f, 220f), new Vector2(1100f, 100f), Color.white, defaultFont);
            texts["TitleTotalGoldText"] = CreateText(titlePanel.transform, "TitleTotalGoldText", "보유 골드: 0 G", 28, TextAnchor.MiddleCenter, new Vector2(0f, 130f), new Vector2(600f, 50f), new Color(1f, 0.85f, 0.25f, 1f), defaultFont);
            buttons["StartButton"] = CreateButton(titlePanel.transform, "StartButton", "출격 준비 (START)", new Vector2(0f, 20f), new Vector2(360f, 72f), new Color(0.12f, 0.55f, 0.82f, 1f), defaultFont);
            buttons["TitleUpgradeButton"] = CreateButton(titlePanel.transform, "TitleUpgradeButton", "기체 강화소 (UPGRADE)", new Vector2(0f, -70f), new Vector2(360f, 64f), new Color(0.18f, 0.45f, 0.58f, 1f), defaultFont);
            buttons["TitleSettingsButton"] = CreateButton(titlePanel.transform, "TitleSettingsButton", "환경 설정 (SETTINGS)", new Vector2(0f, -155f), new Vector2(360f, 64f), new Color(0.22f, 0.28f, 0.36f, 1f), defaultFont);
            buttons["QuitButton"] = CreateButton(titlePanel.transform, "QuitButton", "게임 종료 (QUIT)", new Vector2(0f, -240f), new Vector2(360f, 64f), new Color(0.45f, 0.18f, 0.22f, 1f), defaultFont);

            // 2) SelectPanel
            GameObject selectPanel = CreatePanel(canvasTransform, "SelectPanel", new Color(0.04f, 0.10f, 0.19f, 0.95f));
            panels["SelectPanel"] = selectPanel;
            CreateText(selectPanel.transform, "SelectHeader", "잠수정 및 탐험가 편성", 44, TextAnchor.MiddleCenter, new Vector2(0f, 380f), new Vector2(900f, 70f), Color.white, defaultFont);

            texts["SelectedSubNameText"] = CreateText(selectPanel.transform, "SelectedSubNameText", "잠수정: 노틸러스 MK-1", 32, TextAnchor.MiddleCenter, new Vector2(-320f, 250f), new Vector2(560f, 50f), new Color(0.4f, 0.9f, 1f, 1f), defaultFont);
            texts["SelectedSubStatsText"] = CreateText(selectPanel.transform, "SelectedSubStatsText", "속도: 8.5 | 산소: 100 | 내구도: 100 | 적재: 35kg | 한계수심: 150m", 22, TextAnchor.MiddleCenter, new Vector2(-320f, 160f), new Vector2(600f, 110f), Color.white, defaultFont);
            for (int i = 0; i < 5; i++)
            {
                buttons["SubSelectButton_" + i] = CreateButton(selectPanel.transform, "SubSelectButton_" + i, "기체 " + (i + 1), new Vector2(-560f + (i * 120f), 40f), new Vector2(110f, 54f), new Color(0.15f, 0.42f, 0.62f, 1f), defaultFont);
            }
            buttons["PrevSubButton"] = CreateButton(selectPanel.transform, "PrevSubButton", "< 이전 기체", new Vector2(-430f, -35f), new Vector2(180f, 52f), new Color(0.2f, 0.3f, 0.4f, 1f), defaultFont);
            buttons["NextSubButton"] = CreateButton(selectPanel.transform, "NextSubButton", "다음 기체 >", new Vector2(-210f, -35f), new Vector2(180f, 52f), new Color(0.2f, 0.3f, 0.4f, 1f), defaultFont);

            texts["SelectedPilotNameText"] = CreateText(selectPanel.transform, "SelectedPilotNameText", "탐험가: 기관사 한스", 32, TextAnchor.MiddleCenter, new Vector2(340f, 250f), new Vector2(560f, 50f), new Color(1f, 0.85f, 0.35f, 1f), defaultFont);
            texts["SelectedPilotStatsText"] = CreateText(selectPanel.transform, "SelectedPilotStatsText", "무게 페널티 -30% | 산소 절약 +10%", 22, TextAnchor.MiddleCenter, new Vector2(340f, 160f), new Vector2(560f, 110f), Color.white, defaultFont);
            for (int i = 0; i < 3; i++)
            {
                buttons["PilotSelectButton_" + i] = CreateButton(selectPanel.transform, "PilotSelectButton_" + i, "탐험가 " + (i + 1), new Vector2(180f + (i * 160f), 40f), new Vector2(145f, 54f), new Color(0.45f, 0.38f, 0.18f, 1f), defaultFont);
            }
            buttons["PrevPilotButton"] = CreateButton(selectPanel.transform, "PrevPilotButton", "< 이전 탐험가", new Vector2(230f, -35f), new Vector2(180f, 52f), new Color(0.2f, 0.3f, 0.4f, 1f), defaultFont);
            buttons["NextPilotButton"] = CreateButton(selectPanel.transform, "NextPilotButton", "다음 탐험가 >", new Vector2(450f, -35f), new Vector2(180f, 52f), new Color(0.2f, 0.3f, 0.4f, 1f), defaultFont);

            buttons["DiveStartButton"] = CreateButton(selectPanel.transform, "DiveStartButton", "심해 잠수 개시 (DIVE)", new Vector2(0f, -230f), new Vector2(420f, 76f), new Color(0.10f, 0.68f, 0.48f, 1f), defaultFont);
            buttons["SelectBackButton"] = CreateButton(selectPanel.transform, "SelectBackButton", "타이틀로 돌아가기", new Vector2(0f, -325f), new Vector2(280f, 54f), new Color(0.25f, 0.28f, 0.34f, 1f), defaultFont);

            // 3) HUDPanel (Transparent overlay)
            GameObject hudPanel = CreatePanel(canvasTransform, "HUDPanel", new Color(0f, 0f, 0f, 0f));
            panels["HUDPanel"] = hudPanel;
            sliders["OxygenSlider"] = CreateSlider(hudPanel.transform, "OxygenSlider", new Vector2(-720f, 470f), new Vector2(340f, 28f), new Color(0.20f, 0.80f, 1.0f, 1f));
            texts["OxygenText"] = CreateText(hudPanel.transform, "OxygenText", "산소 (O2): 100 / 100", 20, TextAnchor.MiddleLeft, new Vector2(-720f, 502f), new Vector2(340f, 32f), Color.white, defaultFont);

            sliders["DurabilitySlider"] = CreateSlider(hudPanel.transform, "DurabilitySlider", new Vector2(-720f, 405f), new Vector2(340f, 28f), new Color(0.25f, 0.90f, 0.45f, 1f));
            texts["DurabilityText"] = CreateText(hudPanel.transform, "DurabilityText", "선체 내구도: 100 / 100", 20, TextAnchor.MiddleLeft, new Vector2(-720f, 437f), new Vector2(340f, 32f), Color.white, defaultFont);

            sliders["WeightSlider"] = CreateSlider(hudPanel.transform, "WeightSlider", new Vector2(-720f, 340f), new Vector2(340f, 28f), new Color(1.0f, 0.72f, 0.20f, 1f));
            texts["WeightText"] = CreateText(hudPanel.transform, "WeightText", "화물 무게: 0.0 / 35.0 kg", 20, TextAnchor.MiddleLeft, new Vector2(-720f, 372f), new Vector2(340f, 32f), Color.white, defaultFont);

            sliders["SonarCooldownSlider"] = CreateSlider(hudPanel.transform, "SonarCooldownSlider", new Vector2(-720f, 275f), new Vector2(340f, 22f), new Color(0.55f, 0.95f, 0.95f, 1f));
            texts["SonarText"] = CreateText(hudPanel.transform, "SonarText", "음파 탐지 [Space] 준비 완료", 18, TextAnchor.MiddleLeft, new Vector2(-720f, 302f), new Vector2(340f, 28f), new Color(0.7f, 1f, 1f, 1f), defaultFont);

            texts["DepthText"] = CreateText(hudPanel.transform, "DepthText", "현재 수심: 0.0 m (안전: 150m)", 28, TextAnchor.MiddleCenter, new Vector2(0f, 485f), new Vector2(540f, 44f), Color.white, defaultFont);
            texts["WarningText"] = CreateText(hudPanel.transform, "WarningText", "", 26, TextAnchor.MiddleCenter, new Vector2(0f, 430f), new Vector2(680f, 40f), new Color(1f, 0.25f, 0.25f, 1f), defaultFont);
            texts["HudGoldText"] = CreateText(hudPanel.transform, "HudGoldText", "적재 가치: 0 G | 보유: 0 G", 24, TextAnchor.MiddleRight, new Vector2(640f, 485f), new Vector2(460f, 40f), new Color(1f, 0.88f, 0.28f, 1f), defaultFont);
            texts["ControlsHintText"] = CreateText(hudPanel.transform, "ControlsHintText", "[WASD/방향키] 이동  |  [X] 무거운 화물 투하  |  [Space] 음파 탐지  |  보물 싣고 수면(0m) 복귀 시 정산", 18, TextAnchor.MiddleCenter, new Vector2(0f, -505f), new Vector2(1200f, 32f), new Color(0.85f, 0.92f, 0.98f, 0.85f), defaultFont);
            buttons["PauseButton"] = CreateButton(hudPanel.transform, "PauseButton", "일시정지 (ESC)", new Vector2(830f, 425f), new Vector2(180f, 46f), new Color(0.18f, 0.24f, 0.32f, 0.85f), defaultFont);

            // 4) PausePanel
            GameObject pausePanel = CreatePanel(canvasTransform, "PausePanel", new Color(0.02f, 0.05f, 0.10f, 0.86f));
            panels["PausePanel"] = pausePanel;
            CreateText(pausePanel.transform, "PauseTitle", "일시 정지 (PAUSED)", 46, TextAnchor.MiddleCenter, new Vector2(0f, 180f), new Vector2(600f, 70f), Color.white, defaultFont);
            buttons["ResumeButton"] = CreateButton(pausePanel.transform, "ResumeButton", "탐사 계속하기 (RESUME)", new Vector2(0f, 60f), new Vector2(360f, 66f), new Color(0.12f, 0.62f, 0.45f, 1f), defaultFont);
            buttons["PauseSettingsButton"] = CreateButton(pausePanel.transform, "PauseSettingsButton", "환경 설정 (SETTINGS)", new Vector2(0f, -30f), new Vector2(360f, 66f), new Color(0.22f, 0.32f, 0.44f, 1f), defaultFont);
            buttons["PauseTitleButton"] = CreateButton(pausePanel.transform, "PauseTitleButton", "타이틀로 복귀", new Vector2(0f, -120f), new Vector2(360f, 66f), new Color(0.55f, 0.22f, 0.22f, 1f), defaultFont);

            // 5) SettingsPanel
            GameObject settingsPanel = CreatePanel(canvasTransform, "SettingsPanel", new Color(0.03f, 0.07f, 0.14f, 0.95f));
            panels["SettingsPanel"] = settingsPanel;
            CreateText(settingsPanel.transform, "SettingsTitle", "환경 설정 (SETTINGS)", 44, TextAnchor.MiddleCenter, new Vector2(0f, 240f), new Vector2(600f, 70f), Color.white, defaultFont);
            toggles["ScreenShakeToggle"] = CreateToggle(settingsPanel.transform, "ScreenShakeToggle", "피격 시 화면 흔들림 (Screen Shake)", new Vector2(0f, 110f), new Vector2(460f, 48f), defaultFont);
            CreateText(settingsPanel.transform, "VolumeLabel", "전체 음량 (Master Volume)", 24, TextAnchor.MiddleCenter, new Vector2(0f, 35f), new Vector2(400f, 36f), Color.white, defaultFont);
            sliders["MasterVolumeSlider"] = CreateSlider(settingsPanel.transform, "MasterVolumeSlider", new Vector2(0f, -15f), new Vector2(420f, 32f), new Color(0.25f, 0.75f, 0.95f, 1f));
            buttons["SettingsCloseButton"] = CreateButton(settingsPanel.transform, "SettingsCloseButton", "설정 닫기 (CLOSE)", new Vector2(0f, -140f), new Vector2(320f, 64f), new Color(0.20f, 0.48f, 0.72f, 1f), defaultFont);

            // 6) ResultPanel
            GameObject resultPanel = CreatePanel(canvasTransform, "ResultPanel", new Color(0.03f, 0.11f, 0.18f, 0.95f));
            panels["ResultPanel"] = resultPanel;
            CreateText(resultPanel.transform, "ResultHeader", "해수면 귀환 성공! 보물 정산", 46, TextAnchor.MiddleCenter, new Vector2(0f, 300f), new Vector2(850f, 70f), new Color(0.35f, 1f, 0.65f, 1f), defaultFont);
            texts["ResultEarnedGoldText"] = CreateText(resultPanel.transform, "ResultEarnedGoldText", "획득 보물 가치: +0 G", 34, TextAnchor.MiddleCenter, new Vector2(0f, 190f), new Vector2(700f, 54f), new Color(1f, 0.88f, 0.25f, 1f), defaultFont);
            texts["ResultTotalGoldText"] = CreateText(resultPanel.transform, "ResultTotalGoldText", "현재 총 보유 골드: 0 G", 28, TextAnchor.MiddleCenter, new Vector2(0f, 125f), new Vector2(700f, 46f), Color.white, defaultFont);
            texts["ResultDepthText"] = CreateText(resultPanel.transform, "ResultDepthText", "최대 도달 수심: 0.0 m", 24, TextAnchor.MiddleCenter, new Vector2(0f, 70f), new Vector2(700f, 42f), new Color(0.65f, 0.90f, 1f, 1f), defaultFont);

            buttons["ResultUpgradeButton"] = CreateButton(resultPanel.transform, "ResultUpgradeButton", "영구 업그레이드 상점", new Vector2(0f, -40f), new Vector2(380f, 66f), new Color(0.85f, 0.58f, 0.15f, 1f), defaultFont);
            buttons["NextDiveButton"] = CreateButton(resultPanel.transform, "NextDiveButton", "다음 탐사 출격 (NEXT DIVE)", new Vector2(0f, -130f), new Vector2(380f, 66f), new Color(0.12f, 0.66f, 0.48f, 1f), defaultFont);
            buttons["ResultTitleButton"] = CreateButton(resultPanel.transform, "ResultTitleButton", "타이틀 메뉴로", new Vector2(0f, -220f), new Vector2(380f, 60f), new Color(0.24f, 0.28f, 0.35f, 1f), defaultFont);

            // 7) GameOverPanel
            GameObject gameOverPanel = CreatePanel(canvasTransform, "GameOverPanel", new Color(0.14f, 0.03f, 0.05f, 0.95f));
            panels["GameOverPanel"] = gameOverPanel;
            CreateText(gameOverPanel.transform, "GameOverHeader", "탐사 실패 (GAME OVER)", 50, TextAnchor.MiddleCenter, new Vector2(0f, 200f), new Vector2(800f, 75f), new Color(1f, 0.32f, 0.32f, 1f), defaultFont);
            texts["GameOverReasonText"] = CreateText(gameOverPanel.transform, "GameOverReasonText", "산소 고갈 또는 선체 파괴로 귀환하지 못했습니다.", 26, TextAnchor.MiddleCenter, new Vector2(0f, 105f), new Vector2(820f, 50f), Color.white, defaultFont);
            buttons["RetryButton"] = CreateButton(gameOverPanel.transform, "RetryButton", "재출격 (RETRY)", new Vector2(0f, -10f), new Vector2(360f, 68f), new Color(0.16f, 0.58f, 0.80f, 1f), defaultFont);
            buttons["GameOverTitleButton"] = CreateButton(gameOverPanel.transform, "GameOverTitleButton", "타이틀로 돌아가기", new Vector2(0f, -105f), new Vector2(360f, 64f), new Color(0.26f, 0.28f, 0.34f, 1f), defaultFont);

            // 8) UpgradePanel
            GameObject upgradePanel = CreatePanel(canvasTransform, "UpgradePanel", new Color(0.04f, 0.09f, 0.16f, 0.96f));
            panels["UpgradePanel"] = upgradePanel;
            CreateText(upgradePanel.transform, "UpgradeHeader", "잠수정 영구 업그레이드 공방", 44, TextAnchor.MiddleCenter, new Vector2(0f, 340f), new Vector2(850f, 70f), new Color(1f, 0.86f, 0.28f, 1f), defaultFont);
            texts["UpgradeGoldText"] = CreateText(upgradePanel.transform, "UpgradeGoldText", "보유 골드: 0 G", 30, TextAnchor.MiddleCenter, new Vector2(0f, 265f), new Vector2(600f, 48f), Color.white, defaultFont);

            buttons["UpgradeOxygenButton"] = CreateButton(upgradePanel.transform, "UpgradeOxygenButton", "산소 탱크 확장 (+20) [100 G]", new Vector2(0f, 150f), new Vector2(540f, 62f), new Color(0.15f, 0.52f, 0.78f, 1f), defaultFont);
            buttons["UpgradeDurabilityButton"] = CreateButton(upgradePanel.transform, "UpgradeDurabilityButton", "선체 장갑 보강 (+25) [100 G]", new Vector2(0f, 65f), new Vector2(540f, 62f), new Color(0.18f, 0.62f, 0.45f, 1f), defaultFont);
            buttons["UpgradeCargoButton"] = CreateButton(upgradePanel.transform, "UpgradeCargoButton", "화물칸 적재량 증설 (+10kg) [120 G]", new Vector2(0f, -20f), new Vector2(540f, 62f), new Color(0.76f, 0.54f, 0.16f, 1f), defaultFont);
            buttons["UpgradeThrustButton"] = CreateButton(upgradePanel.transform, "UpgradeThrustButton", "추진 엔진 출력 강화 (+15%) [120 G]", new Vector2(0f, -105f), new Vector2(540f, 62f), new Color(0.55f, 0.35f, 0.78f, 1f), defaultFont);
            buttons["UpgradeCloseButton"] = CreateButton(upgradePanel.transform, "UpgradeCloseButton", "공방 닫기", new Vector2(0f, -230f), new Vector2(320f, 62f), new Color(0.25f, 0.28f, 0.35f, 1f), defaultFont);
        }

        private static void SetInitialPanelVisibility(Dictionary<string, GameObject> panels)
        {
            foreach (var kvp in panels)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.SetActive(string.Equals(kvp.Key, "TitlePanel", StringComparison.OrdinalIgnoreCase));
                }
            }
        }

        #endregion

        #region 3. Reflection & SerializedObject Auto-Wiring

        private static void AutoWireSerializedFields(
            Component targetComponent,
            Dictionary<string, GameObject> panels,
            Dictionary<string, Button> buttons,
            Dictionary<string, Slider> sliders,
            Dictionary<string, Toggle> toggles,
            Dictionary<string, Text> texts)
        {
            SerializedObject so = new SerializedObject(targetComponent);
            SerializedProperty prop = so.GetIterator();

            SubmarineDataSO[] subAssets = LoadAssetsOfType<SubmarineDataSO>();
            PilotDataSO[] pilotAssets = LoadAssetsOfType<PilotDataSO>();

            bool enterChildren = true;
            while (prop.NextVisible(enterChildren))
            {
                enterChildren = false;
                string nameLower = prop.name.ToLowerInvariant();

                if (prop.isArray && prop.propertyType == SerializedPropertyType.Generic)
                {
                    if (nameLower.Contains("sub") && subAssets.Length > 0)
                    {
                        AssignArray(prop, subAssets);
                    }
                    else if (nameLower.Contains("pilot") && pilotAssets.Length > 0)
                    {
                        AssignArray(prop, pilotAssets);
                    }
                    else if (nameLower.Contains("sub") && nameLower.Contains("btn"))
                    {
                        Button[] subBtns = { buttons["SubSelectButton_0"], buttons["SubSelectButton_1"], buttons["SubSelectButton_2"], buttons["SubSelectButton_3"], buttons["SubSelectButton_4"] };
                        AssignArray(prop, subBtns);
                    }
                    else if (nameLower.Contains("pilot") && nameLower.Contains("btn"))
                    {
                        Button[] pBtns = { buttons["PilotSelectButton_0"], buttons["PilotSelectButton_1"], buttons["PilotSelectButton_2"] };
                        AssignArray(prop, pBtns);
                    }
                    continue;
                }

                if (prop.propertyType != SerializedPropertyType.ObjectReference)
                {
                    continue;
                }

                string typeName = prop.type;

                if (typeName.Contains("GameObject"))
                {
                    GameObject matchedPanel = MatchPanel(nameLower, panels);
                    if (matchedPanel != null)
                    {
                        prop.objectReferenceValue = matchedPanel;
                    }
                }
                else if (typeName.Contains("Button"))
                {
                    Button matchedBtn = MatchButton(nameLower, buttons);
                    if (matchedBtn != null)
                    {
                        prop.objectReferenceValue = matchedBtn;
                    }
                }
                else if (typeName.Contains("Slider"))
                {
                    Slider matchedSlider = MatchSlider(nameLower, sliders);
                    if (matchedSlider != null)
                    {
                        prop.objectReferenceValue = matchedSlider;
                    }
                }
                else if (typeName.Contains("Toggle"))
                {
                    if (nameLower.Contains("shake"))
                    {
                        prop.objectReferenceValue = toggles["ScreenShakeToggle"];
                    }
                }
                else if (typeName.Contains("Text"))
                {
                    Text matchedText = MatchText(nameLower, texts);
                    if (matchedText != null)
                    {
                        prop.objectReferenceValue = matchedText;
                    }
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(targetComponent);
        }

        private static GameObject MatchPanel(string nameLower, Dictionary<string, GameObject> panels)
        {
            if (nameLower.Contains("title")) return panels["TitlePanel"];
            if (nameLower.Contains("select")) return panels["SelectPanel"];
            if (nameLower.Contains("hud") || nameLower.Contains("play")) return panels["HUDPanel"];
            if (nameLower.Contains("pause")) return panels["PausePanel"];
            if (nameLower.Contains("setting") || nameLower.Contains("option")) return panels["SettingsPanel"];
            if (nameLower.Contains("result") || nameLower.Contains("clear")) return panels["ResultPanel"];
            if (nameLower.Contains("gameover") || nameLower.Contains("fail")) return panels["GameOverPanel"];
            if (nameLower.Contains("upgrade") || nameLower.Contains("shop")) return panels["UpgradePanel"];
            return null;
        }

        private static Button MatchButton(string nameLower, Dictionary<string, Button> buttons)
        {
            if (nameLower.Contains("dive") || nameLower.Contains("launch")) return buttons["DiveStartButton"];
            if (nameLower.Contains("start")) return buttons["StartButton"];
            if (nameLower.Contains("resume") || nameLower.Contains("continue")) return buttons["ResumeButton"];
            if (nameLower.Contains("retry") || nameLower.Contains("restart")) return buttons["RetryButton"];
            if (nameLower.Contains("next")) return buttons["NextDiveButton"];
            if (nameLower.Contains("pause") && nameLower.Contains("title")) return buttons["PauseTitleButton"];
            if (nameLower.Contains("result") && nameLower.Contains("title")) return buttons["ResultTitleButton"];
            if (nameLower.Contains("gameover") && nameLower.Contains("title")) return buttons["GameOverTitleButton"];
            if (nameLower.Contains("title")) return buttons["ResultTitleButton"];
            if (nameLower.Contains("pause") && nameLower.Contains("setting")) return buttons["PauseSettingsButton"];
            if (nameLower.Contains("setting")) return buttons["TitleSettingsButton"];
            if (nameLower.Contains("pause")) return buttons["PauseButton"];
            if (nameLower.Contains("quit") || nameLower.Contains("exit")) return buttons["QuitButton"];

            if (nameLower.Contains("prev") && nameLower.Contains("sub")) return buttons["PrevSubButton"];
            if (nameLower.Contains("next") && nameLower.Contains("sub")) return buttons["NextSubButton"];
            if (nameLower.Contains("prev") && nameLower.Contains("pilot")) return buttons["PrevPilotButton"];
            if (nameLower.Contains("next") && nameLower.Contains("pilot")) return buttons["NextPilotButton"];

            if (nameLower.Contains("oxy")) return buttons["UpgradeOxygenButton"];
            if (nameLower.Contains("durability") || nameLower.Contains("hull") || nameLower.Contains("hp")) return buttons["UpgradeDurabilityButton"];
            if (nameLower.Contains("cargo") || nameLower.Contains("weight")) return buttons["UpgradeCargoButton"];
            if (nameLower.Contains("thrust") || nameLower.Contains("speed")) return buttons["UpgradeThrustButton"];
            if (nameLower.Contains("upgrade") && nameLower.Contains("close")) return buttons["UpgradeCloseButton"];
            if (nameLower.Contains("upgrade")) return buttons["ResultUpgradeButton"];
            if (nameLower.Contains("close") || nameLower.Contains("back")) return buttons["SettingsCloseButton"];

            return null;
        }

        private static Slider MatchSlider(string nameLower, Dictionary<string, Slider> sliders)
        {
            if (nameLower.Contains("oxy")) return sliders["OxygenSlider"];
            if (nameLower.Contains("durability") || nameLower.Contains("hull") || nameLower.Contains("hp")) return sliders["DurabilitySlider"];
            if (nameLower.Contains("weight") || nameLower.Contains("cargo")) return sliders["WeightSlider"];
            if (nameLower.Contains("sonar")) return sliders["SonarCooldownSlider"];
            if (nameLower.Contains("vol") || nameLower.Contains("bgm") || nameLower.Contains("sfx")) return sliders["MasterVolumeSlider"];
            return null;
        }

        private static Text MatchText(string nameLower, Dictionary<string, Text> texts)
        {
            if (nameLower.Contains("oxy")) return texts["OxygenText"];
            if (nameLower.Contains("durability") || nameLower.Contains("hull") || nameLower.Contains("hp")) return texts["DurabilityText"];
            if (nameLower.Contains("weight") || nameLower.Contains("cargo")) return texts["WeightText"];
            if (nameLower.Contains("sonar")) return texts["SonarText"];
            if (nameLower.Contains("warn")) return texts["WarningText"];
            if (nameLower.Contains("reason")) return texts["GameOverReasonText"];
            if (nameLower.Contains("result") && nameLower.Contains("depth")) return texts["ResultDepthText"];
            if (nameLower.Contains("depth")) return texts["DepthText"];
            if (nameLower.Contains("earn") || (nameLower.Contains("result") && nameLower.Contains("gold"))) return texts["ResultEarnedGoldText"];
            if (nameLower.Contains("upgrade") && nameLower.Contains("gold")) return texts["UpgradeGoldText"];
            if (nameLower.Contains("hud") && nameLower.Contains("gold")) return texts["HudGoldText"];
            if (nameLower.Contains("gold")) return texts["TitleTotalGoldText"];
            if (nameLower.Contains("sub") && nameLower.Contains("stat")) return texts["SelectedSubStatsText"];
            if (nameLower.Contains("sub")) return texts["SelectedSubNameText"];
            if (nameLower.Contains("pilot") && nameLower.Contains("stat")) return texts["SelectedPilotStatsText"];
            if (nameLower.Contains("pilot")) return texts["SelectedPilotNameText"];
            return null;
        }

        private static void AssignArray(SerializedProperty arrayProp, UnityEngine.Object[] items)
        {
            arrayProp.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static T[] LoadAssetsOfType<T>() where T : UnityEngine.Object
        {
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { DataFolder });
            Array.Sort(guids);
            List<T> list = new List<T>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                {
                    list.Add(asset);
                }
            }
            return list.ToArray();
        }

        private static Type FindTypeByName(string typeName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type[] types = assemblies[i].GetTypes();
                for (int j = 0; j < types.Length; j++)
                {
                    if (string.Equals(types[j].Name, typeName, StringComparison.Ordinal))
                    {
                        return types[j];
                    }
                }
            }
            return null;
        }

        private static void EnsureComponentByName(GameObject target, string typeName)
        {
            Type t = FindTypeByName(typeName);
            if (t != null && target.GetComponent(t) == null)
            {
                target.AddComponent(t);
            }
        }

        #endregion

        #region 4. uGUI Factory Helpers

        private static GameObject CreatePanel(Transform parent, string name, Color bgColor)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);

            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = panel.AddComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = bgColor.a > 0.01f;

            return panel;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            TextAnchor alignment,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color,
            Font font)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Text txt = obj.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;

            return txt;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color bgColor,
            Font font)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            Text txt = txtObj.AddComponent<Text>();
            txt.text = label;
            txt.font = font;
            txt.fontSize = 22;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.raycastTarget = false;

            return btn;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 anchoredPos, Vector2 sizeDelta, Color fillColor)
        {
            GameObject sliderObj = new GameObject(name);
            sliderObj.transform.SetParent(parent, false);

            RectTransform rt = sliderObj.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(sliderObj.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.10f, 0.14f, 0.20f, 0.90f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(4f, 4f);
            faRt.offsetMax = new Vector2(-4f, -4f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.color = fillColor;

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.interactable = false;

            return slider;
        }

        private static Toggle CreateToggle(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 sizeDelta, Font font)
        {
            GameObject toggleObj = new GameObject(name);
            toggleObj.transform.SetParent(parent, false);

            RectTransform rt = toggleObj.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            GameObject boxObj = new GameObject("Background");
            boxObj.transform.SetParent(toggleObj.transform, false);
            RectTransform boxRt = boxObj.AddComponent<RectTransform>();
            boxRt.anchoredPosition = new Vector2(-180f, 0f);
            boxRt.sizeDelta = new Vector2(36f, 36f);
            Image boxImg = boxObj.AddComponent<Image>();
            boxImg.color = new Color(0.18f, 0.25f, 0.35f, 1f);

            GameObject checkObj = new GameObject("Checkmark");
            checkObj.transform.SetParent(boxObj.transform, false);
            RectTransform chkRt = checkObj.AddComponent<RectTransform>();
            chkRt.anchorMin = new Vector2(0.15f, 0.15f);
            chkRt.anchorMax = new Vector2(0.85f, 0.85f);
            chkRt.offsetMin = Vector2.zero;
            chkRt.offsetMax = Vector2.zero;
            Image chkImg = checkObj.AddComponent<Image>();
            chkImg.color = new Color(0.25f, 0.88f, 0.55f, 1f);

            Toggle toggle = toggleObj.AddComponent<Toggle>();
            toggle.targetGraphic = boxImg;
            toggle.graphic = chkImg;
            toggle.isOn = true;

            CreateText(toggleObj.transform, "Label", label, 24, TextAnchor.MiddleLeft, new Vector2(40f, 0f), new Vector2(380f, 44f), Color.white, font);

            return toggle;
        }

        #endregion
    }
}
#endif
