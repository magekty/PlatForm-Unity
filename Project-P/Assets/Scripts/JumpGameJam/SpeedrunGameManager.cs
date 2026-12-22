using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SpeedrunGameManager : MonoBehaviour
{
    public static SpeedrunGameManager Instance { get; private set; }

    [Header("UI Panels")]
    public GameObject titlePanel;
    public GameObject settingsPanel;
    public GameObject leaderboardPanel;
    public GameObject narrationPanel;
    public GameObject tutorialPanel;
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject victoryPanel;

    [Header("UI Texts & Input")]
    public Text narrationText;
    public Text hudLivesText;
    public Text hudSpeedText;
    public Text hudTimerText;
    public Text hudComboText;
    public Text leaderboardListText;
    public Text finalScoreText;
    public InputField playerNameInput;

    [Header("Settings UI")]
    public Slider zoomSlider;
    public Toggle shakeToggle;

    [Header("Player Spawn")]
    public Vector3 playerStartPos = new Vector3(0f, 1.5f, 0f);

    private enum GameFlowState
    {
        Title,
        Narration,
        Tutorial,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    [Serializable]
    private class ScoreEntry
    {
        public string playerName;
        public int score;
        public float clearTime;
    }

    [Serializable]
    private class ScoreBoardData
    {
        public List<ScoreEntry> entries = new List<ScoreEntry>();
    }

    private const string LeaderboardPrefsKey = "DimensionSpeedrun_Top5_V1";
    private const string NarrationMessage = "균열된 차원의 경계선... 중력을 비틀어 끝없는 심연을 돌파하라.";

    private static bool _startNarrationImmediatelyOnLoad;

    private GameFlowState _flowState = GameFlowState.Title;
    private PlayerRotatorController _player;

    // 내장 New Input System 액션
    private InputAction _tutorialDismissAction;
    private InputAction _pauseAction;
    private InputAction _restartAction;

    // 런타임 플레이 수치
    private int _currentLives;
    private float _elapsedTime;
    private int _currentCombo;
    private float _comboTimer;
    private int _accumulatedComboScore;
    private int _lastCalculatedFinalScore;
    private bool _scoreSubmitted;
    private bool _subscribed;
    private bool _hasStartedRunInCurrentScene;

    private Coroutine _narrationCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        SetupEmbeddedInputActions();
    }

    private void SetupEmbeddedInputActions()
    {
        _tutorialDismissAction = new InputAction("TutorialDismiss", InputActionType.Button);
        _tutorialDismissAction.AddBinding("<Keyboard>/leftArrow");
        _tutorialDismissAction.AddBinding("<Keyboard>/rightArrow");
        _tutorialDismissAction.AddBinding("<Keyboard>/upArrow");
        _tutorialDismissAction.AddBinding("<Keyboard>/downArrow");

        _pauseAction = new InputAction("PauseToggle", InputActionType.Button, "<Keyboard>/escape");
        _restartAction = new InputAction("QuickRestart", InputActionType.Button, "<Keyboard>/r");
    }

    private void OnEnable()
    {
        _tutorialDismissAction?.Enable();
        _pauseAction?.Enable();
        _restartAction?.Enable();
        TrySubscribeEvents();
    }

    private void Start()
    {
        _player = FindFirstObjectByType<PlayerRotatorController>();
        TrySubscribeEvents();
        InitializeSettingsUI();
        RefreshLeaderboardUI();

        if (_startNarrationImmediatelyOnLoad)
        {
            _startNarrationImmediatelyOnLoad = false;
            ResetRunStateAndWorld();
            _hasStartedRunInCurrentScene = true;
            _narrationCoroutine = StartCoroutine(OpeningNarrationRoutine());
        }
        else
        {
            EnterTitleState();
        }
    }

    private void OnDisable()
    {
        _tutorialDismissAction?.Disable();
        _pauseAction?.Disable();
        _restartAction?.Disable();

        if (_subscribed && LevelDesignManager.Instance != null)
        {
            LevelDesignManager.Instance.OnWallCrash -= HandlePlayerDamage;
            LevelDesignManager.Instance.OnFallDamage -= HandlePlayerDamage;
            LevelDesignManager.Instance.OnSideHitPenalty -= HandleSideHitPenalty;
            LevelDesignManager.Instance.OnEnemyStomp -= HandleEnemyStomp;
            LevelDesignManager.Instance.OnGoalReached -= HandleGoalReached;
            _subscribed = false;
        }
    }

    private void OnDestroy()
    {
        _tutorialDismissAction?.Dispose();
        _pauseAction?.Dispose();
        _restartAction?.Dispose();
    }

    private void TrySubscribeEvents()
    {
        if (!_subscribed && LevelDesignManager.Instance != null)
        {
            LevelDesignManager.Instance.OnWallCrash += HandlePlayerDamage;
            LevelDesignManager.Instance.OnFallDamage += HandlePlayerDamage;
            LevelDesignManager.Instance.OnSideHitPenalty += HandleSideHitPenalty;
            LevelDesignManager.Instance.OnEnemyStomp += HandleEnemyStomp;
            LevelDesignManager.Instance.OnGoalReached += HandleGoalReached;
            _subscribed = true;
        }
    }

    private void InitializeSettingsUI()
    {
        LevelDesignManager cfg = LevelDesignManager.Instance;
        if (zoomSlider != null)
        {
            zoomSlider.minValue = 0.7f;
            zoomSlider.maxValue = 1.4f;
            zoomSlider.value = cfg != null ? cfg.cameraZoomMultiplier : 1.0f;
            zoomSlider.onValueChanged.RemoveListener(OnZoomSliderChanged);
            zoomSlider.onValueChanged.AddListener(OnZoomSliderChanged);
        }

        if (shakeToggle != null)
        {
            shakeToggle.isOn = cfg == null || cfg.enableScreenShake;
            shakeToggle.onValueChanged.RemoveListener(OnShakeToggleChanged);
            shakeToggle.onValueChanged.AddListener(OnShakeToggleChanged);
        }
    }

    private void OnZoomSliderChanged(float val)
    {
        if (LevelDesignManager.Instance != null)
        {
            LevelDesignManager.Instance.cameraZoomMultiplier = val;
        }
    }

    private void OnShakeToggleChanged(bool enabled)
    {
        if (LevelDesignManager.Instance != null)
        {
            LevelDesignManager.Instance.enableScreenShake = enabled;
        }
    }

    private void Update()
    {
        // R 키 빠른 리셋 (입력 필드 타이핑 중 제외)
        bool isTypingName = playerNameInput != null && playerNameInput.isFocused;
        if (!isTypingName && _restartAction != null && _restartAction.WasPressedThisFrame())
        {
            OnClickRestartGame();
            return;
        }

        // 일시정지 인터랙티브 튜토리얼 대기 중 화살표 입력 감지
        if (_flowState == GameFlowState.Tutorial)
        {
            if (_tutorialDismissAction != null && _tutorialDismissAction.WasPressedThisFrame())
            {
                BeginActiveGameplay();
            }
            return;
        }

        // 플레이 / 일시정지 상태 ESC 토글
        if ((_flowState == GameFlowState.Playing || _flowState == GameFlowState.Paused) &&
            _pauseAction != null && _pauseAction.WasPressedThisFrame())
        {
            TogglePause();
            return;
        }

        if (_flowState != GameFlowState.Playing) return;

        // 인게임 타이머 & 콤보 타이머 갱신
        _elapsedTime += Time.deltaTime;

        if (_currentCombo > 0)
        {
            _comboTimer -= Time.deltaTime;
            if (_comboTimer <= 0f)
            {
                _currentCombo = 0;
                _comboTimer = 0f;
            }
        }

        UpdateHUD();
    }

    private void SetOnlyPanelActive(GameObject target)
    {
        if (titlePanel != null) titlePanel.SetActive(titlePanel == target);
        if (settingsPanel != null) settingsPanel.SetActive(settingsPanel == target);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(leaderboardPanel == target);
        if (narrationPanel != null) narrationPanel.SetActive(narrationPanel == target);
        if (tutorialPanel != null) tutorialPanel.SetActive(tutorialPanel == target);
        if (hudPanel != null) hudPanel.SetActive(hudPanel == target);
        if (pausePanel != null) pausePanel.SetActive(pausePanel == target);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOverPanel == target);
        if (victoryPanel != null) victoryPanel.SetActive(victoryPanel == target);
    }

    private void ResetRunStateAndWorld()
    {
        LevelDesignManager cfg = LevelDesignManager.Instance;
        _currentLives = cfg != null ? cfg.maxLives : 3;
        _elapsedTime = 0f;
        _currentCombo = 0;
        _comboTimer = 0f;
        _accumulatedComboScore = 0;
        _scoreSubmitted = false;

        GameObject levelRootObj = GameObject.Find("LevelRoot");
        if (levelRootObj != null)
        {
            levelRootObj.transform.rotation = Quaternion.identity;
            levelRootObj.transform.position = Vector3.zero;
        }

        if (_player == null)
        {
            _player = FindFirstObjectByType<PlayerRotatorController>();
        }
        if (_player != null)
        {
            _player.ResetPlayerState(playerStartPos);
        }
    }

    private void EnterTitleState()
    {
        _flowState = GameFlowState.Title;
        Time.timeScale = 0f;

        ResetRunStateAndWorld();
        SetOnlyPanelActive(titlePanel);
    }

    // --- 타이틀 및 UI 버튼 핸들러 ---

    public void OnClickStartGame()
    {
        if (_hasStartedRunInCurrentScene)
        {
            // 이전 플레이에서 파괴되거나 이탈한 적 몬스터와 LevelRoot 상태를 완전히 복구하기 위해 씬 재로드 후 나레이션 진입
            _startNarrationImmediatelyOnLoad = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        if (_narrationCoroutine != null)
        {
            StopCoroutine(_narrationCoroutine);
        }

        ResetRunStateAndWorld();
        _hasStartedRunInCurrentScene = true;
        _narrationCoroutine = StartCoroutine(OpeningNarrationRoutine());
    }

    public void OnClickOpenSettings()
    {
        InitializeSettingsUI();
        SetOnlyPanelActive(settingsPanel);
    }

    public void OnClickOpenLeaderboard()
    {
        RefreshLeaderboardUI();
        SetOnlyPanelActive(leaderboardPanel);
    }

    public void OnClickBackToTitle()
    {
        if (_narrationCoroutine != null)
        {
            StopCoroutine(_narrationCoroutine);
            _narrationCoroutine = null;
        }

        if (_hasStartedRunInCurrentScene)
        {
            // 타이틀 복귀 시에도 지형 회전, 플레이어 좌표, 몬스터 스폰 상태가 완벽히 초기화된 씬으로 복귀
            _startNarrationImmediatelyOnLoad = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        EnterTitleState();
    }

    public void OnClickResumeGame()
    {
        if (_flowState == GameFlowState.Paused)
        {
            TogglePause();
        }
    }

    public void OnClickRestartGame()
    {
        _startNarrationImmediatelyOnLoad = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // --- 오프닝 나레이션 (2.2초 페이드 인/아웃) ---

    private IEnumerator OpeningNarrationRoutine()
    {
        _flowState = GameFlowState.Narration;
        Time.timeScale = 0f;
        SetOnlyPanelActive(narrationPanel);

        CanvasGroup cg = null;
        if (narrationPanel != null)
        {
            cg = narrationPanel.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = narrationPanel.AddComponent<CanvasGroup>();
            }
        }

        if (narrationText != null)
        {
            narrationText.text = NarrationMessage;
        }

        const float totalDuration = 2.2f;
        const float fadeInTime = 0.55f;
        const float holdTime = 1.10f;
        const float fadeOutTime = 0.55f;

        float timer = 0f;
        while (timer < totalDuration)
        {
            timer += Time.unscaledDeltaTime;
            float alpha;

            if (timer < fadeInTime)
            {
                alpha = Mathf.Clamp01(timer / fadeInTime);
            }
            else if (timer < fadeInTime + holdTime)
            {
                alpha = 1f;
            }
            else
            {
                float outElapsed = timer - (fadeInTime + holdTime);
                alpha = 1f - Mathf.Clamp01(outElapsed / fadeOutTime);
            }

            if (cg != null)
            {
                cg.alpha = alpha;
            }
            else if (narrationText != null)
            {
                Color c = narrationText.color;
                c.a = alpha;
                narrationText.color = c;
            }

            yield return null;
        }

        if (cg != null) cg.alpha = 1f;
        _narrationCoroutine = null;
        EnterTutorialState();
    }

    // --- 일시정지 인터랙티브 튜토리얼 ---

    private void EnterTutorialState()
    {
        _flowState = GameFlowState.Tutorial;
        Time.timeScale = 0f;
        SetOnlyPanelActive(tutorialPanel);

        if (tutorialPanel != null)
        {
            Text tutText = tutorialPanel.GetComponentInChildren<Text>(true);
            if (tutText != null && string.IsNullOrWhiteSpace(tutText.text))
            {
                tutText.text =
                    "[ 조작법 ]" +
                    "← → : 가속 이동   |   Space : 점프" +
                    "↑ : 시계 90° 회전 (벽 → 바닥)" +
                    "↓ : 반시계 90° 회전 (절벽 → 바닥)" +
                    "[ 목표 ]" +
                    "적 머리 밟기 콤보 & 최단 시간 돌파!" +
                    "▶ 화살표 키(← ↑ ↓ →) 중 하나를 누르면 즉시 시작합니다";
            }
        }
    }

    private void BeginActiveGameplay()
    {
        _flowState = GameFlowState.Playing;
        Time.timeScale = 1f;
        SetOnlyPanelActive(hudPanel);
        UpdateHUD();
    }

    private void TogglePause()
    {
        if (_flowState == GameFlowState.Playing)
        {
            _flowState = GameFlowState.Paused;
            Time.timeScale = 0f;
            if (pausePanel != null) pausePanel.SetActive(true);
        }
        else if (_flowState == GameFlowState.Paused)
        {
            _flowState = GameFlowState.Playing;
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
        }
    }

    // --- HUD 갱신 ---

    private void UpdateHUD()
    {
        LevelDesignManager cfg = LevelDesignManager.Instance;
        int maxLives = cfg != null ? cfg.maxLives : 3;
        float comboWindow = cfg != null ? cfg.comboWindowSeconds : 4.0f;

        if (hudLivesText != null)
        {
            int filled = Mathf.Clamp(_currentLives, 0, maxLives);
            int empty = Mathf.Max(0, maxLives - filled);
            hudLivesText.text = new string('♥', filled) + new string('♡', empty);
        }

        if (hudSpeedText != null)
        {
            float spd = _player != null ? _player.CurrentSpeed : 0f;
            bool danger = _player != null && _player.IsDangerSpeed;
            hudSpeedText.text = danger
                ? $"SPD {spd:00.0} m/s [DANGER]"
                : $"SPD {spd:00.0} m/s";
        }

        if (hudTimerText != null)
        {
            int minutes = Mathf.FloorToInt(_elapsedTime / 60f);
            float seconds = _elapsedTime % 60f;
            hudTimerText.text = $"TIME {minutes:00}:{seconds:00.00}";
        }

        if (hudComboText != null)
        {
            if (_currentCombo > 0)
            {
                hudComboText.text = $"COMBO x{_currentCombo} ({_comboTimer:0.0}s / {comboWindow:0.0}s)  +{_accumulatedComboScore}";
            }
            else
            {
                hudComboText.text = $"COMBO x0  SCORE {_accumulatedComboScore}";
            }
        }
    }

    // --- 전투 / 피격 / 클리어 이벤트 처리 ---

    private void HandlePlayerDamage()
    {
        if (_flowState != GameFlowState.Playing) return;

        _currentLives = Mathf.Max(0, _currentLives - 1);
        _currentCombo = 0;
        _comboTimer = 0f;
        UpdateHUD();

        if (_currentLives <= 0)
        {
            _flowState = GameFlowState.GameOver;
            Time.timeScale = 0f;
            SetOnlyPanelActive(gameOverPanel);
        }
    }

    private void HandleSideHitPenalty()
    {
        if (_flowState != GameFlowState.Playing) return;

        _currentCombo = 0;
        _comboTimer = 0f;
        UpdateHUD();
    }

    private void HandleEnemyStomp(int combo)
    {
        if (_flowState != GameFlowState.Playing) return;

        LevelDesignManager cfg = LevelDesignManager.Instance;
        int basePoints = cfg != null ? cfg.stompBasePoints : 200;
        float comboWindow = cfg != null ? cfg.comboWindowSeconds : 4.0f;

        _currentCombo = Mathf.Max(1, combo);
        _comboTimer = comboWindow;
        _accumulatedComboScore += basePoints * _currentCombo;
        UpdateHUD();
    }

    private void HandleGoalReached()
    {
        if (_flowState != GameFlowState.Playing) return;

        _flowState = GameFlowState.Victory;
        Time.timeScale = 0f;
        _scoreSubmitted = false;

        LevelDesignManager cfg = LevelDesignManager.Instance;
        int baseTimeScore = cfg != null ? cfg.baseTimeScore : 10000;
        int penaltyPerSec = cfg != null ? cfg.timePenaltyPerSecond : 25;
        int lifeBonus = cfg != null ? cfg.lifeBonusPoints : 1000;

        int timeScore = Mathf.Max(0, baseTimeScore - Mathf.RoundToInt(_elapsedTime * penaltyPerSec));
        int lifeScore = _currentLives * lifeBonus;
        _lastCalculatedFinalScore = timeScore + _accumulatedComboScore + lifeScore;

        SetOnlyPanelActive(victoryPanel);

        if (finalScoreText != null)
        {
            int minutes = Mathf.FloorToInt(_elapsedTime / 60f);
            float seconds = _elapsedTime % 60f;
            finalScoreText.text =
                $"CLEAR TIME : {minutes:00}:{seconds:00.00}" +
                $"TIME SCORE : {timeScore}" +
                $"COMBO BONUS : +{_accumulatedComboScore}" +
                $"LIFE BONUS ({_currentLives}) : +{lifeScore}" +
                $"FINAL SCORE : {_lastCalculatedFinalScore}";
        }
    }

    // --- 리더보드 저장 및 조회 (PlayerPrefs Top 5) ---

    public void OnClickSubmitScore()
    {
        if (_scoreSubmitted) return;
        _scoreSubmitted = true;

        string rawName = playerNameInput != null ? playerNameInput.text.Trim() : string.Empty;
        if (string.IsNullOrEmpty(rawName))
        {
            rawName = "RUNNER";
        }
        if (rawName.Length > 12)
        {
            rawName = rawName.Substring(0, 12);
        }

        ScoreBoardData board = LoadScoreBoard();
        board.entries.Add(new ScoreEntry
        {
            playerName = rawName,
            score = _lastCalculatedFinalScore,
            clearTime = _elapsedTime
        });

        board.entries.Sort((a, b) =>
        {
            int cmp = b.score.CompareTo(a.score);
            return cmp != 0 ? cmp : a.clearTime.CompareTo(b.clearTime);
        });

        if (board.entries.Count > 5)
        {
            board.entries.RemoveRange(5, board.entries.Count - 5);
        }

        SaveScoreBoard(board);
        RefreshLeaderboardUI();
        SetOnlyPanelActive(leaderboardPanel);
    }

    private ScoreBoardData LoadScoreBoard()
    {
        string json = PlayerPrefs.GetString(LeaderboardPrefsKey, string.Empty);
        if (string.IsNullOrEmpty(json))
        {
            return new ScoreBoardData();
        }

        ScoreBoardData data = JsonUtility.FromJson<ScoreBoardData>(json);
        return data ?? new ScoreBoardData();
    }

    private void SaveScoreBoard(ScoreBoardData board)
    {
        string json = JsonUtility.ToJson(board);
        PlayerPrefs.SetString(LeaderboardPrefsKey, json);
        PlayerPrefs.Save();
    }

    private void RefreshLeaderboardUI()
    {
        if (leaderboardListText == null) return;

        ScoreBoardData board = LoadScoreBoard();
        if (board.entries.Count == 0)
        {
            leaderboardListText.text = "기록된 스코어가 없습니다.스테이지를 돌파하고 첫 기록을 남겨보세요!";
            return;
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < board.entries.Count; i++)
        {
            ScoreEntry e = board.entries[i];
            int min = Mathf.FloorToInt(e.clearTime / 60f);
            float sec = e.clearTime % 60f;
            sb.AppendLine($"#{i + 1}  {e.playerName,-12}  {e.score,6} PTS  ({min:00}:{sec:00.00})");
        }
        leaderboardListText.text = sb.ToString();
    }
}
