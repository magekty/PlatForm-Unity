using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ModAlienFlow : MonoBehaviour
{
    private Canvas _canvas;

    private GameObject _titlePanel;
    private GameObject _hudPanel;
    private GameObject _pausePanel;
    private GameObject _gameOverPanel;

    private Text _timerText;
    private Text _objectiveText;
    private Text _gameOverTitleText;
    private Text _gameOverReasonText;

    private static readonly string[] EntityPrefixes = new string[]
    {
        "alien_player",
        "alien_monster",
        "alien_wall",
        "alien_gen",
        "alien_exit",
        "alien_vent",
        "alien_pod",
        "alien_decoy",
        "alien_proj"
    };

    private void OnEnable()
    {
        EventBus.Subscribe<EvtGameOver>(OnGameOver);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<EvtGameOver>(OnGameOver);
    }

    private void Start()
    {
        BuildUI();
        ShowTitleScreen();
    }

    private void Update()
    {
        if (GameCore.Instance == null) return;

        Keyboard kb = Keyboard.current;

        if (GameCore.Instance.State == GameState.Title)
        {
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            {
                StartGame();
            }
            return;
        }

        if (GameCore.Instance.State == GameState.GameOver)
        {
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame))
            {
                StartGame();
            }
            return;
        }

        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (GameCore.Instance.State == GameState.Play)
            {
                PauseGame();
                return;
            }
            else if (GameCore.Instance.State == GameState.Pause)
            {
                ResumeGame();
                return;
            }
        }

        if (GameCore.Instance.State != GameState.Play) return;

        GameData.TimeRemaining -= GameCore.Instance.Dt;
        if (GameData.TimeRemaining <= 0f)
        {
            GameData.TimeRemaining = 0f;
            UpdateHudDisplay();
            EventBus.Publish(new EvtGameOver
            {
                isVictory = false,
                reason = "산소 고갈 - 180초 제한 시간 초과"
            });
            return;
        }

        UpdateHudDisplay();
    }

    private void BuildUI()
    {
        if (GameCore.Instance == null) return;

        _canvas = GameCore.Instance.CreateCanvas("Canvas_ModAlienFlow", 100);

        // 1. Title Panel
        _titlePanel = CreateOverlayPanel(_canvas.transform, "TitlePanel", new Color(0.02f, 0.04f, 0.07f, 0.94f));

        Text titleHeader = GameCore.Instance.CreateText(
            _titlePanel.transform,
            "XENO TRACKER : 3분의 심해 정거장 탈출",
            48,
            TextAnchor.MiddleCenter,
            new Color(0.15f, 0.95f, 0.72f, 1f)
        );
        SetRect(titleHeader.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1200f, 90f));

        string briefing =
            "심해 연구 정거장이 미확인 에일리언에게 점령당했습니다." +
            "제한 시간 180초 내에 격벽 발전기 3기를 모두 수리하고 에어록으로 탈출하십시오." +
            "[WASD] 이동   |   [Space / 좌클릭] EMP 플레어 · 무기 발사   |   [E] 발전기 수리   |   [ESC] 일시정지";

        Text briefingText = GameCore.Instance.CreateText(
            _titlePanel.transform,
            briefing,
            24,
            TextAnchor.MiddleCenter,
            new Color(0.82f, 0.90f, 0.95f, 1f)
        );
        SetRect(briefingText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1100f, 180f));

        Button startBtn = GameCore.Instance.CreateButton(_titlePanel.transform, "작전 개시 (ENTER)", StartGame);
        SetRect(startBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(320f, 64f));

        // 2. Top-Center HUD Panel
        _hudPanel = new GameObject("HudPanel");
        _hudPanel.transform.SetParent(_canvas.transform, false);
        RectTransform hudRt = _hudPanel.AddComponent<RectTransform>();
        hudRt.anchorMin = Vector2.zero;
        hudRt.anchorMax = Vector2.one;
        hudRt.offsetMin = Vector2.zero;
        hudRt.offsetMax = Vector2.zero;

        _timerText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "03:00.0",
            36,
            TextAnchor.MiddleCenter,
            new Color(0.20f, 1f, 0.78f, 1f)
        );
        SetRect(_timerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(400f, 50f));

        _objectiveText = GameCore.Instance.CreateText(
            _hudPanel.transform,
            "발전기 수리: 0 / 3",
            22,
            TextAnchor.MiddleCenter,
            new Color(0.85f, 0.92f, 0.98f, 1f)
        );
        SetRect(_objectiveText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(560f, 40f));

        // 3. Pause Panel
        _pausePanel = CreateOverlayPanel(_canvas.transform, "PausePanel", new Color(0.02f, 0.03f, 0.06f, 0.84f));

        Text pauseTitle = GameCore.Instance.CreateText(
            _pausePanel.transform,
            "작전 일시정지 (PAUSED)",
            42,
            TextAnchor.MiddleCenter,
            Color.white
        );
        SetRect(pauseTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(700f, 70f));

        Button resumeBtn = GameCore.Instance.CreateButton(_pausePanel.transform, "작전 재개 (ESC)", ResumeGame);
        SetRect(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(300f, 60f));

        Button pauseToTitleBtn = GameCore.Instance.CreateButton(_pausePanel.transform, "타이틀로 복귀", ShowTitleScreen);
        SetRect(pauseToTitleBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(300f, 60f));

        // 4. GameOver Panel
        _gameOverPanel = CreateOverlayPanel(_canvas.transform, "GameOverPanel", new Color(0.03f, 0.02f, 0.04f, 0.92f));

        _gameOverTitleText = GameCore.Instance.CreateText(
            _gameOverPanel.transform,
            "MISSION FAILED",
            50,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.25f, 0.35f, 1f)
        );
        SetRect(_gameOverTitleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(900f, 80f));

        _gameOverReasonText = GameCore.Instance.CreateText(
            _gameOverPanel.transform,
            "",
            26,
            TextAnchor.MiddleCenter,
            new Color(0.90f, 0.92f, 0.96f, 1f)
        );
        SetRect(_gameOverReasonText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 35f), new Vector2(1000f, 80f));

        Button retryBtn = GameCore.Instance.CreateButton(_gameOverPanel.transform, "재출격 (R / ENTER)", StartGame);
        SetRect(retryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-170f, -90f), new Vector2(300f, 62f));

        Button endToTitleBtn = GameCore.Instance.CreateButton(_gameOverPanel.transform, "타이틀 화면", ShowTitleScreen);
        SetRect(endToTitleBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(170f, -90f), new Vector2(300f, 62f));
    }

    private GameObject CreateOverlayPanel(Transform parent, string name, Color bgColor)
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

        return panel;
    }

    private void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
    }

    public void ShowTitleScreen()
    {
        CleanupStageEntities();
        GameData.Reset();

        if (GameCore.Instance != null)
        {
            GameCore.Instance.SetState(GameState.Title);
        }

        SetPanelStates(title: true, hud: false, pause: false, gameOver: false);
    }

    public void StartGame()
    {
        CleanupStageEntities();
        GameData.Reset();

        if (GameCore.Instance != null)
        {
            GameCore.Instance.SetState(GameState.Play);
        }

        SetPanelStates(title: false, hud: true, pause: false, gameOver: false);
        UpdateHudDisplay();

        EventBus.Publish(new EvtStartStage());
    }

    public void PauseGame()
    {
        if (GameCore.Instance == null || GameCore.Instance.State != GameState.Play) return;

        GameCore.Instance.SetState(GameState.Pause);
        SetPanelStates(title: false, hud: true, pause: true, gameOver: false);
    }

    public void ResumeGame()
    {
        if (GameCore.Instance == null || GameCore.Instance.State != GameState.Pause) return;

        GameCore.Instance.SetState(GameState.Play);
        SetPanelStates(title: false, hud: true, pause: false, gameOver: false);
    }

    private void OnGameOver(EvtGameOver evt)
    {
        if (GameCore.Instance == null || GameCore.Instance.State == GameState.GameOver) return;

        GameData.IsVictory = evt.isVictory;
        GameCore.Instance.SetState(GameState.GameOver);

        if (evt.isVictory)
        {
            _gameOverTitleText.text = "ESCAPE SUCCESSFUL";
            _gameOverTitleText.color = new Color(0.18f, 0.98f, 0.68f, 1f);
            float elapsed = Mathf.Max(0f, GameData.MaxTime - GameData.TimeRemaining);
            _gameOverReasonText.text = string.IsNullOrEmpty(evt.reason)
                ? $"심해 정거장 탈출 완료 (소요 시간: {elapsed:F1}초)"
                : $"{evt.reason} (잔여 시간: {GameData.TimeRemaining:F1}초)";
        }
        else
        {
            _gameOverTitleText.text = "SIGNAL LOST";
            _gameOverTitleText.color = new Color(1f, 0.25f, 0.35f, 1f);
            _gameOverReasonText.text = string.IsNullOrEmpty(evt.reason)
                ? "작전 실패 - 정거장 내부에서 생체 신호가 소실되었습니다."
                : evt.reason;
        }

        SetPanelStates(title: false, hud: false, pause: false, gameOver: true);
    }

    private void UpdateHudDisplay()
    {
        if (_timerText != null)
        {
            float t = Mathf.Max(0f, GameData.TimeRemaining);
            int minutes = Mathf.FloorToInt(t / 60f);
            float seconds = t - minutes * 60f;
            _timerText.text = $"{minutes:00}:{seconds:00.0}";

            if (t <= 30f)
            {
                _timerText.color = new Color(1f, 0.24f, 0.34f, 1f);
            }
            else if (t <= 60f)
            {
                _timerText.color = new Color(1f, 0.72f, 0.20f, 1f);
            }
            else
            {
                _timerText.color = new Color(0.20f, 1f, 0.78f, 1f);
            }
        }

        if (_objectiveText != null)
        {
            if (GameData.IsExitOpen)
            {
                _objectiveText.text = "전력 복구 완료! 녹색 에어록 탈출구로 이동하십시오";
                _objectiveText.color = new Color(0.25f, 1f, 0.55f, 1f);
            }
            else
            {
                _objectiveText.text = $"격벽 발전기 수리: {GameData.GeneratorsFixed} / {GameData.TotalGenerators}";
                _objectiveText.color = new Color(0.85f, 0.92f, 0.98f, 1f);
            }
        }
    }

    private void SetPanelStates(bool title, bool hud, bool pause, bool gameOver)
    {
        if (_titlePanel != null) _titlePanel.SetActive(title);
        if (_hudPanel != null) _hudPanel.SetActive(hud);
        if (_pausePanel != null) _pausePanel.SetActive(pause);
        if (_gameOverPanel != null) _gameOverPanel.SetActive(gameOver);
    }

    private void CleanupStageEntities()
    {
        Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null || tr.parent != null) continue;

            string objName = tr.gameObject.name;
            for (int p = 0; p < EntityPrefixes.Length; p++)
            {
                if (objName.StartsWith(EntityPrefixes[p], StringComparison.OrdinalIgnoreCase))
                {
                    Destroy(tr.gameObject);
                    break;
                }
            }
        }
    }
}
