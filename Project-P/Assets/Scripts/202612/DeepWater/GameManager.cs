using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DeepSeaRoguelike
{
    public enum GameState
    {
        Title,
        Select,
        Playing,
        Paused,
        Settings,
        Result,
        GameOver
    }

    public enum UpgradeStatType
    {
        Oxygen,
        Thrust,
        CargoCapacity
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Initial Flow Settings")]
        [SerializeField] private GameState initialState = GameState.Title;
        [SerializeField] private bool enableEscapePauseToggle = true;
        [SerializeField] private bool autoSaveToPlayerPrefs = true;

        [Header("Default Economy & Progress")]
        [SerializeField] private int startingGold = 100;
        [SerializeField] private float startingMaxDepth = 0f;

        [Header("Default User Settings")]
        [Range(0f, 1f)]
        [SerializeField] private float defaultMasterVolume = 0.8f;
        [SerializeField] private bool defaultEnableScreenShake = true;

        [Header("Roguelike Upgrade Increments (Per Level)")]
        [SerializeField] private float oxygenBonusPerLevel = 15f;
        [SerializeField] private float thrustBonusPerLevel = 2.5f;
        [SerializeField] private float cargoCapacityBonusPerLevel = 10f;

        [Header("Roguelike Upgrade Cost Balancing")]
        [SerializeField] private int oxygenBaseCost = 50;
        [SerializeField] private int thrustBaseCost = 60;
        [SerializeField] private int cargoBaseCost = 55;
        [SerializeField] private float upgradeCostGrowthMultiplier = 1.35f;

        // State Properties
        public GameState CurrentState { get; private set; }
        public GameState PreviousState { get; private set; }

        // Economy & Exploration Progress Properties
        public int CurrentGold { get; private set; }
        public float MaxReachedDepth { get; private set; }
        public int PendingRewardGold { get; private set; }

        // User Settings Properties
        public float MasterVolume { get; private set; }
        public bool EnableScreenShake { get; private set; }

        // Permanent Roguelike Upgrade Bonus Properties
        public int OxygenUpgradeLevel { get; private set; }
        public int ThrustUpgradeLevel { get; private set; }
        public int CargoUpgradeLevel { get; private set; }

        public float BonusMaxOxygen { get; private set; }
        public float BonusThrustForce { get; private set; }
        public float BonusMaxWeightCapacity { get; private set; }

        // Events for UI & Gameplay Modules
        public event Action<GameState> OnStateChanged;
        public event Action OnProgressDataChanged;
        public event Action OnSettingsChanged;

        private InputAction _pauseInputAction;

        private const string PrefKeyGold = "DSR_CurrentGold";
        private const string PrefKeyMaxDepth = "DSR_MaxDepth";
        private const string PrefKeyVolume = "DSR_MasterVolume";
        private const string PrefKeyShake = "DSR_EnableShake";
        private const string PrefKeyOxyLvl = "DSR_OxyLvl";
        private const string PrefKeyThrustLvl = "DSR_ThrustLvl";
        private const string PrefKeyCargoLvl = "DSR_CargoLvl";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeInput();
            InitializeData();
        }

        private void InitializeInput()
        {
            _pauseInputAction = new InputAction("TogglePause", InputActionType.Button);
            _pauseInputAction.AddBinding("<Keyboard>/escape");
            _pauseInputAction.performed += OnPauseActionPerformed;
        }

        private void OnEnable()
        {
            if (_pauseInputAction != null)
            {
                _pauseInputAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (_pauseInputAction != null)
            {
                _pauseInputAction.Disable();
            }
        }

        private void OnDestroy()
        {
            if (_pauseInputAction != null)
            {
                _pauseInputAction.performed -= OnPauseActionPerformed;
                _pauseInputAction.Dispose();
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            ChangeState(initialState);
        }

        private void InitializeData()
        {
            if (autoSaveToPlayerPrefs && PlayerPrefs.HasKey(PrefKeyGold))
            {
                LoadProgress();
            }
            else
            {
                CurrentGold = Mathf.Max(0, startingGold);
                MaxReachedDepth = Mathf.Max(0f, startingMaxDepth);
                PendingRewardGold = 0;

                MasterVolume = Mathf.Clamp01(defaultMasterVolume);
                EnableScreenShake = defaultEnableScreenShake;

                OxygenUpgradeLevel = 0;
                ThrustUpgradeLevel = 0;
                CargoUpgradeLevel = 0;
                RecalculateUpgradeBonuses();
            }

            AudioListener.volume = MasterVolume;
        }

        private void OnPauseActionPerformed(InputAction.CallbackContext context)
        {
            if (!enableEscapePauseToggle)
            {
                return;
            }

            TogglePause();
        }

        #region Game State Flow

        public void ChangeState(GameState newState)
        {
            if (CurrentState == newState && Time.frameCount > 1)
            {
                return;
            }

            PreviousState = CurrentState;
            CurrentState = newState;

            Time.timeScale = (CurrentState == GameState.Paused) ? 0f : 1f;

            OnStateChanged?.Invoke(CurrentState);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                ChangeState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                ChangeState(GameState.Playing);
            }
        }

        public void OpenSelectScreen()
        {
            ChangeState(GameState.Select);
        }

        public void StartNewDive()
        {
            ClearPendingReward();
            ChangeState(GameState.Playing);
        }

        public void OpenSettings()
        {
            if (CurrentState != GameState.Settings)
            {
                ChangeState(GameState.Settings);
            }
        }

        public void CloseSettings()
        {
            if (CurrentState != GameState.Settings)
            {
                return;
            }

            GameState returnTarget = (PreviousState == GameState.Paused || PreviousState == GameState.Select)
                ? PreviousState
                : GameState.Title;

            ChangeState(returnTarget);
        }

        public void CompleteDiveSuccess()
        {
            BankPendingReward();
            ChangeState(GameState.Result);
        }

        public void FailDiveGameOver()
        {
            ClearPendingReward();
            ChangeState(GameState.GameOver);
        }

        public void ReturnToTitle()
        {
            ClearPendingReward();
            ChangeState(GameState.Title);
        }

        #endregion

        #region Exploration & Economy Data

        public void AddPendingReward(int treasureValue)
        {
            if (treasureValue <= 0)
            {
                return;
            }

            PendingRewardGold += treasureValue;
            OnProgressDataChanged?.Invoke();
        }

        public void RemovePendingReward(int treasureValue)
        {
            if (treasureValue <= 0)
            {
                return;
            }

            PendingRewardGold = Mathf.Max(0, PendingRewardGold - treasureValue);
            OnProgressDataChanged?.Invoke();
        }

        public void ClearPendingReward()
        {
            PendingRewardGold = 0;
            OnProgressDataChanged?.Invoke();
        }

        public void BankPendingReward()
        {
            if (PendingRewardGold > 0)
            {
                CurrentGold += PendingRewardGold;
                PendingRewardGold = 0;
            }

            SaveIfEnabled();
            OnProgressDataChanged?.Invoke();
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            CurrentGold += amount;
            SaveIfEnabled();
            OnProgressDataChanged?.Invoke();
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0 || CurrentGold < amount)
            {
                return false;
            }

            CurrentGold -= amount;
            SaveIfEnabled();
            OnProgressDataChanged?.Invoke();
            return true;
        }

        public void UpdateReachedDepth(float currentDepth)
        {
            if (currentDepth <= MaxReachedDepth)
            {
                return;
            }

            MaxReachedDepth = currentDepth;
            SaveIfEnabled();
            OnProgressDataChanged?.Invoke();
        }

        #endregion

        #region User Settings

        public void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = MasterVolume;
            SaveIfEnabled();
            OnSettingsChanged?.Invoke();
        }

        public void SetScreenShake(bool enabled)
        {
            EnableScreenShake = enabled;
            SaveIfEnabled();
            OnSettingsChanged?.Invoke();
        }

        #endregion

        #region Roguelike Permanent Upgrades

        public int GetUpgradeCost(UpgradeStatType statType)
        {
            switch (statType)
            {
                case UpgradeStatType.Oxygen:
                    return CalculateCost(oxygenBaseCost, OxygenUpgradeLevel);
                case UpgradeStatType.Thrust:
                    return CalculateCost(thrustBaseCost, ThrustUpgradeLevel);
                case UpgradeStatType.CargoCapacity:
                    return CalculateCost(cargoBaseCost, CargoUpgradeLevel);
                default:
                    return 0;
            }
        }

        private int CalculateCost(int baseCost, int level)
        {
            float scaled = baseCost * Mathf.Pow(Mathf.Max(1f, upgradeCostGrowthMultiplier), level);
            return Mathf.RoundToInt(scaled);
        }

        public bool TryPurchaseUpgrade(UpgradeStatType statType)
        {
            int cost = GetUpgradeCost(statType);
            if (!TrySpendGold(cost))
            {
                return false;
            }

            switch (statType)
            {
                case UpgradeStatType.Oxygen:
                    OxygenUpgradeLevel++;
                    break;
                case UpgradeStatType.Thrust:
                    ThrustUpgradeLevel++;
                    break;
                case UpgradeStatType.CargoCapacity:
                    CargoUpgradeLevel++;
                    break;
            }

            RecalculateUpgradeBonuses();
            SaveIfEnabled();
            OnProgressDataChanged?.Invoke();
            return true;
        }

        public void ApplyDirectUpgradeBonus(UpgradeStatType statType, float bonusAmount)
        {
            switch (statType)
            {
                case UpgradeStatType.Oxygen:
                    BonusMaxOxygen = Mathf.Max(0f, BonusMaxOxygen + bonusAmount);
                    break;
                case UpgradeStatType.Thrust:
                    BonusThrustForce = Mathf.Max(0f, BonusThrustForce + bonusAmount);
                    break;
                case UpgradeStatType.CargoCapacity:
                    BonusMaxWeightCapacity = Mathf.Max(0f, BonusMaxWeightCapacity + bonusAmount);
                    break;
            }

            OnProgressDataChanged?.Invoke();
        }

        private void RecalculateUpgradeBonuses()
        {
            BonusMaxOxygen = OxygenUpgradeLevel * oxygenBonusPerLevel;
            BonusThrustForce = ThrustUpgradeLevel * thrustBonusPerLevel;
            BonusMaxWeightCapacity = CargoUpgradeLevel * cargoCapacityBonusPerLevel;
        }

        #endregion

        #region Persistence

        public void SaveProgress()
        {
            PlayerPrefs.SetInt(PrefKeyGold, CurrentGold);
            PlayerPrefs.SetFloat(PrefKeyMaxDepth, MaxReachedDepth);
            PlayerPrefs.SetFloat(PrefKeyVolume, MasterVolume);
            PlayerPrefs.SetInt(PrefKeyShake, EnableScreenShake ? 1 : 0);
            PlayerPrefs.SetInt(PrefKeyOxyLvl, OxygenUpgradeLevel);
            PlayerPrefs.SetInt(PrefKeyThrustLvl, ThrustUpgradeLevel);
            PlayerPrefs.SetInt(PrefKeyCargoLvl, CargoUpgradeLevel);
            PlayerPrefs.Save();
        }

        public void LoadProgress()
        {
            CurrentGold = PlayerPrefs.GetInt(PrefKeyGold, startingGold);
            MaxReachedDepth = PlayerPrefs.GetFloat(PrefKeyMaxDepth, startingMaxDepth);
            PendingRewardGold = 0;

            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyVolume, defaultMasterVolume));
            EnableScreenShake = PlayerPrefs.GetInt(PrefKeyShake, defaultEnableScreenShake ? 1 : 0) == 1;

            OxygenUpgradeLevel = Mathf.Max(0, PlayerPrefs.GetInt(PrefKeyOxyLvl, 0));
            ThrustUpgradeLevel = Mathf.Max(0, PlayerPrefs.GetInt(PrefKeyThrustLvl, 0));
            CargoUpgradeLevel = Mathf.Max(0, PlayerPrefs.GetInt(PrefKeyCargoLvl, 0));

            RecalculateUpgradeBonuses();
        }

        public void ResetAllProgress()
        {
            PlayerPrefs.DeleteKey(PrefKeyGold);
            PlayerPrefs.DeleteKey(PrefKeyMaxDepth);
            PlayerPrefs.DeleteKey(PrefKeyOxyLvl);
            PlayerPrefs.DeleteKey(PrefKeyThrustLvl);
            PlayerPrefs.DeleteKey(PrefKeyCargoLvl);
            PlayerPrefs.Save();

            CurrentGold = Mathf.Max(0, startingGold);
            MaxReachedDepth = Mathf.Max(0f, startingMaxDepth);
            PendingRewardGold = 0;

            OxygenUpgradeLevel = 0;
            ThrustUpgradeLevel = 0;
            CargoUpgradeLevel = 0;
            RecalculateUpgradeBonuses();

            OnProgressDataChanged?.Invoke();
        }

        private void SaveIfEnabled()
        {
            if (autoSaveToPlayerPrefs)
            {
                SaveProgress();
            }
        }

        #endregion
    }
}
