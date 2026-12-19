using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace CanalKeeper
{
    public enum GameFlowState
    {
        Menu,
        Playing,
        DamClosed,
        Paused,
        Victory,
        GameOver
    }

    public enum GameState
    {
        Splash,
        MainMenu,
        LevelSelect,
        Shop,
        Settings,
        Playing,
        Paused,
        Won,
        Lost
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Progression Assets")]
        public LevelStageData[] stages;
        public UpgradeData turbineUpgradeData;
        public UpgradeData flowUpgradeData;
        public UpgradeData filterUpgradeData;
        public UpgradeData valveUpgradeData;

        [Header("Scene References")]
        public Renderer riverRenderer;
        public Renderer groundRenderer;
        public Transform cameraTransform;
        public RiverDebrisSpawner debrisSpawner;
        public DamGateController damGateController;
        public CinemachineImpulseSource impulseSource;
        public List<WaterWheelSlot> wheelSlots = new List<WaterWheelSlot>();

        public GameState CurrentState { get; private set; } = GameState.Splash;
        public GameFlowState CurrentFlowState { get; private set; } = GameFlowState.Menu;
        public int CurrentLevelIndex { get; private set; } = 0;
        public double CurrentRunMoney { get; private set; }
        public double LastRunEarnedMetaCoins { get; private set; }
        public float CurrentWaterQuality { get; private set; } = 100f;
        public bool IsDamClosed { get; private set; } = false;
        public bool HasDoubledLastRun { get; private set; } = false;

        private float tickTimer = 0f;
        private float shakeTimer = 0f;
        private Vector3 initialCamPos;
        private static readonly int PollutionAmountPropertyId = Shader.PropertyToID("_PollutionAmount");
        private MaterialPropertyBlock riverPropertyBlock;
        private readonly HashSet<RiverDebris> activeLogJams = new HashSet<RiverDebris>();

        public int ActiveLogJamCount => activeLogJams.Count;

        public event Action<GameState> OnStateChanged;
        public event Action OnEconomyUpdated;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            SaveSystem.Load();
            CreateDefaultScriptableObjectsIfNeeded();
            if (debrisSpawner == null) debrisSpawner = GetComponent<RiverDebrisSpawner>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            if (damGateController == null) damGateController = FindFirstObjectByType<DamGateController>();
            if (cameraTransform != null) initialCamPos = cameraTransform.localPosition;
        }

        private void Start()
        {
            CheckOfflineEarnings();
            SetState(GameState.Splash);
        }

        private void CreateDefaultScriptableObjectsIfNeeded()
        {
            if (turbineUpgradeData == null)
            {
                turbineUpgradeData = ScriptableObject.CreateInstance<UpgradeData>();
                turbineUpgradeData.upgradeId = "turbine";
                turbineUpgradeData.upgradeName = "Water Wheel Power";
                turbineUpgradeData.description = "+$4/s & +12% spin speed per wheel";
                turbineUpgradeData.upgradeType = UpgradeType.WheelTurbineOutput;
                turbineUpgradeData.baseCost = 80;
                turbineUpgradeData.costGrowth = 1.5f;
                turbineUpgradeData.valuePerLevel = 4f;
            }
            if (flowUpgradeData == null)
            {
                flowUpgradeData = ScriptableObject.CreateInstance<UpgradeData>();
                flowUpgradeData.upgradeId = "canal_width";
                flowUpgradeData.upgradeName = "Canal Width";
                flowUpgradeData.description = "+15% total canal income multiplier";
                flowUpgradeData.upgradeType = UpgradeType.CanalFlowEfficiency;
                flowUpgradeData.baseCost = 100;
                flowUpgradeData.costGrowth = 1.55f;
                flowUpgradeData.valuePerLevel = 0.15f;
            }
            if (filterUpgradeData == null)
            {
                filterUpgradeData = ScriptableObject.CreateInstance<UpgradeData>();
                filterUpgradeData.upgradeId = "filter";
                filterUpgradeData.upgradeName = "River Filter";
                filterUpgradeData.description = "-12% water pollution rate";
                filterUpgradeData.upgradeType = UpgradeType.WaterPurifierFilter;
                filterUpgradeData.baseCost = 90;
                filterUpgradeData.costGrowth = 1.5f;
                filterUpgradeData.valuePerLevel = 0.12f;
            }
            if (valveUpgradeData == null)
            {
                valveUpgradeData = ScriptableObject.CreateInstance<UpgradeData>();
                valveUpgradeData.upgradeId = "dam_valve";
                valveUpgradeData.upgradeName = "Dam Valve Automation";
                valveUpgradeData.description = "+12% dam boost & -10% slam penalty";
                valveUpgradeData.upgradeType = UpgradeType.DamValveAutomation;
                valveUpgradeData.baseCost = 120;
                valveUpgradeData.costGrowth = 1.55f;
                valveUpgradeData.valuePerLevel = 0.12f;
            }

            if (stages == null || stages.Length == 0)
            {
                stages = new LevelStageData[10];
                string[] names = {
                    "Level 1: Village Brook",
                    "Level 2: Old Mill Stream",
                    "Level 3: Mossy Bend",
                    "Level 4: Sunlit Meadow",
                    "Level 5: Stone Gorge",
                    "Level 6: Timber Rapids",
                    "Level 7: Iron Aqueduct",
                    "Level 8: Tranquil Basin",
                    "Level 9: Copper Spillway",
                    "Level 10: Grand Hydro Dam"
                };
                double[] targets = { 450, 850, 1400, 1900, 2800, 4000, 5600, 6800, 9200, 13000 };
                double[] starts = { 60, 85, 110, 140, 175, 210, 260, 310, 370, 450 };
                float[] drains = { 4.2f, 4.8f, 5.5f, 4.4f, 6.2f, 6.8f, 7.4f, 5.2f, 8.2f, 9.0f };
                float[] flows = { 0.90f, 1.00f, 1.10f, 0.95f, 1.25f, 1.35f, 1.45f, 1.05f, 1.55f, 1.70f };
                float[] spawns = { 4.8f, 4.3f, 3.8f, 5.0f, 3.4f, 3.1f, 2.8f, 4.6f, 2.5f, 2.2f };
                int[] bonuses = { 120, 180, 260, 340, 450, 580, 740, 900, 1150, 1600 };
                Color[] groundColors = {
                    new Color(0.28f, 0.56f, 0.23f),
                    new Color(0.26f, 0.54f, 0.28f),
                    new Color(0.30f, 0.52f, 0.24f),
                    new Color(0.34f, 0.62f, 0.28f),
                    new Color(0.42f, 0.50f, 0.32f),
                    new Color(0.32f, 0.48f, 0.30f),
                    new Color(0.38f, 0.46f, 0.40f),
                    new Color(0.28f, 0.56f, 0.42f),
                    new Color(0.40f, 0.48f, 0.34f),
                    new Color(0.25f, 0.50f, 0.44f)
                };

                for (int i = 0; i < 10; i++)
                {
                    LevelStageData s = ScriptableObject.CreateInstance<LevelStageData>();
                    s.levelNumber = i + 1;
                    s.stageTitle = names[i];
                    s.startingMoney = starts[i];
                    s.targetMoney = targets[i];
                    s.qualityDrainRate = drains[i];
                    s.qualityRecoverRate = 4.8f;
                    s.minWinQuality = 50f;
                    s.completionBonusCoins = bonuses[i];
                    s.flowSpeed = flows[i];
                    s.debrisSpawnInterval = spawns[i];
                    s.isRestStage = (i == 3 || i == 7);
                    s.restBeatInterval = s.isRestStage ? 14f : 20f;
                    s.restBeatDuration = s.isRestStage ? 6f : 5f;
                    s.groundColor = groundColors[i];
                    stages[i] = s;
                }
            }
        }

        public void SetState(GameState newState)
        {
            GameState prevUiState = CurrentState;
            CurrentState = newState;
            Time.timeScale = (newState == GameState.Paused) ? 0f : 1f;

            GameFlowState mappedFlow = MapToFlowState(newState, IsDamClosed);
            TransitionFlowState(mappedFlow, $"UI state {prevUiState} -> {newState}");

            OnStateChanged?.Invoke(newState);
            OnEconomyUpdated?.Invoke();
        }

        private GameFlowState MapToFlowState(GameState uiState, bool damClosed)
        {
            switch (uiState)
            {
                case GameState.Playing: return damClosed ? GameFlowState.DamClosed : GameFlowState.Playing;
                case GameState.Paused: return GameFlowState.Paused;
                case GameState.Won: return GameFlowState.Victory;
                case GameState.Lost: return GameFlowState.GameOver;
                default: return GameFlowState.Menu;
            }
        }

        private void TransitionFlowState(GameFlowState nextFlowState, string reason)
        {
            if (CurrentFlowState == nextFlowState) return;
            GameFlowState prev = CurrentFlowState;
            CurrentFlowState = nextFlowState;
            Debug.Log($"[CanalKeeper FSM] {prev} -> {nextFlowState} ({reason})");
        }

        public void StartLevel(int levelIndex)
        {
            CurrentLevelIndex = Mathf.Clamp(levelIndex, 0, stages.Length - 1);
            LevelStageData stage = GetCurrentStage();

            CurrentRunMoney = stage.startingMoney;
            CurrentWaterQuality = 100f;
            IsDamClosed = false;
            HasDoubledLastRun = false;
            tickTimer = 0f;
            activeLogJams.Clear();
            if (ObjectPooler.Instance != null) ObjectPooler.Instance.ReturnAllActiveDebris();
            if (debrisSpawner != null) debrisSpawner.ResetSpawner();
            if (damGateController != null) damGateController.ApplyImmediateState(false);

            if (groundRenderer != null) groundRenderer.material.color = stage.groundColor;
            UpdateRiverWaterVisual();

            foreach (var slot in wheelSlots)
            {
                if (slot != null) slot.ResetSlot();
            }

            SetState(GameState.Playing);
        }

        public LevelStageData GetCurrentStage()
        {
            return stages[Mathf.Clamp(CurrentLevelIndex, 0, stages.Length - 1)];
        }

        private void Update()
        {
            if (shakeTimer > 0f && cameraTransform != null)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                cameraTransform.localPosition = initialCamPos + UnityEngine.Random.insideUnitSphere * 0.14f;
                if (shakeTimer <= 0f) cameraTransform.localPosition = initialCamPos;
            }

            if (CurrentState != GameState.Playing) return;

            LevelStageData stage = GetCurrentStage();
            float filterReduction = Mathf.Clamp(SaveSystem.Data.filterUpgradeLevel * filterUpgradeData.valuePerLevel, 0f, 0.65f);
            float valvePenaltyReduction = GetValvePenaltyReduction();
            float effectiveDrain = stage.qualityDrainRate * (1f - filterReduction) * (1f - valvePenaltyReduction);

            if (IsDamClosed)
                CurrentWaterQuality -= effectiveDrain * Time.deltaTime;
            else
                CurrentWaterQuality += stage.qualityRecoverRate * Time.deltaTime;

            CurrentWaterQuality = Mathf.Clamp(CurrentWaterQuality, 0f, 100f);

            UpdateRiverWaterVisual();

            if (CurrentWaterQuality <= 0f)
            {
                FinishRun(false);
                return;
            }

            tickTimer += Time.deltaTime;
            if (tickTimer >= 1.0f)
            {
                tickTimer -= 1.0f;
                ProcessIncomeTick();
            }

            if (CurrentRunMoney >= stage.targetMoney && CurrentWaterQuality >= stage.minWinQuality)
            {
                FinishRun(true);
                return;
            }

            OnEconomyUpdated?.Invoke();
        }

        private void UpdateRiverWaterVisual()
        {
            if (riverRenderer == null) return;
            if (riverPropertyBlock == null) riverPropertyBlock = new MaterialPropertyBlock();

            float qualityRatio = Mathf.Clamp01(CurrentWaterQuality / 100f);
            float pollutionAmount = 1f - qualityRatio;

            riverRenderer.GetPropertyBlock(riverPropertyBlock);
            riverPropertyBlock.SetFloat(PollutionAmountPropertyId, pollutionAmount);
            riverRenderer.SetPropertyBlock(riverPropertyBlock);
        }

        private void ProcessIncomeTick()
        {
            double totalEarned = GetTotalIncomePerSecond();
            if (totalEarned > 0.0)
            {
                CurrentRunMoney += totalEarned;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();

                float mult = IsDamClosed ? GetDamMultiplier() : 1f;
                foreach (var slot in wheelSlots)
                {
                    if (slot != null && slot.IsBuilt && ObjectPooler.Instance != null)
                    {
                        double slotEarn = slot.GetCurrentOutput() * mult;
                        Color popColor = IsDamClosed ? new Color(1f, 0.85f, 0.2f) : new Color(0.3f, 1f, 0.4f);
                        ObjectPooler.Instance.GetPopup(slot.transform.position, "+$" + NumberFormatter.Format(slotEarn), popColor);
                    }
                }
            }

            SaveSystem.Data.lastSavedIncomeRate = totalEarned;
            SaveSystem.Save();
        }

        public float GetMetaTurbineBonus()
        {
            return SaveSystem.Data.turbineUpgradeLevel * turbineUpgradeData.valuePerLevel;
        }

        public float GetWheelSpinMultiplier()
        {
            LevelStageData stage = GetCurrentStage();
            float stageFlow = stage != null ? Mathf.Max(0.6f, stage.flowSpeed) : 1f;
            float speedUpgrade = 1f + SaveSystem.Data.turbineUpgradeLevel * 0.12f;
            float jamMult = ActiveLogJamCount > 0 ? 0.55f : 1f;
            return stageFlow * speedUpgrade * jamMult;
        }

        public float GetCanalWidthMultiplier()
        {
            return 1f + (SaveSystem.Data.flowUpgradeLevel * flowUpgradeData.valuePerLevel);
        }

        public float GetValvePenaltyReduction()
        {
            return Mathf.Clamp(SaveSystem.Data.valveUpgradeLevel * 0.10f, 0f, 0.55f);
        }

        public float GetDamMultiplier()
        {
            float valvePerLvl = valveUpgradeData != null ? valveUpgradeData.valuePerLevel : 0.12f;
            return 1.5f + (SaveSystem.Data.valveUpgradeLevel * valvePerLvl);
        }

        public double GetTotalIncomePerSecond()
        {
            double sum = 0.0;
            foreach (var slot in wheelSlots)
            {
                if (slot != null && slot.IsBuilt)
                    sum += slot.GetCurrentOutput();
            }
            sum *= GetCanalWidthMultiplier();
            if (IsDamClosed) sum *= GetDamMultiplier();
            if (DailyChallengeService.Instance != null) sum *= DailyChallengeService.Instance.IncomeMultiplier;
            if (ActiveLogJamCount > 0) sum *= 0.60;
            return sum;
        }

        public void RegisterLogJam(RiverDebris log)
        {
            if (log != null)
            {
                activeLogJams.Add(log);
                OnEconomyUpdated?.Invoke();
            }
        }

        public void UnregisterLogJam(RiverDebris log)
        {
            if (log != null && activeLogJams.Remove(log))
            {
                OnEconomyUpdated?.Invoke();
            }
        }

        public void ApplyWaterQualityDelta(float delta)
        {
            if (CurrentState != GameState.Playing) return;
            if (delta < 0f && filterUpgradeData != null)
            {
                float filterReduction = Mathf.Clamp(SaveSystem.Data.filterUpgradeLevel * filterUpgradeData.valuePerLevel, 0f, 0.65f);
                delta *= (1f - filterReduction * 0.5f);
            }
            CurrentWaterQuality = Mathf.Clamp(CurrentWaterQuality + delta, 0f, 100f);
            UpdateRiverWaterVisual();
        }

        public void AddBonusRunMoney(double amount)
        {
            if (CurrentState != GameState.Playing || amount <= 0.0) return;
            CurrentRunMoney += amount;
            OnEconomyUpdated?.Invoke();
        }

        public bool TrySpendRunMoney(double amount)
        {
            if (CurrentRunMoney >= amount)
            {
                CurrentRunMoney -= amount;
                OnEconomyUpdated?.Invoke();
                return true;
            }
            return false;
        }

        public void ToggleDam()
        {
            if (CurrentState != GameState.Playing) return;
            IsDamClosed = !IsDamClosed;

            // Update explicit FSM state between Playing and DamClosed
            TransitionFlowState(
                IsDamClosed ? GameFlowState.DamClosed : GameFlowState.Playing,
                IsDamClosed ? "Dam gate closed" : "Dam gate opened");

            // Drive 3-state Animator & physical sluice gate + spillway waterfall VFX
            if (damGateController != null)
            {
                damGateController.SetGateClosed(IsDamClosed);
            }

            // Opening the dam sends a flow surge that flushes debris (stronger with Valve Automation)
            if (!IsDamClosed && ObjectPooler.Instance != null)
            {
                ObjectPooler.Instance.TriggerDamFlowSurge(SaveSystem.Data.valveUpgradeLevel > 0);
            }

            float shakeIntensity = 0.22f * (1f - GetValvePenaltyReduction() * 0.45f);
            TriggerCameraShake(shakeIntensity);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayDamToggle();
            OnEconomyUpdated?.Invoke();
        }

        public void TriggerCameraShake(float duration)
        {
            if (impulseSource != null)
            {
                float force = Mathf.Clamp(duration * 2.4f, 0.15f, 0.85f);
                impulseSource.GenerateImpulseWithForce(force);
            }
            else
            {
                shakeTimer = duration;
            }
        }

        private void FinishRun(bool won)
        {
            activeLogJams.Clear();
            if (ObjectPooler.Instance != null) ObjectPooler.Instance.ReturnAllActiveDebris();

            LevelStageData stage = GetCurrentStage();
            if (won)
            {
                int stars = CurrentWaterQuality >= 80f ? 3 : (CurrentWaterQuality >= 65f ? 2 : 1);
                SaveSystem.Data.levelStars[CurrentLevelIndex] = Mathf.Max(SaveSystem.Data.levelStars[CurrentLevelIndex], stars);
                SaveSystem.Data.bestScores[CurrentLevelIndex] = Math.Max(SaveSystem.Data.bestScores[CurrentLevelIndex], CurrentRunMoney);

                if (CurrentLevelIndex + 1 < stages.Length)
                    SaveSystem.Data.unlockedLevel = Mathf.Max(SaveSystem.Data.unlockedLevel, CurrentLevelIndex + 2);

                LastRunEarnedMetaCoins = stage.completionBonusCoins + Math.Floor(CurrentRunMoney * 0.25);
                SaveSystem.Data.metaCoins += LastRunEarnedMetaCoins;
                SaveSystem.Save();

                if (AudioManager.Instance != null) AudioManager.Instance.PlayWin();
                SetState(GameState.Won);
            }
            else
            {
                LastRunEarnedMetaCoins = Math.Max(15, Math.Floor(CurrentRunMoney * 0.1));
                SaveSystem.Data.metaCoins += LastRunEarnedMetaCoins;
                SaveSystem.Save();

                if (AudioManager.Instance != null) AudioManager.Instance.PlayFail();
                SetState(GameState.Lost);
            }
        }

        public void GrantMockAdDoubleReward()
        {
            if (HasDoubledLastRun) return;
            HasDoubledLastRun = true;
            SaveSystem.Data.metaCoins += LastRunEarnedMetaCoins;
            LastRunEarnedMetaCoins *= 2.0;
            SaveSystem.Save();
            OnEconomyUpdated?.Invoke();
        }

        public bool TryBuyMetaUpgrade(UpgradeType type)
        {
            UpgradeData data = GetUpgradeData(type);
            int lvl = GetUpgradeLevel(type);
            if (lvl >= data.maxLevel) return false;

            int cost = data.GetCostAtLevel(lvl);
            if (SaveSystem.Data.metaCoins >= cost)
            {
                SaveSystem.Data.metaCoins -= cost;
                SetUpgradeLevel(type, lvl + 1);
                SaveSystem.Save();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayUpgrade();
                foreach (var s in wheelSlots) if (s != null) s.RefreshLabel();
                OnEconomyUpdated?.Invoke();
                return true;
            }
            return false;
        }

        public UpgradeData GetUpgradeData(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.WheelTurbineOutput: return turbineUpgradeData;
                case UpgradeType.CanalFlowEfficiency: return flowUpgradeData;
                case UpgradeType.WaterPurifierFilter: return filterUpgradeData;
                case UpgradeType.DamValveAutomation: return valveUpgradeData;
                default: return filterUpgradeData;
            }
        }

        public int GetUpgradeLevel(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.WheelTurbineOutput: return SaveSystem.Data.turbineUpgradeLevel;
                case UpgradeType.CanalFlowEfficiency: return SaveSystem.Data.flowUpgradeLevel;
                case UpgradeType.WaterPurifierFilter: return SaveSystem.Data.filterUpgradeLevel;
                case UpgradeType.DamValveAutomation: return SaveSystem.Data.valveUpgradeLevel;
                default: return SaveSystem.Data.filterUpgradeLevel;
            }
        }

        private void SetUpgradeLevel(UpgradeType type, int newLvl)
        {
            switch (type)
            {
                case UpgradeType.WheelTurbineOutput: SaveSystem.Data.turbineUpgradeLevel = newLvl; break;
                case UpgradeType.CanalFlowEfficiency: SaveSystem.Data.flowUpgradeLevel = newLvl; break;
                case UpgradeType.WaterPurifierFilter: SaveSystem.Data.filterUpgradeLevel = newLvl; break;
                case UpgradeType.DamValveAutomation: SaveSystem.Data.valveUpgradeLevel = newLvl; break;
                default: SaveSystem.Data.filterUpgradeLevel = newLvl; break;
            }
        }

        public double PendingOfflineCoins { get; private set; }
        public double PendingOfflineSeconds { get; private set; }

        private void CheckOfflineEarnings()
        {
            string tickStr = SaveSystem.Data.lastSaveUtcTicks;
            double savedRate = SaveSystem.Data.lastSavedIncomeRate;
            if (long.TryParse(tickStr, out long savedTicks) && savedTicks > 0 && savedRate > 0)
            {
                double elapsed = (DateTime.UtcNow.Ticks - savedTicks) / (double)TimeSpan.TicksPerSecond;
                if (elapsed > 5.0)
                {
                    PendingOfflineSeconds = Math.Min(elapsed, 3600.0);
                    PendingOfflineCoins = Math.Floor(PendingOfflineSeconds * savedRate * 0.5);
                    if (PendingOfflineCoins > 0)
                    {
                        SaveSystem.Data.metaCoins += PendingOfflineCoins;
                        SaveSystem.Save();
                    }
                }
            }
        }

        public void ClearOfflineNotice()
        {
            PendingOfflineCoins = 0;
            OnEconomyUpdated?.Invoke();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveSystem.Save();
        }

        private void OnApplicationQuit()
        {
            SaveSystem.Save();
        }
    }
}
