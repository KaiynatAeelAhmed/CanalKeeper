using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CanalKeeper
{
    public class UIManager : MonoBehaviour
    {
        [Header("Screens")]
        public GameObject splashPanel;
        public GameObject mainMenuPanel;
        public GameObject levelSelectPanel;
        public GameObject gameplayHudPanel;
        public GameObject pausePanel;
        public GameObject endRunPanel;
        public GameObject shopPanel;
        public GameObject settingsPanel;
        public GameObject creditsPanel;
        public GameObject mockAdPanel;
        public GameObject offlineBannerPanel;

        [Header("HUD Elements")]
        public Text hudStageTitleText;
        public Text hudMoneyText;
        public Text hudIncomeRateText;
        public Slider hudCashProgressSlider;
        public Text hudWaterQualityLabel;
        public Text hudDamButtonText;
        public Image hudDamButtonImage;
        public Sprite damOpenSprite;
        public Sprite damClosedSprite;
        public Slider hudWaterQualitySlider;
        public Image hudWaterQualityFill;

        [Header("Splash Screen UI")]
        public RectTransform splashTitleCard;
        public Slider splashLoadingSlider;
        public Text splashLoadingLabel;

        [Header("Meta Currency & Daily Challenge Labels")]
        public Text menuCoinsText;
        public Text shopCoinsText;
        public Text levelSelectCoinsText;
        public Text offlineBannerText;
        public Text menuDailyChallengeText;
        public Text hudDailyChallengeText;

        [Header("Level Select Buttons")]
        public Button[] levelButtons;
        public Text[] levelButtonLabels;
        public Sprite levelUnlockedTileSprite;
        public Sprite levelLockedTileSprite;

        [Header("Shop Upgrade UI")]
        public Text[] shopItemTitles;
        public Text[] shopItemCosts;
        public Button[] shopBuyButtons;

        [Header("End Screen UI")]
        public Text endTitleText;
        public Text endSubtitleText;
        public Image endSubtitleRibbonImage;
        public Text endSummaryText;
        public Image[] endStarIcons;
        public Button watchAdButton;
        public Text watchAdButtonText;
        public Button nextLevelButton;
        public Button defeatRetryPrimaryButton;
        public Button retrySecondaryButton;
        public Button defeatMenuSecondaryButton;
        public Button victoryMenuBottomButton;

        [Header("Mock Ad UI")]
        public Text mockAdCountdownText;
        public Button mockAdCloseButton;

        [Header("Settings UI")]
        public Slider masterVolumeSlider;
        public Slider sfxVolumeSlider;
        public Toggle sfxMuteToggle;

        private void OnEnable()
        {
            WireButton("MainMenuPanel/PlayBtn", OnClickOpenLevelSelect);
            WireButton("MainMenuPanel/LevelsBtn", OnClickOpenLevelSelect);
            WireButton("MainMenuPanel/ShopBtn", OnClickOpenShop);
            WireButton("MainMenuPanel/DailyBtn", OnClickDailyChallenge);
            WireButton("MainMenuPanel/SettingsBtn", OnClickOpenSettings);
            WireButton("MainMenuPanel/CreditsBtn", OnClickOpenCredits);
            WireButton("MainMenuPanel/OfflineBanner/OffOk", OnClickDismissOffline);

            if (levelButtons != null && levelButtons.Length > 0)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    if (levelButtons[i] == null) continue;
                    int idx = i;
                    levelButtons[i].onClick.RemoveAllListeners();
                    levelButtons[i].onClick.AddListener(() => OnClickSelectLevel(idx));
                }
            }
            else
            {
                for (int i = 0; i < 10; i++)
                {
                    int idx = i;
                    WireButton($"LevelSelectPanel/StageBtn_{i + 1}", () => OnClickSelectLevel(idx));
                }
            }
            WireButton("LevelSelectPanel/LvlBackBtn", OnClickOpenMenu);

            for (int i = 0; i < 4; i++)
            {
                int typeIdx = i;
                WireButton($"ShopPanel/UpgradeCard_{i}/BuyBtn", () => OnClickBuyUpgrade(typeIdx));
            }
            WireButton("ShopPanel/ShopBackBtn", OnClickOpenMenu);

            WireButton("SettingsPanel/SetBackBtn", OnClickOpenMenu);
            WireButton("CreditsPanel/CreditsBackBtn", OnClickCloseCredits);

            WireButton("GameplayHUD/PauseBtn", OnClickPause);
            WireButton("GameplayHUD/DamToggleButton", OnClickToggleDam);
            WireButton("GameplayHUD/WheelSlotsHudRow/WheelSlotHudBtn_1", () => OnClickWheelSlotHud(0));
            WireButton("GameplayHUD/WheelSlotsHudRow/WheelSlotHudBtn_2", () => OnClickWheelSlotHud(1));
            WireButton("GameplayHUD/WheelSlotsHudRow/WheelSlotHudBtn_3", () => OnClickWheelSlotHud(2));

            WireButton("PausePanel/ResumeBtn", OnClickResume);
            WireButton("PausePanel/PauseRetryBtn", OnClickRetry);
            WireButton("PausePanel/PauseCreditsBtn", OnClickOpenCredits);
            WireButton("PausePanel/PauseMenuBtn", OnClickOpenMenu);

            WireButton("EndRunPanel/WatchAdBtn", OnClickWatchMockAd);
            WireButton("EndRunPanel/NextLevelBtn", OnClickNextLevel);
            WireButton("EndRunPanel/DefeatRetryPrimaryBtn", OnClickRetry);
            WireButton("EndRunPanel/RetryEndBtn", OnClickRetry);
            WireButton("EndRunPanel/ShopEndBtn", OnClickOpenShop);
            WireButton("EndRunPanel/DefeatMenuSecondaryBtn", OnClickOpenMenu);
            WireButton("EndRunPanel/EndMainMenuBtn", OnClickOpenMenu);
            WireButton("MockAdPanel/CloseAdBtn", OnClickCloseMockAd);
        }

        private void WireButton(string path, UnityAction action)
        {
            GameObject canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null) return;
            Transform t = canvasGo.transform.Find(path);
            if (t == null)
            {
                int slashIdx = path.IndexOf('/');
                string rootName = slashIdx > 0 ? path.Substring(0, slashIdx) : null;
                string leafName = path.Substring(path.LastIndexOf('/') + 1);
                Transform searchRoot = !string.IsNullOrEmpty(rootName) ? canvasGo.transform.Find(rootName) : canvasGo.transform;
                if (searchRoot != null)
                {
                    foreach (Transform child in searchRoot.GetComponentsInChildren<Transform>(true))
                    {
                        if (child.name == leafName)
                        {
                            t = child;
                            break;
                        }
                    }
                }
            }
            if (t != null && t.TryGetComponent<Button>(out Button btn))
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(action);
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnEconomyUpdated += RefreshAllUI;
            }
            if (DailyChallengeService.Instance != null)
            {
                DailyChallengeService.Instance.OnChallengeUpdated += RefreshDailyChallengeBadges;
            }

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.value = SaveSystem.Data.masterVolume;
                masterVolumeSlider.onValueChanged.AddListener(v => {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v);
                });
            }
            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.value = SaveSystem.Data.sfxVolume;
                sfxVolumeSlider.onValueChanged.AddListener(v => {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v);
                });
            }
            if (sfxMuteToggle != null)
            {
                sfxMuteToggle.isOn = SaveSystem.Data.sfxMuted;
                sfxMuteToggle.onValueChanged.AddListener(muted => {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetSfxMuted(muted);
                });
            }

            HandleStateChanged(GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.Splash);
            RefreshDailyChallengeBadges();
            StartCoroutine(AutoAdvanceSplash());
        }

        private void OnDestroy()
        {
            if (DailyChallengeService.Instance != null)
            {
                DailyChallengeService.Instance.OnChallengeUpdated -= RefreshDailyChallengeBadges;
            }
        }

        private void RefreshDailyChallengeBadges()
        {
            string msg = DailyChallengeService.Instance != null
                ? DailyChallengeService.Instance.BannerText
                : "Offline mode — playing standard rules";
            bool isOnline = DailyChallengeService.Instance != null && DailyChallengeService.Instance.IsOnline;
            Color badgeColor = isOnline ? new Color(1f, 0.92f, 0.45f) : new Color(0.84f, 0.90f, 0.96f);

            if (menuDailyChallengeText != null)
            {
                menuDailyChallengeText.text = msg;
                menuDailyChallengeText.color = badgeColor;
            }
            if (hudDailyChallengeText != null)
            {
                hudDailyChallengeText.text = msg;
                hudDailyChallengeText.color = badgeColor;
            }
        }

        private IEnumerator AutoAdvanceSplash()
        {
            const float totalDuration = 2.0f;
            float elapsed = 0f;

            if (splashTitleCard != null)
            {
                splashTitleCard.localScale = Vector3.one * 0.80f;
            }
            if (splashLoadingSlider != null)
            {
                splashLoadingSlider.value = 0f;
            }

            while (elapsed < totalDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / totalDuration);

                // Smooth gentle scale-in on the title card over the first 0.65s
                if (splashTitleCard != null)
                {
                    float scaleT = Mathf.Clamp01(elapsed / 0.65f);
                    float eased = 1f - Mathf.Pow(1f - scaleT, 3f);
                    splashTitleCard.localScale = Vector3.Lerp(Vector3.one * 0.80f, Vector3.one, eased);
                }

                // Smoothly animate the Kenney loading bar over 2 seconds
                if (splashLoadingSlider != null)
                {
                    splashLoadingSlider.value = Mathf.SmoothStep(0f, 1f, progress);
                }

                if (splashLoadingLabel != null)
                {
                    splashLoadingLabel.text = progress < 0.95f
                        ? $"Loading Riverside Village... {Mathf.RoundToInt(progress * 100f)}%"
                        : "Ready!";
                }

                yield return null;
            }

            if (splashTitleCard != null) splashTitleCard.localScale = Vector3.one;
            if (splashLoadingSlider != null) splashLoadingSlider.value = 1f;

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Splash)
            {
                GameManager.Instance.SetState(GameState.MainMenu);
            }
        }

        private void HandleStateChanged(GameState state)
        {
            // Exclusive visibility: turn ALL panels off first so zero ghost UI can overlap
            if (splashPanel != null) splashPanel.SetActive(false);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
            if (gameplayHudPanel != null) gameplayHudPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (endRunPanel != null) endRunPanel.SetActive(false);
            if (shopPanel != null) shopPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (mockAdPanel != null) mockAdPanel.SetActive(false);
            if (offlineBannerPanel != null) offlineBannerPanel.SetActive(false);

            // Enable ONLY the single screen matching the active state
            switch (state)
            {
                case GameState.Splash:
                    if (splashPanel != null) splashPanel.SetActive(true);
                    break;
                case GameState.MainMenu:
                    if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
                    break;
                case GameState.LevelSelect:
                    if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
                    break;
                case GameState.Shop:
                    if (shopPanel != null) shopPanel.SetActive(true);
                    break;
                case GameState.Settings:
                    if (settingsPanel != null) settingsPanel.SetActive(true);
                    break;
                case GameState.Playing:
                    if (gameplayHudPanel != null) gameplayHudPanel.SetActive(true);
                    break;
                case GameState.Paused:
                    if (pausePanel != null) pausePanel.SetActive(true);
                    break;
                case GameState.Won:
                case GameState.Lost:
                    if (endRunPanel != null) endRunPanel.SetActive(true);
                    break;
            }

            if (offlineBannerPanel != null && GameManager.Instance != null)
            {
                bool showOffline = (state == GameState.MainMenu && GameManager.Instance.PendingOfflineCoins > 0);
                offlineBannerPanel.SetActive(showOffline);
                if (showOffline && offlineBannerText != null)
                {
                    offlineBannerText.text = $"Offline Earnings: +{NumberFormatter.Format(GameManager.Instance.PendingOfflineCoins)} Coins ({Mathf.FloorToInt((float)GameManager.Instance.PendingOfflineSeconds)}s away)";
                }
            }

            RefreshAllUI();
        }

        public void RefreshAllUI()
        {
            if (GameManager.Instance == null) return;
            GameManager gm = GameManager.Instance;

            string coinsUpper = $"COINS: {NumberFormatter.Format(SaveSystem.Data.metaCoins)}";
            if (menuCoinsText != null) menuCoinsText.text = coinsUpper;
            if (levelSelectCoinsText != null) levelSelectCoinsText.text = coinsUpper;
            if (shopCoinsText != null) shopCoinsText.text = $"Coins: {NumberFormatter.Format(SaveSystem.Data.metaCoins)}";
            RefreshDailyChallengeBadges();

            LevelStageData stage = gm.GetCurrentStage();
            if (hudStageTitleText != null) hudStageTitleText.text = stage.stageTitle.ToUpperInvariant();
            if (hudMoneyText != null) hudMoneyText.text = $"${NumberFormatter.Format(gm.CurrentRunMoney)} / ${NumberFormatter.Format(stage.targetMoney)}";
            if (hudIncomeRateText != null) hudIncomeRateText.text = $"+${NumberFormatter.Format(gm.GetTotalIncomePerSecond())}/s";
            if (hudCashProgressSlider != null)
            {
                float progress = stage.targetMoney > 0.0 ? Mathf.Clamp01((float)(gm.CurrentRunMoney / stage.targetMoney)) : 0f;
                hudCashProgressSlider.value = progress;
            }
            if (hudWaterQualityLabel != null)
                hudWaterQualityLabel.text = $"WATER QUALITY: {Mathf.RoundToInt(gm.CurrentWaterQuality)}%";
            if (hudWaterQualitySlider != null) hudWaterQualitySlider.value = gm.CurrentWaterQuality / 100f;
            if (hudWaterQualityFill != null)
                hudWaterQualityFill.color = gm.CurrentWaterQuality < 30f
                    ? new Color(1.0f, 0.30f, 0.25f, 1f)
                    : new Color(0.24f, 0.90f, 1.0f, 1f);
            if (hudDamButtonImage != null && damOpenSprite != null && damClosedSprite != null)
            {
                hudDamButtonImage.sprite = gm.IsDamClosed ? damClosedSprite : damOpenSprite;
                hudDamButtonImage.color = Color.white;
                if (hudDamButtonText != null) hudDamButtonText.gameObject.SetActive(false);
            }
            else if (hudDamButtonText != null)
            {
                hudDamButtonText.gameObject.SetActive(true);
                hudDamButtonText.text = gm.IsDamClosed
                    ? $"DAM: CLOSED (+{Mathf.RoundToInt((gm.GetDamMultiplier() - 1f) * 100)}% Income)"
                    : "DAM: OPEN (Normal Flow)";
            }

            if (levelButtons != null && gm.stages != null)
            {
                for (int i = 0; i < levelButtons.Length && i < gm.stages.Length; i++)
                {
                    Button btn = levelButtons[i];
                    if (btn == null) continue;
                    bool unlocked = (i + 1) <= SaveSystem.Data.unlockedLevel;
                    btn.interactable = unlocked;

                    int stars = i < SaveSystem.Data.levelStars.Length ? SaveSystem.Data.levelStars[i] : 0;

                    if (levelUnlockedTileSprite != null && levelLockedTileSprite != null)
                    {
                        if (btn.TryGetComponent<Image>(out Image cardImg))
                        {
                            cardImg.sprite = unlocked ? levelUnlockedTileSprite : levelLockedTileSprite;
                            cardImg.color = Color.white;
                        }

                        Transform numTr = btn.transform.Find("NumberImg");
                        if (numTr != null) numTr.gameObject.SetActive(unlocked);

                        Transform lockTr = btn.transform.Find("PadlockImg");
                        if (lockTr != null) lockTr.gameObject.SetActive(!unlocked);

                        Transform starsTr = btn.transform.Find("StarsRow");
                        if (starsTr != null)
                        {
                            starsTr.gameObject.SetActive(unlocked);
                            if (unlocked)
                            {
                                for (int s = 0; s < 3; s++)
                                {
                                    Transform st = starsTr.Find($"Star_{s + 1}");
                                    if (st != null && st.TryGetComponent<Image>(out Image sImg))
                                    {
                                        sImg.color = (s < stars)
                                            ? Color.white
                                            : new Color(0.22f, 0.16f, 0.12f, 0.45f);
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        if (btn.TryGetComponent<Image>(out Image cardImg))
                        {
                            cardImg.color = unlocked
                                ? (i >= 8 ? new Color(1.0f, 0.78f, 0.28f, 1f) : new Color(0.28f, 0.72f, 0.98f, 1f))
                                : new Color(0.18f, 0.24f, 0.34f, 0.90f);
                        }

                        string starStr = new string('★', stars) + new string('☆', 3 - stars);

                        if (levelButtonLabels != null && i < levelButtonLabels.Length && levelButtonLabels[i] != null)
                        {
                            string shortTitle = gm.stages[i].stageTitle;
                            int colonIdx = shortTitle.IndexOf(':');
                            if (colonIdx >= 0 && colonIdx + 1 < shortTitle.Length)
                                shortTitle = shortTitle.Substring(colonIdx + 1).Trim();

                            levelButtonLabels[i].text = unlocked
                                ? $"{shortTitle}\n${NumberFormatter.Format(gm.stages[i].targetMoney)}\n{starStr}"
                                : $"LOCKED\nLevel {i + 1}\n☆☆☆";
                            levelButtonLabels[i].color = unlocked ? Color.white : new Color(0.65f, 0.72f, 0.82f, 0.85f);
                        }
                    }
                }
            }

            UpgradeType[] types =
            {
                UpgradeType.WheelTurbineOutput,
                UpgradeType.CanalFlowEfficiency,
                UpgradeType.WaterPurifierFilter,
                UpgradeType.DamValveAutomation
            };
            if (shopItemTitles != null)
            {
                for (int i = 0; i < types.Length && i < shopItemTitles.Length; i++)
                {
                    UpgradeData data = gm.GetUpgradeData(types[i]);
                    if (data == null || shopItemTitles[i] == null) continue;
                    int lvl = gm.GetUpgradeLevel(types[i]);
                    int cost = data.GetCostAtLevel(lvl);
                    shopItemTitles[i].text = $"{data.upgradeName} (Lvl {lvl}/{data.maxLevel})\n{data.description}";
                    if (shopItemCosts != null && i < shopItemCosts.Length && shopItemCosts[i] != null)
                        shopItemCosts[i].text = lvl >= data.maxLevel ? "MAXED" : $"Upgrade: {NumberFormatter.Format(cost)} Coins";
                    if (shopBuyButtons != null && i < shopBuyButtons.Length && shopBuyButtons[i] != null)
                        shopBuyButtons[i].interactable = (lvl < data.maxLevel && SaveSystem.Data.metaCoins >= cost);
                }
            }

            if (offlineBannerPanel != null && gm.PendingOfflineCoins <= 0)
            {
                offlineBannerPanel.SetActive(false);
            }

            if (gm.CurrentState == GameState.Won || gm.CurrentState == GameState.Lost)
            {
                bool won = gm.CurrentState == GameState.Won;
                if (endTitleText != null)
                {
                    endTitleText.text = won ? "STAGE COMPLETE!" : "GAME OVER!";
                    endTitleText.color = Color.white;
                    endTitleText.fontStyle = FontStyle.Bold;
                    endTitleText.rectTransform.localRotation = Quaternion.Euler(0f, 0f, won ? 1.2f : -1.2f);

                    UITextGradient grad = endTitleText.GetComponent<UITextGradient>();
                    if (grad == null) grad = endTitleText.gameObject.AddComponent<UITextGradient>();
                    if (won)
                    {
                        grad.topColor = new Color32(255, 248, 178, 255);    // bright sunlit cream-gold
                        grad.bottomColor = new Color32(255, 184, 28, 255);  // warm bubbly gold-yellow
                    }
                    else
                    {
                        grad.topColor = new Color32(255, 224, 102, 255);    // bright yellow
                        grad.bottomColor = new Color32(255, 87, 51, 255);   // warm coral-orange
                    }
                    endTitleText.SetVerticesDirty();

                    // Remove any stacked duplicate Outline/Shadow components so zero ghosting occurs
                    Outline[] outlines = endTitleText.GetComponents<Outline>();
                    for (int o = 1; o < outlines.Length; o++) Destroy(outlines[o]);
                    Outline outline = outlines.Length > 0 ? outlines[0] : endTitleText.gameObject.AddComponent<Outline>();
                    outline.effectColor = won
                        ? new Color(0.04f, 0.08f, 0.20f, 0.96f)
                        : new Color(0.20f, 0.07f, 0.03f, 0.96f);
                    outline.effectDistance = new Vector2(1.8f, -1.8f);

                    Shadow[] shadows = endTitleText.GetComponents<Shadow>();
                    Shadow dropShadow = null;
                    foreach (Shadow sh in shadows)
                    {
                        if (sh is Outline) continue;
                        if (dropShadow == null) dropShadow = sh;
                        else Destroy(sh);
                    }
                    if (dropShadow == null) dropShadow = endTitleText.gameObject.AddComponent<Shadow>();
                    dropShadow.effectColor = new Color(0.02f, 0.04f, 0.10f, 0.65f);
                    dropShadow.effectDistance = new Vector2(0f, -3.5f);

                    UIMenuPolishAnimator anim = endTitleText.GetComponent<UIMenuPolishAnimator>();
                    if (anim == null) anim = endTitleText.gameObject.AddComponent<UIMenuPolishAnimator>();
                    anim.motionType = won ? UIPolishMotionType.VictoryPop : UIPolishMotionType.WobbleShake;
                    anim.speed = won ? 2.4f : 3.0f;
                    anim.amplitude = 0.05f;
                }

                if (endSubtitleText != null)
                {
                    endSubtitleText.text = won ? "DAM GOOD JOB!" : "DRIED OUT!";
                    endSubtitleText.color = Color.white;
                }
                if (endSubtitleRibbonImage != null)
                {
                    endSubtitleRibbonImage.color = won
                        ? new Color(0.18f, 0.62f, 0.94f, 1f)
                        : new Color(0.84f, 0.24f, 0.18f, 1f);
                }

                // Update 3 big shiny gold stars based on performance
                if (endStarIcons != null && endStarIcons.Length > 0)
                {
                    int earnedStars = 0;
                    if (won)
                    {
                        earnedStars = gm.CurrentWaterQuality >= 80f ? 3 : (gm.CurrentWaterQuality >= 65f ? 2 : 1);
                    }
                    for (int s = 0; s < endStarIcons.Length; s++)
                    {
                        if (endStarIcons[s] == null) continue;
                        bool filled = s < earnedStars;
                        endStarIcons[s].color = filled
                            ? new Color(1.0f, 0.90f, 0.25f, 1f)
                            : new Color(0.18f, 0.24f, 0.34f, 0.55f);
                        if (endStarIcons[s].TryGetComponent<UIMenuPolishAnimator>(out var starAnim))
                        {
                            starAnim.enabled = filled;
                        }
                    }
                }

                if (endSummaryText != null)
                {
                    endSummaryText.supportRichText = true;
                    endSummaryText.text = won
                        ? $"<color=#9BFF9E>Final Cash: ${NumberFormatter.Format(gm.CurrentRunMoney)}</color>   •   <color=#8CEEFF>Water Quality: {Mathf.RoundToInt(gm.CurrentWaterQuality)}%</color>\n<color=#FFE67A>Reward Earned: +{NumberFormatter.Format(gm.LastRunEarnedMetaCoins)} Coins</color>"
                        : $"<color=#FFB38A>Water Quality dropped to 0%!</color>\n<color=#FFE67A>Consolation Reward: +{NumberFormatter.Format(gm.LastRunEarnedMetaCoins)} Coins</color>";
                }
                if (watchAdButton != null)
                {
                    watchAdButton.interactable = !gm.HasDoubledLastRun;
                    if (watchAdButton.TryGetComponent<Image>(out Image adImg))
                    {
                        adImg.color = gm.HasDoubledLastRun ? new Color(0.6f, 0.6f, 0.6f, 0.75f) : Color.white;
                    }
                }
                if (watchAdButtonText != null && watchAdButtonText.gameObject.activeSelf)
                    watchAdButtonText.text = gm.HasDoubledLastRun ? "2X REWARD CLAIMED!" : "▶ WATCH AD FOR 2X COINS (+3s)";

                // Dynamic Victory vs Defeat button hierarchy
                if (nextLevelButton != null)
                    nextLevelButton.gameObject.SetActive(won && (gm.CurrentLevelIndex + 1) < gm.stages.Length);
                if (defeatRetryPrimaryButton != null)
                    defeatRetryPrimaryButton.gameObject.SetActive(!won);
                if (retrySecondaryButton != null)
                    retrySecondaryButton.gameObject.SetActive(won);
                if (defeatMenuSecondaryButton != null)
                    defeatMenuSecondaryButton.gameObject.SetActive(!won);
                if (victoryMenuBottomButton != null)
                    victoryMenuBottomButton.gameObject.SetActive(won);
            }
        }

        public void OnClickOpenMenu() => GameManager.Instance.SetState(GameState.MainMenu);
        public void OnClickQuickPlay()
        {
            if (GameManager.Instance == null) return;
            int targetIdx = Mathf.Clamp(SaveSystem.Data.unlockedLevel - 1, 0, Mathf.Max(0, GameManager.Instance.stages.Length - 1));
            GameManager.Instance.StartLevel(targetIdx);
        }
        public void OnClickOpenLevelSelect() => GameManager.Instance.SetState(GameState.LevelSelect);
        public void OnClickOpenShop() => GameManager.Instance.SetState(GameState.Shop);
        public void OnClickDailyChallenge()
        {
            if (DailyChallengeService.Instance != null)
            {
                DailyChallengeService.Instance.RefreshDailyChallenge();
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
            RefreshDailyChallengeBadges();
        }
        public void OnClickOpenSettings() => GameManager.Instance.SetState(GameState.Settings);
        public void OnClickOpenCredits() { if (creditsPanel != null) creditsPanel.SetActive(true); }
        public void OnClickCloseCredits() { if (creditsPanel != null) creditsPanel.SetActive(false); }
        public void OnClickPause() => GameManager.Instance.SetState(GameState.Paused);
        public void OnClickResume() => GameManager.Instance.SetState(GameState.Playing);
        public void OnClickRetry() => GameManager.Instance.StartLevel(GameManager.Instance.CurrentLevelIndex);
        public void OnClickNextLevel() => GameManager.Instance.StartLevel(GameManager.Instance.CurrentLevelIndex + 1);
        public void OnClickToggleDam() => GameManager.Instance.ToggleDam();
        public void OnClickWheelSlotHud(int slotIndex)
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing) return;
            if (GameManager.Instance.wheelSlots != null && slotIndex >= 0 && slotIndex < GameManager.Instance.wheelSlots.Count)
            {
                WaterWheelSlot slot = GameManager.Instance.wheelSlots[slotIndex];
                if (slot != null) slot.OnSlotClicked();
            }
        }
        public void OnClickDismissOffline()
        {
            if (GameManager.Instance != null) GameManager.Instance.ClearOfflineNotice();
            if (offlineBannerPanel != null) offlineBannerPanel.SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
            RefreshAllUI();
        }

        public void OnClickSelectLevel(int idx) => GameManager.Instance.StartLevel(idx);
        public void OnClickBuyUpgrade(int typeIndex) => GameManager.Instance.TryBuyMetaUpgrade((UpgradeType)typeIndex);

        public void OnClickWatchMockAd()
        {
            if (mockAdPanel != null)
            {
                mockAdPanel.SetActive(true);
                StartCoroutine(RunMockAdRoutine());
            }
        }

        private IEnumerator RunMockAdRoutine()
        {
            if (mockAdCloseButton != null) mockAdCloseButton.interactable = false;
            for (int sec = 3; sec >= 1; sec--)
            {
                if (mockAdCountdownText != null)
                    mockAdCountdownText.text = $"SPONSORED AD PLAYING...\nReward unlocks in {sec}s";
                yield return new WaitForSecondsRealtime(1f);
            }

            if (mockAdCountdownText != null)
                mockAdCountdownText.text = "AD COMPLETE! 2X COINS GRANTED!";
            if (mockAdCloseButton != null) mockAdCloseButton.interactable = true;

            if (GameManager.Instance != null) GameManager.Instance.GrantMockAdDoubleReward();
        }

        public void OnClickCloseMockAd()
        {
            if (mockAdPanel != null) mockAdPanel.SetActive(false);
        }
    }
}