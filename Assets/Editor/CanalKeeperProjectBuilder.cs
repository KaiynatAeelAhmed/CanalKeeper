using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CanalKeeper;

[InitializeOnLoad]
public static class CanalKeeperProjectBuilder
{
    private const string ScenePath = "Assets/Scenes/CanalKeeper_Main.unity";
    private const string ArtMaterialsDir = "Assets/Art/Materials";
    private const string UrpAssetPath = "Assets/Art/Materials/CanalKeeper_URPAsset.asset";
    private const string UrpRendererPath = "Assets/Art/Materials/CanalKeeper_URPAsset_Renderer.asset";
    private const string VolumeProfilePath = "Assets/Art/Materials/CanalKeeper_GlobalVolumeProfile.asset";
    private const string WaterShaderName = "CanalKeeper/StylizedCanalWater";
    private const string WaterMaterialPath = "Assets/Art/Materials/CanalWater_Mat.mat";
    private const string PreferredSkyboxPath = "Assets/Fantasy Skybox FREE/Panoramics/FS002/FS002_Day.mat";
    private const string VillageRootName = "Environment_RiversideVillage";
    private const string NatureFbxDir = "Assets/Art/Models/Nature/FBX (Unity)";
    private const string NatureTexDir = "Assets/Art/Models/Nature/Textures";
    private const string BuildingsFbxDir = "Assets/Art/Models/Buildings";
    private const string BuildingsTexPath = "Assets/Art/Models/Buildings/Textures/colormap.png";
    private const string VillageBuildingsMatPath = "Assets/Art/Materials/VillageBuildings_URP.mat";
    private const string KenneyPillSpritePath = "Assets/Art/UI/Grey/Double/button_rectangle_flat.png";
    private const string KenneyBorderSpritePath = "Assets/Art/UI/Grey/Double/button_rectangle_border.png";
    private const string KenneyGreyDepthPath = "Assets/Art/UI/Grey/Double/button_rectangle_depth_flat.png";
    private const string KenneyBlueBtnPath = "Assets/Art/UI/Blue/Double/button_rectangle_depth_gloss.png";
    private const string KenneyGreenBtnPath = "Assets/Art/UI/Green/Double/button_rectangle_depth_gloss.png";
    private const string KenneyYellowBtnPath = "Assets/Art/UI/Yellow/Double/button_rectangle_depth_gloss.png";
    private const string KenneyRedBtnPath = "Assets/Art/UI/Red/Double/button_rectangle_depth_gloss.png";
    private const string KenneySquareBlueBtnPath = "Assets/Art/UI/Blue/Double/button_square_depth_gloss.png";
    private const string KenneySliderBgPath = "Assets/Art/UI/Yellow/Double/slide_horizontal_grey.png";
    private const string KenneySliderFillPath = "Assets/Art/UI/Blue/Double/slide_horizontal_color.png";
    private const string KenneyStarPath = "Assets/Art/UI/Yellow/Double/star.png";
    private const string KenneyCoinRoundPath = "Assets/Art/UI/Yellow/Double/button_round_depth_gloss.png";
    private const string KenneyBlueRoundPath = "Assets/Art/UI/Blue/Double/button_round_gloss.png";
    private const string KenneyPlayIconPath = "Assets/Art/UI/Extra/Double/icon_play_light.png";
    private const string KenneyGreyGlossPath = "Assets/Art/UI/Grey/Double/button_rectangle_depth_gloss.png";
    private const string MainMenuBgAssetPath = "Assets/Art/UI/MainMenu_BG.jpeg";
    private const string MainMenuLogoAssetPath = "Assets/Art/UI/CanalKeeper_Logo.png";
    private const string LevelSpritesheetPath = "Assets/Art/UI/LevelUI_Spritesheet.png";
    private const string CustomButtonsSheetPath = "Assets/Art/UI/CanalKeeper_Buttons.png";
    private const string TopHudBackingName = "TopHudBackingBar";
    private const float WheelSlotClearRadius = 2.5f;

    private const string LevelsFolder = "Assets/ScriptableObjects/Levels";
    private const string Level10AssetPath = "Assets/ScriptableObjects/Levels/Level_10.asset";
    private const string ValveUpgradeAssetPath = "Assets/ScriptableObjects/Upgrade_DamValve.asset";
    private const string AnimationsFolder = "Assets/Art/Animations";
    private const string DamGateControllerPath = "Assets/Art/Animations/DamGate.controller";

    static CanalKeeperProjectBuilder()
    {
        EditorApplication.delayCall += TryAutoApplyOnEditorReady;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += TryAutoApplyOnEditorReady;
            }
        };
    }

    private static void TryAutoApplyOnEditorReady()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (!File.Exists(ScenePath))
        {
            BuildCompleteProject();
        }
        else if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset)
                 || !File.Exists(WaterMaterialPath)
                 || !File.Exists(VolumeProfilePath)
                 || !File.Exists(VillageBuildingsMatPath)
                 || !File.Exists(Level10AssetPath)
                 || !File.Exists(ValveUpgradeAssetPath)
                 || !File.Exists(DamGateControllerPath)
                 || NeedsMaterialOrVillageUpgrade())
        {
            ApplyURPAndVisualsToScene();
        }
    }

    private static bool NeedsMaterialOrVillageUpgrade()
    {
        Material groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Ground.mat");
        if (groundMat != null && groundMat.shader != null && !groundMat.shader.name.StartsWith("Universal Render Pipeline/"))
            return true;

        if (GameObject.Find(VillageRootName) == null)
            return true;

        UIManager ui = Object.FindFirstObjectByType<UIManager>();
        if (ui != null && (ui.creditsPanel == null || ui.sfxMuteToggle == null || ui.levelButtons == null || ui.levelButtons.Length < 10 || ui.shopBuyButtons == null || ui.shopBuyButtons.Length < 4))
            return true;

        if (Object.FindFirstObjectByType<RiverDebrisSpawner>() == null)
            return true;

        if (Object.FindFirstObjectByType<DamGateController>() == null)
            return true;

        if (Object.FindFirstObjectByType<CinemachineCamera>() == null)
            return true;

        if (Object.FindFirstObjectByType<DailyChallengeService>() == null)
            return true;

        if (Object.FindFirstObjectByType<MenuCameraDrift>() == null)
            return true;

        if (ui != null && (ui.menuDailyChallengeText == null || ui.hudDailyChallengeText == null || ui.splashLoadingSlider == null || ui.splashTitleCard == null))
            return true;

        if (ui != null && ui.mainMenuPanel != null
            && (ui.mainMenuPanel.transform.Find("FooterCredit") == null
                || ui.mainMenuPanel.transform.Find("MenuButtonStack") == null
                || FindChildRecursive(ui.mainMenuPanel.transform, "CanalKeeperLogo") == null))
            return true;

        if (ui != null && (ui.levelSelectCoinsText == null || ui.endStarIcons == null || ui.endStarIcons.Length < 3 || ui.levelUnlockedTileSprite == null || ui.endSubtitleText == null || ui.damOpenSprite == null))
            return true;

        TextureImporter btnImp = AssetImporter.GetAtPath(CustomButtonsSheetPath) as TextureImporter;
        if (btnImp != null && !btnImp.mipmapEnabled)
            return true;

        if (ui != null && (ui.gameplayHudPanel != null && ui.gameplayHudPanel.transform.Find("HudCashCard") == null))
            return true;

        if (ui != null && ui.endRunPanel != null)
        {
            Transform cardTr = ui.endRunPanel.transform.Find("EndRunCard");
            if (cardTr != null && cardTr.TryGetComponent<RectTransform>(out RectTransform cRt) && cRt.sizeDelta.y > 1220f)
                return true;
        }

        return false;
    }

    [MenuItem("CanalKeeper/Apply URP, Lighting & Stylized Water")]
    [MenuItem("CanalKeeper/Upgrade Materials & Build Riverside Village")]
    [MenuItem("CanalKeeper/Polish Wheel Slots, Labels & Top HUD")]
    [MenuItem("CanalKeeper/Upgrade Content (10 Levels, 4 Upgrades, Credits & Debris)")]
    [MenuItem("CanalKeeper/Setup Dam Animator, Cinemachine & Settings")]
    [MenuItem("CanalKeeper/Apply Daily Challenge & Cozy Kenney UI Makeover")]
    [MenuItem("CanalKeeper/Overhaul Live 3D Splash & Main Menu")]
    [MenuItem("CanalKeeper/Redesign Premium Main Menu")]
    [MenuItem("CanalKeeper/Optimize UI Sprites, Anti-Aliasing & Crispness")]
    public static void ApplyURPAndVisualsToScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(ArtMaterialsDir);
        Directory.CreateDirectory("Assets/Art/Shaders");
        Directory.CreateDirectory("Assets/ScriptableObjects");
        Directory.CreateDirectory(LevelsFolder);
        Directory.CreateDirectory(AnimationsFolder);

        EnsureURPPipelineConfigured();
        Material waterMat = CreateOrUpdateWaterMaterial();

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || activeScene.path != ScenePath)
        {
            if (File.Exists(ScenePath))
            {
                activeScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                BuildCompleteProject();
                return;
            }
        }

        ConvertAllProjectMaterialsToURP();
        OptimizeAllUISpritesAndVisualCrispness();
        ConfigureSceneLightingSkyboxAndVolume();
        ApplyWaterMaterialToSceneRiver(waterMat);
        BuildRiversideVillageEnvironment();
        ClearPropsAroundWheelSlots(WheelSlotClearRadius);
        ConfigureFlatteringCameraAngle();
        PolishFloatingWheelLabels();
        PolishTopHUDReadability();
        UpgradeGameContentAndUIInScene();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene, ScenePath);
        EnsureSceneInBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CanalKeeper] Full upgrade applied (10 Levels, 4 Upgrades, 3 Wheel Evolutions, Credits, Splash, & 4 Pooled Debris) and scene saved!");
    }

    [MenuItem("CanalKeeper/Rebuild Complete Assignment 4 Scene & Assets")]
    public static void BuildCompleteProject()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/ScriptableObjects");
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory(ArtMaterialsDir);
        Directory.CreateDirectory("Assets/Art/Shaders");

        EnsureURPPipelineConfigured();

        UpgradeData upgTurbine = CreateOrLoadAsset<UpgradeData>("Assets/ScriptableObjects/Upgrade_Turbine.asset");
        upgTurbine.upgradeId = "turbine";
        upgTurbine.upgradeName = "Turbine Blades";
        upgTurbine.description = "+4 $/s base output per wheel";
        upgTurbine.upgradeType = UpgradeType.WheelTurbineOutput;
        upgTurbine.baseCost = 80;
        upgTurbine.costGrowth = 1.5f;
        upgTurbine.valuePerLevel = 4f;
        EditorUtility.SetDirty(upgTurbine);

        UpgradeData upgFlow = CreateOrLoadAsset<UpgradeData>("Assets/ScriptableObjects/Upgrade_DamFlow.asset");
        upgFlow.upgradeId = "flow";
        upgFlow.upgradeName = "Dam Overdrive";
        upgFlow.description = "+15% Dam Closed income multiplier";
        upgFlow.upgradeType = UpgradeType.CanalFlowEfficiency;
        upgFlow.baseCost = 100;
        upgFlow.costGrowth = 1.55f;
        upgFlow.valuePerLevel = 0.15f;
        EditorUtility.SetDirty(upgFlow);

        UpgradeData upgFilter = CreateOrLoadAsset<UpgradeData>("Assets/ScriptableObjects/Upgrade_BioFilter.asset");
        upgFilter.upgradeId = "filter";
        upgFilter.upgradeName = "Bio-Filter Gate";
        upgFilter.description = "-12% Water Quality drain rate";
        upgFilter.upgradeType = UpgradeType.WaterPurifierFilter;
        upgFilter.baseCost = 90;
        upgFilter.costGrowth = 1.5f;
        upgFilter.valuePerLevel = 0.12f;
        EditorUtility.SetDirty(upgFilter);

        LevelStageData[] stages = new LevelStageData[5];
        string[] names = {
            "Level 1: Village Brook",
            "Level 2: Mill Valley",
            "Level 3: Stone Gorge",
            "Level 4: Iron Aqueduct",
            "Level 5: Grand Hydro Dam"
        };
        double[] targets = { 500, 1100, 2200, 4200, 8000 };
        double[] starts = { 60, 100, 150, 220, 320 };
        float[] drains = { 5.0f, 6.0f, 7.0f, 8.0f, 9.5f };
        int[] bonuses = { 120, 220, 380, 600, 1000 };
        Color[] grounds = {
            new Color(0.32f, 0.68f, 0.30f),
            new Color(0.28f, 0.60f, 0.38f),
            new Color(0.45f, 0.55f, 0.35f),
            new Color(0.38f, 0.48f, 0.42f),
            new Color(0.25f, 0.52f, 0.48f)
        };
        for (int i = 0; i < 5; i++)
        {
            LevelStageData st = CreateOrLoadAsset<LevelStageData>($"Assets/ScriptableObjects/Stage_{i + 1}.asset");
            st.levelNumber = i + 1;
            st.stageTitle = names[i];
            st.startingMoney = starts[i];
            st.targetMoney = targets[i];
            st.qualityDrainRate = drains[i];
            st.qualityRecoverRate = 4.5f;
            st.minWinQuality = 50f;
            st.completionBonusCoins = bonuses[i];
            st.groundColor = grounds[i];
            EditorUtility.SetDirty(st);
            stages[i] = st;
        }
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        Camera cam = Camera.main;
        cam.transform.position = new Vector3(0f, 9.5f, -8.5f);
        cam.transform.rotation = Quaternion.Euler(46f, 0f, 0f);
        cam.backgroundColor = new Color(0.12f, 0.22f, 0.34f);

        Shader stdShader = Shader.Find("Universal Render Pipeline/Lit");
        if (stdShader == null) stdShader = Shader.Find("Standard");

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(3f, 1f, 4f);
        Material matGround = new Material(stdShader) { color = grounds[0] };
        AssetDatabase.CreateAsset(matGround, "Assets/Materials/Mat_Ground.mat");
        ground.GetComponent<Renderer>().sharedMaterial = matGround;

        GameObject river = GameObject.CreatePrimitive(PrimitiveType.Cube);
        river.name = "River";
        river.transform.position = new Vector3(0f, 0.05f, 0f);
        river.transform.localScale = new Vector3(3.4f, 0.12f, 24f);
        Material matRiver = CreateOrUpdateWaterMaterial();
        river.GetComponent<Renderer>().sharedMaterial = matRiver;

        GameObject dam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dam.name = "DamWall";
        dam.transform.position = new Vector3(0f, 0.55f, 4.8f);
        dam.transform.localScale = new Vector3(4.4f, 1.1f, 0.8f);
        Material matDam = new Material(stdShader) { color = new Color(0.45f, 0.45f, 0.48f) };
        AssetDatabase.CreateAsset(matDam, "Assets/Materials/Mat_Dam.mat");
        dam.GetComponent<Renderer>().sharedMaterial = matDam;

        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();

        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (builtinFont == null) builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject sysObj = new GameObject("GameSystems");
        GameManager gm = sysObj.AddComponent<GameManager>();
        sysObj.AddComponent<AudioManager>();
        ObjectPooler pooler = sysObj.AddComponent<ObjectPooler>();
        UIManager ui = sysObj.AddComponent<UIManager>();

        gm.stages = stages;
        gm.turbineUpgradeData = upgTurbine;
        gm.flowUpgradeData = upgFlow;
        gm.filterUpgradeData = upgFilter;
        gm.riverRenderer = river.GetComponent<Renderer>();
        gm.groundRenderer = ground.GetComponent<Renderer>();
        gm.cameraTransform = cam.transform;

        GameObject poolContainer = new GameObject("PooledPopups");
        poolContainer.transform.SetParent(canvasObj.transform, false);
        GameObject popupTemplate = new GameObject("PopupTemplate");
        popupTemplate.transform.SetParent(poolContainer.transform, false);
        Text popTxt = popupTemplate.AddComponent<Text>();
        popTxt.font = builtinFont;
        popTxt.fontSize = 36;
        popTxt.fontStyle = FontStyle.Bold;
        popTxt.alignment = TextAnchor.MiddleCenter;
        popTxt.text = "+$12";
        popupTemplate.GetComponent<RectTransform>().sizeDelta = new Vector2(260, 60);
        popupTemplate.AddComponent<FloatingIncomePopup>();
        popupTemplate.SetActive(false);
        pooler.InitializePool(popupTemplate, poolContainer.transform);

        Material matWood = new Material(stdShader) { color = new Color(0.55f, 0.32f, 0.14f) };
        Material matSteel = new Material(stdShader) { color = new Color(0.75f, 0.78f, 0.82f) };
        Material matGold = new Material(stdShader) { color = new Color(0.95f, 0.78f, 0.20f) };
        AssetDatabase.CreateAsset(matWood, "Assets/Materials/Mat_Wood.mat");
        AssetDatabase.CreateAsset(matSteel, "Assets/Materials/Mat_Steel.mat");
        AssetDatabase.CreateAsset(matGold, "Assets/Materials/Mat_Gold.mat");

        float[] zPositions = { -3.2f, -0.2f, 2.8f };
        for (int i = 0; i < 3; i++)
        {
            GameObject slotObj = new GameObject($"WheelSlot_{i + 1}");
            slotObj.transform.position = new Vector3(-2.3f, 0.5f, zPositions[i]);
            BoxCollider col = slotObj.AddComponent<BoxCollider>();
            col.size = new Vector3(2.4f, 1.5f, 2.2f);
            WaterWheelSlot slot = slotObj.AddComponent<WaterWheelSlot>();

            GameObject t1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            t1.name = "Tier1_WoodWheel";
            t1.transform.SetParent(slotObj.transform, false);
            t1.transform.localPosition = new Vector3(1.1f, 0.2f, 0f);
            t1.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            t1.transform.localScale = new Vector3(1.5f, 0.35f, 1.5f);
            t1.GetComponent<Renderer>().sharedMaterial = matWood;
            Object.DestroyImmediate(t1.GetComponent<Collider>());

            GameObject t2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            t2.name = "Tier2_SteelTurbine";
            t2.transform.SetParent(slotObj.transform, false);
            t2.transform.localPosition = new Vector3(1.1f, 0.4f, 0f);
            t2.transform.localScale = new Vector3(1.8f, 0.7f, 1.8f);
            t2.GetComponent<Renderer>().sharedMaterial = matSteel;
            Object.DestroyImmediate(t2.GetComponent<Collider>());

            GameObject t3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            t3.name = "Tier3_HydroStation";
            t3.transform.SetParent(slotObj.transform, false);
            t3.transform.localPosition = new Vector3(1.1f, 0.6f, 0f);
            t3.transform.localScale = new Vector3(2.1f, 1.3f, 2.1f);
            t3.GetComponent<Renderer>().sharedMaterial = matGold;
            Object.DestroyImmediate(t3.GetComponent<Collider>());

            GameObject psObj = new GameObject("SplashParticles");
            psObj.transform.SetParent(slotObj.transform, false);
            psObj.transform.localPosition = new Vector3(1.1f, 0.2f, 0f);
            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.4f;
            main.startLifetime = 0.5f;
            main.startSpeed = 4f;
            main.startSize = 0.25f;
            main.startColor = Color.cyan;

            GameObject wCanvasObj = new GameObject("WorldLabelCanvas");
            wCanvasObj.transform.SetParent(slotObj.transform, false);
            wCanvasObj.transform.localPosition = new Vector3(-0.3f, 0.8f, 0f);
            wCanvasObj.transform.localRotation = Quaternion.Euler(46f, 0f, 0f);
            Canvas wCanvas = wCanvasObj.AddComponent<Canvas>();
            wCanvas.renderMode = RenderMode.WorldSpace;
            wCanvasObj.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 110f);
            wCanvasObj.transform.localScale = Vector3.one * 0.01f;

            Text wTxt = CreateText(wCanvasObj.transform, "PriceLabel", "BUILD WHEEL\n$50", builtinFont, 32, Color.white);
            StretchFull(wTxt.rectTransform);

            slot.SetupVisuals(t1, t2, t3, ps, wTxt);
            gm.wheelSlots.Add(slot);
        }

        GameObject hud = CreatePanel(canvasObj.transform, "GameplayHUD", new Color(0, 0, 0, 0));
        ui.gameplayHudPanel = hud;

        ui.hudStageTitleText = CreateText(hud.transform, "StageTitle", "Level 1: Village Brook", builtinFont, 36, Color.white);
        SetRect(ui.hudStageTitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(600, 60));

        ui.hudMoneyText = CreateText(hud.transform, "MoneyText", "$60 / $500", builtinFont, 48, Color.white);
        ui.hudMoneyText.alignment = TextAnchor.MiddleLeft;
        SetRect(ui.hudMoneyText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(260, -140), new Vector2(460, 70));

        ui.hudIncomeRateText = CreateText(hud.transform, "IncomeRateText", "$0/s", builtinFont, 36, new Color(1f, 0.92f, 0.25f));
        ui.hudIncomeRateText.alignment = TextAnchor.MiddleLeft;
        SetRect(ui.hudIncomeRateText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(260, -205), new Vector2(460, 55));

        Text wqLabel = CreateText(hud.transform, "WQLabel", "WATER QUALITY", builtinFont, 24, Color.white);
        SetRect(wqLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-210, -115), new Vector2(340, 40));

        GameObject sliderObj = new GameObject("WaterQualitySlider");
        sliderObj.transform.SetParent(hud.transform, false);
        Slider wqSlider = sliderObj.AddComponent<Slider>();
        wqSlider.interactable = false;
        wqSlider.value = 1f;
        SetRect(sliderObj.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-210, -160), new Vector2(340, 42));
        Image bgImg = sliderObj.AddComponent<Image>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(sliderObj.transform, false);
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.color = Color.cyan;
        StretchFull(fillImg.rectTransform);
        wqSlider.fillRect = fillImg.rectTransform;
        ui.hudWaterQualitySlider = wqSlider;
        ui.hudWaterQualityFill = fillImg;

        Button pauseBtn = CreateButton(hud.transform, "PauseBtn", "||", builtinFont, 34, new Color(0.2f, 0.25f, 0.35f), Color.white);
        SetRect(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-70, -60), new Vector2(90, 75));
        pauseBtn.onClick.AddListener(ui.OnClickPause);

        Button damBtn = CreateButton(hud.transform, "DamToggleButton", "DAM: OPEN (Normal Flow)", builtinFont, 34, new Color(0.12f, 0.45f, 0.75f), Color.white);
        SetRect(damBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 140), new Vector2(760, 120));
        damBtn.onClick.AddListener(ui.OnClickToggleDam);
        ui.hudDamButtonText = damBtn.GetComponentInChildren<Text>();

        GameObject menu = CreatePanel(canvasObj.transform, "MainMenuPanel", new Color(0.08f, 0.18f, 0.30f, 0.96f));
        ui.mainMenuPanel = menu;
        Text title = CreateText(menu.transform, "Title", "CANAL KEEPER\nWATER POWER TYCOON", builtinFont, 64, Color.white);
        SetRect(title.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(900, 220));

        ui.menuCoinsText = CreateText(menu.transform, "MenuCoins", "Coins: 150", builtinFont, 40, new Color(1f, 0.85f, 0.2f));
        SetRect(ui.menuCoinsText.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(600, 70));

        Button playBtn = CreateButton(menu.transform, "PlayBtn", "PLAY / LEVEL SELECT", builtinFont, 38, new Color(0.18f, 0.68f, 0.35f), Color.white);
        SetRect(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.48f), Vector2.zero, new Vector2(620, 115));
        playBtn.onClick.AddListener(ui.OnClickOpenLevelSelect);

        Button shopBtn = CreateButton(menu.transform, "ShopBtn", "UPGRADE SHOP", builtinFont, 38, new Color(0.85f, 0.55f, 0.15f), Color.white);
        SetRect(shopBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.35f), new Vector2(0.5f, 0.35f), Vector2.zero, new Vector2(620, 115));
        shopBtn.onClick.AddListener(ui.OnClickOpenShop);

        Button setBtn = CreateButton(menu.transform, "SettingsBtn", "SETTINGS", builtinFont, 38, new Color(0.28f, 0.38f, 0.50f), Color.white);
        SetRect(setBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(620, 115));
        setBtn.onClick.AddListener(ui.OnClickOpenSettings);

        GameObject offBanner = CreatePanel(menu.transform, "OfflineBanner", new Color(0.12f, 0.35f, 0.55f, 0.98f));
        SetRect(offBanner.GetComponent<RectTransform>(), new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f), Vector2.zero, new Vector2(880, 120));
        ui.offlineBannerPanel = offBanner;
        ui.offlineBannerText = CreateText(offBanner.transform, "OffTxt", "Offline Earnings: +0 Coins", builtinFont, 28, Color.white);
        SetRect(ui.offlineBannerText.rectTransform, new Vector2(0.4f, 0.5f), new Vector2(0.4f, 0.5f), Vector2.zero, new Vector2(620, 90));
        Button offOk = CreateButton(offBanner.transform, "OffOk", "OK", builtinFont, 28, new Color(0.2f, 0.7f, 0.35f), Color.white);
        SetRect(offOk.GetComponent<RectTransform>(), new Vector2(0.88f, 0.5f), new Vector2(0.88f, 0.5f), Vector2.zero, new Vector2(140, 75));
        offOk.onClick.AddListener(ui.OnClickDismissOffline);

        GameObject lvlPanel = CreatePanel(canvasObj.transform, "LevelSelectPanel", new Color(0.08f, 0.16f, 0.26f, 0.97f));
        ui.levelSelectPanel = lvlPanel;
        Text lvlHeader = CreateText(lvlPanel.transform, "LvlHeader", "SELECT CANAL STAGE", builtinFont, 52, Color.white);
        SetRect(lvlHeader.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(800, 100));

        ui.levelButtons = new Button[5];
        ui.levelButtonLabels = new Text[5];
        for (int i = 0; i < 5; i++)
        {
            int capturedIndex = i;
            Button lb = CreateButton(lvlPanel.transform, $"StageBtn_{i + 1}", $"Level {i + 1}", builtinFont, 30, new Color(0.16f, 0.45f, 0.68f), Color.white);
            SetRect(lb.GetComponent<RectTransform>(), new Vector2(0.5f, 0.74f - i * 0.125f), new Vector2(0.5f, 0.74f - i * 0.125f), Vector2.zero, new Vector2(780, 105));
            lb.onClick.AddListener(() => ui.OnClickSelectLevel(capturedIndex));
            ui.levelButtons[i] = lb;
            ui.levelButtonLabels[i] = lb.GetComponentInChildren<Text>();
        }
        Button lvlBack = CreateButton(lvlPanel.transform, "LvlBackBtn", "BACK TO MENU", builtinFont, 34, new Color(0.45f, 0.25f, 0.25f), Color.white);
        SetRect(lvlBack.GetComponent<RectTransform>(), new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f), Vector2.zero, new Vector2(460, 95));
        lvlBack.onClick.AddListener(ui.OnClickOpenMenu);

        GameObject shop = CreatePanel(canvasObj.transform, "ShopPanel", new Color(0.12f, 0.14f, 0.22f, 0.97f));
        ui.shopPanel = shop;
        Text shopHeader = CreateText(shop.transform, "ShopHeader", "WORKSHOP UPGRADES", builtinFont, 52, Color.white);
        SetRect(shopHeader.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(800, 100));

        ui.shopCoinsText = CreateText(shop.transform, "ShopCoins", "Coins: 150", builtinFont, 38, new Color(1f, 0.85f, 0.2f));
        SetRect(ui.shopCoinsText.rectTransform, new Vector2(0.5f, 0.80f), new Vector2(0.5f, 0.80f), Vector2.zero, new Vector2(600, 60));

        ui.shopItemTitles = new Text[3];
        ui.shopItemCosts = new Text[3];
        ui.shopBuyButtons = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            int capturedType = i;
            GameObject card = CreatePanel(shop.transform, $"UpgradeCard_{i}", new Color(0.20f, 0.24f, 0.34f, 1f));
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.64f - i * 0.19f), new Vector2(0.5f, 0.64f - i * 0.19f), Vector2.zero, new Vector2(880, 165));

            Text tInfo = CreateText(card.transform, "Info", "Upgrade", builtinFont, 28, Color.white);
            tInfo.alignment = TextAnchor.MiddleLeft;
            SetRect(tInfo.rectTransform, new Vector2(0.34f, 0.5f), new Vector2(0.34f, 0.5f), Vector2.zero, new Vector2(540, 140));
            ui.shopItemTitles[i] = tInfo;

            Button buyB = CreateButton(card.transform, "BuyBtn", "Upgrade: 80", builtinFont, 26, new Color(0.2f, 0.68f, 0.35f), Color.white);
            SetRect(buyB.GetComponent<RectTransform>(), new Vector2(0.82f, 0.5f), new Vector2(0.82f, 0.5f), Vector2.zero, new Vector2(260, 110));
            buyB.onClick.AddListener(() => ui.OnClickBuyUpgrade(capturedType));
            ui.shopBuyButtons[i] = buyB;
            ui.shopItemCosts[i] = buyB.GetComponentInChildren<Text>();
        }
        Button shopBack = CreateButton(shop.transform, "ShopBackBtn", "BACK TO MENU", builtinFont, 34, new Color(0.45f, 0.25f, 0.25f), Color.white);
        SetRect(shopBack.GetComponent<RectTransform>(), new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f), Vector2.zero, new Vector2(460, 95));
        shopBack.onClick.AddListener(ui.OnClickOpenMenu);

        GameObject settings = CreatePanel(canvasObj.transform, "SettingsPanel", new Color(0.10f, 0.14f, 0.20f, 0.97f));
        ui.settingsPanel = settings;
        Text setHeader = CreateText(settings.transform, "SetHeader", "AUDIO SETTINGS", builtinFont, 52, Color.white);
        SetRect(setHeader.rectTransform, new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(700, 100));

        Text mLbl = CreateText(settings.transform, "MasterLbl", "Master Volume", builtinFont, 34, Color.white);
        SetRect(mLbl.rectTransform, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(600, 60));
        ui.masterVolumeSlider = CreateInteractiveSlider(settings.transform, "MasterSlider", new Vector2(0.5f, 0.58f));

        Text sLbl = CreateText(settings.transform, "SfxLbl", "SFX Volume", builtinFont, 34, Color.white);
        SetRect(sLbl.rectTransform, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(600, 60));
        ui.sfxVolumeSlider = CreateInteractiveSlider(settings.transform, "SfxSlider", new Vector2(0.5f, 0.38f));

        Button setBack = CreateButton(settings.transform, "SetBackBtn", "SAVE & BACK", builtinFont, 34, new Color(0.2f, 0.65f, 0.35f), Color.white);
        SetRect(setBack.GetComponent<RectTransform>(), new Vector2(0.5f, 0.18f), new Vector2(0.5f, 0.18f), Vector2.zero, new Vector2(460, 100));
        setBack.onClick.AddListener(ui.OnClickOpenMenu);

        GameObject pause = CreatePanel(canvasObj.transform, "PausePanel", new Color(0f, 0f, 0f, 0.85f));
        ui.pausePanel = pause;
        Text pTitle = CreateText(pause.transform, "PauseTitle", "GAME PAUSED", builtinFont, 56, Color.white);
        SetRect(pTitle.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(700, 100));

        Button resBtn = CreateButton(pause.transform, "ResumeBtn", "RESUME", builtinFont, 36, new Color(0.2f, 0.68f, 0.35f), Color.white);
        SetRect(resBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(520, 105));
        resBtn.onClick.AddListener(ui.OnClickResume);

        Button pRetryBtn = CreateButton(pause.transform, "PauseRetryBtn", "RESTART STAGE", builtinFont, 36, new Color(0.75f, 0.50f, 0.15f), Color.white);
        SetRect(pRetryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.40f), new Vector2(0.5f, 0.40f), Vector2.zero, new Vector2(520, 105));
        pRetryBtn.onClick.AddListener(ui.OnClickRetry);

        Button pMenuBtn = CreateButton(pause.transform, "PauseMenuBtn", "MAIN MENU", builtinFont, 36, new Color(0.45f, 0.25f, 0.25f), Color.white);
        SetRect(pMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.26f), new Vector2(0.5f, 0.26f), Vector2.zero, new Vector2(520, 105));
        pMenuBtn.onClick.AddListener(ui.OnClickOpenMenu);

        GameObject endPanel = CreatePanel(canvasObj.transform, "EndRunPanel", new Color(0.06f, 0.10f, 0.16f, 0.94f));
        ui.endRunPanel = endPanel;
        ui.endTitleText = CreateText(endPanel.transform, "EndTitle", "STAGE COMPLETE!", builtinFont, 58, Color.green);
        SetRect(ui.endTitleText.rectTransform, new Vector2(0.5f, 0.80f), new Vector2(0.5f, 0.80f), Vector2.zero, new Vector2(850, 110));

        ui.endSummaryText = CreateText(endPanel.transform, "EndSummary", "Summary", builtinFont, 34, Color.white);
        SetRect(ui.endSummaryText.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(820, 180));

        Button adBtn = CreateButton(endPanel.transform, "WatchAdBtn", "WATCH AD FOR 2X COINS (3s)", builtinFont, 30, new Color(0.88f, 0.62f, 0.12f), Color.white);
        SetRect(adBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.47f), new Vector2(0.5f, 0.47f), Vector2.zero, new Vector2(680, 105));
        adBtn.onClick.AddListener(ui.OnClickWatchMockAd);
        ui.watchAdButton = adBtn;
        ui.watchAdButtonText = adBtn.GetComponentInChildren<Text>();

        Button nextBtn = CreateButton(endPanel.transform, "NextLevelBtn", "NEXT LEVEL", builtinFont, 34, new Color(0.18f, 0.68f, 0.35f), Color.white);
        SetRect(nextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(540, 95));
        nextBtn.onClick.AddListener(ui.OnClickNextLevel);
        ui.nextLevelButton = nextBtn;

        Button retryEndBtn = CreateButton(endPanel.transform, "RetryEndBtn", "RETRY", builtinFont, 34, new Color(0.20f, 0.48f, 0.72f), Color.white);
        SetRect(retryEndBtn.GetComponent<RectTransform>(), new Vector2(0.32f, 0.20f), new Vector2(0.32f, 0.20f), Vector2.zero, new Vector2(320, 95));
        retryEndBtn.onClick.AddListener(ui.OnClickRetry);

        Button shopEndBtn = CreateButton(endPanel.transform, "ShopEndBtn", "SHOP", builtinFont, 34, new Color(0.55f, 0.35f, 0.65f), Color.white);
        SetRect(shopEndBtn.GetComponent<RectTransform>(), new Vector2(0.68f, 0.20f), new Vector2(0.68f, 0.20f), Vector2.zero, new Vector2(320, 95));
        shopEndBtn.onClick.AddListener(ui.OnClickOpenShop);

        GameObject adOverlay = CreatePanel(canvasObj.transform, "MockAdPanel", new Color(0.02f, 0.02f, 0.05f, 0.98f));
        ui.mockAdPanel = adOverlay;
        ui.mockAdCountdownText = CreateText(adOverlay.transform, "AdCountdown", "SPONSORED AD PLAYING...\n3s", builtinFont, 44, Color.yellow);
        SetRect(ui.mockAdCountdownText.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(850, 220));
        Button closeAdBtn = CreateButton(adOverlay.transform, "CloseAdBtn", "COLLECT & CLOSE", builtinFont, 34, new Color(0.2f, 0.68f, 0.35f), Color.white);
        SetRect(closeAdBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.36f), Vector2.zero, new Vector2(480, 105));
        closeAdBtn.onClick.AddListener(ui.OnClickCloseMockAd);
        ui.mockAdCloseButton = closeAdBtn;
        adOverlay.SetActive(false);

        GameObject splash = CreatePanel(canvasObj.transform, "SplashPanel", new Color(0.05f, 0.12f, 0.22f, 1f));
        ui.splashPanel = splash;
        Text splashTxt = CreateText(splash.transform, "SplashTxt", "CANAL KEEPER", builtinFont, 68, Color.cyan);
        splashTxt.fontStyle = FontStyle.Bold;
        SetRect(splashTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 220));

        ConvertAllProjectMaterialsToURP();
        OptimizeAllUISpritesAndVisualCrispness();
        ConfigureSceneLightingSkyboxAndVolume();
        BuildRiversideVillageEnvironment();
        ClearPropsAroundWheelSlots(WheelSlotClearRadius);
        ConfigureFlatteringCameraAngle();
        PolishFloatingWheelLabels();
        PolishTopHUDReadability();
        UpgradeGameContentAndUIInScene();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureSceneInBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CanalKeeper] Complete Assignment 4 Vertical Slice Scene & Assets Built Successfully!");
    }

    private static UniversalRenderPipelineAsset EnsureURPPipelineConfigured()
    {
        Directory.CreateDirectory(ArtMaterialsDir);

        UniversalRenderPipelineAsset urpAsset = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        UniversalRendererData rendererData = null;

        if (urpAsset == null)
        {
            urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
        }

        if (urpAsset == null)
        {
            rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(UrpRendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(rendererData, UrpRendererPath);
            }

            urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
        }
        else
        {
            rendererData = GetDefaultRendererData(urpAsset);
        }

        if (rendererData != null)
        {
            if (rendererData.postProcessData == null)
            {
                rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            }
            EnsureSSAOFeature(rendererData);
            EditorUtility.SetDirty(rendererData);
        }

        urpAsset.supportsHDR = true;
        urpAsset.supportsCameraDepthTexture = true;
        urpAsset.shadowDistance = 60f;
        urpAsset.msaaSampleCount = 4;
        urpAsset.renderScale = 1.0f;

        SerializedObject urpSO = new SerializedObject(urpAsset);
        SerializedProperty mainShadowsProp = urpSO.FindProperty("m_MainLightShadowsSupported");
        if (mainShadowsProp != null) mainShadowsProp.boolValue = true;
        SerializedProperty softShadowsProp = urpSO.FindProperty("m_SoftShadowsSupported");
        if (softShadowsProp != null) softShadowsProp.boolValue = true;
        SerializedProperty shadowResProp = urpSO.FindProperty("m_MainLightShadowmapResolution");
        if (shadowResProp != null) shadowResProp.intValue = 2048;
        SerializedProperty cascadeCountProp = urpSO.FindProperty("m_ShadowCascadeCount");
        if (cascadeCountProp != null) cascadeCountProp.intValue = 2;
        urpSO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urpAsset);

        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

        GraphicsSettings.defaultRenderPipeline = urpAsset;
        if (QualitySettings.renderPipeline != null && !(QualitySettings.renderPipeline is UniversalRenderPipelineAsset))
        {
            QualitySettings.renderPipeline = urpAsset;
        }

        AssetDatabase.SaveAssets();
        return urpAsset;
    }

    private static UniversalRendererData GetDefaultRendererData(UniversalRenderPipelineAsset urpAsset)
    {
        if (urpAsset == null) return null;
        SerializedObject urpSO = new SerializedObject(urpAsset);
        SerializedProperty listProp = urpSO.FindProperty("m_RendererDataList");
        if (listProp != null && listProp.isArray && listProp.arraySize > 0)
        {
            return listProp.GetArrayElementAtIndex(0).objectReferenceValue as UniversalRendererData;
        }
        return null;
    }

    private static void EnsureSSAOFeature(UniversalRendererData rendererData)
    {
        if (rendererData == null) return;

        ScreenSpaceAmbientOcclusion existing = rendererData.rendererFeatures
            .OfType<ScreenSpaceAmbientOcclusion>()
            .FirstOrDefault();

        if (existing != null)
        {
            existing.SetActive(true);
            ConfigureSSAOSettings(existing);
            EditorUtility.SetDirty(existing);
            return;
        }

        ScreenSpaceAmbientOcclusion ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
        ssao.name = nameof(ScreenSpaceAmbientOcclusion);
        ConfigureSSAOSettings(ssao);

        if (EditorUtility.IsPersistent(rendererData))
        {
            AssetDatabase.AddObjectToAsset(ssao, rendererData);
        }

        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long localId);

        SerializedObject rendererSO = new SerializedObject(rendererData);
        SerializedProperty featuresProp = rendererSO.FindProperty("m_RendererFeatures");
        SerializedProperty mapProp = rendererSO.FindProperty("m_RendererFeatureMap");
        if (featuresProp != null && mapProp != null)
        {
            int idx = featuresProp.arraySize;
            featuresProp.arraySize = idx + 1;
            featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = ssao;

            mapProp.arraySize = idx + 1;
            mapProp.GetArrayElementAtIndex(idx).longValue = localId;
        }
        rendererSO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ssao);
        EditorUtility.SetDirty(rendererData);
    }

    private static void ConfigureSSAOSettings(ScreenSpaceAmbientOcclusion ssao)
    {
        SerializedObject ssaoSO = new SerializedObject(ssao);
        SerializedProperty settingsProp = ssaoSO.FindProperty("m_Settings");
        if (settingsProp != null)
        {
            SerializedProperty intensityProp = settingsProp.FindPropertyRelative("Intensity");
            if (intensityProp != null) intensityProp.floatValue = 0.45f;
            SerializedProperty radiusProp = settingsProp.FindPropertyRelative("Radius");
            if (radiusProp != null) radiusProp.floatValue = 0.25f;
            SerializedProperty directLightingProp = settingsProp.FindPropertyRelative("DirectLightingStrength");
            if (directLightingProp != null) directLightingProp.floatValue = 0.20f;
        }
        ssaoSO.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Material CreateOrUpdateWaterMaterial()
    {
        Directory.CreateDirectory(ArtMaterialsDir);

        Shader waterShader = Shader.Find(WaterShaderName);
        if (waterShader == null)
        {
            AssetDatabase.ImportAsset("Assets/Art/Shaders/CanalWater.shader", ImportAssetOptions.ForceUpdate);
            waterShader = Shader.Find(WaterShaderName);
        }
        if (waterShader == null)
        {
            waterShader = Shader.Find("Universal Render Pipeline/Lit");
            Debug.LogWarning($"[CanalKeeper] Could not find shader '{WaterShaderName}', falling back to URP Lit.");
        }

        Material waterMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMaterialPath);
        if (waterMat == null)
        {
            waterMat = new Material(waterShader);
            AssetDatabase.CreateAsset(waterMat, WaterMaterialPath);
        }
        else if (waterMat.shader != waterShader)
        {
            waterMat.shader = waterShader;
        }

        if (waterMat.HasProperty("_CleanColor")) waterMat.SetColor("_CleanColor", new Color(0.10f, 0.72f, 0.88f, 1f));
        if (waterMat.HasProperty("_CleanDeepColor")) waterMat.SetColor("_CleanDeepColor", new Color(0.04f, 0.44f, 0.68f, 1f));
        if (waterMat.HasProperty("_PollutedColor")) waterMat.SetColor("_PollutedColor", new Color(0.40f, 0.31f, 0.17f, 1f));
        if (waterMat.HasProperty("_PollutedDeepColor")) waterMat.SetColor("_PollutedDeepColor", new Color(0.24f, 0.19f, 0.11f, 1f));
        if (waterMat.HasProperty("_PollutionAmount")) waterMat.SetFloat("_PollutionAmount", 0f);
        if (waterMat.HasProperty("_FoamColor")) waterMat.SetColor("_FoamColor", new Color(0.95f, 0.99f, 1.0f, 1f));
        if (waterMat.HasProperty("_EdgeFoamWidth")) waterMat.SetFloat("_EdgeFoamWidth", 0.14f);
        if (waterMat.HasProperty("_SpecularColor")) waterMat.SetColor("_SpecularColor", new Color(1.0f, 0.96f, 0.86f, 1f));
        if (waterMat.HasProperty("_SpecularIntensity")) waterMat.SetFloat("_SpecularIntensity", 1.2f);

        EditorUtility.SetDirty(waterMat);
        AssetDatabase.SaveAssets();
        return waterMat;
    }

    private static void ConfigureSceneLightingSkyboxAndVolume()
    {
        // 1. Warm Directional Sun Light with Soft Shadows
        Light sunLight = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
            .FirstOrDefault(l => l.type == LightType.Directional);
        if (sunLight == null)
        {
            GameObject lightObj = new GameObject("Directional Light");
            sunLight = lightObj.AddComponent<Light>();
            sunLight.type = LightType.Directional;
        }

        sunLight.color = new Color(1.0f, 0.94f, 0.84f);
        sunLight.intensity = 1.35f;
        sunLight.shadows = LightShadows.Soft;
        sunLight.shadowStrength = 0.72f;
        sunLight.shadowBias = 0.05f;
        sunLight.shadowNormalBias = 0.4f;
        sunLight.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        RenderSettings.sun = sunLight;

        // 2. Daytime Sunny Skybox from Assets/Fantasy Skybox FREE/ + Matching Subtle Horizon Fog
        Material skyboxMat = FindDaytimeSkyboxMaterial();
        if (skyboxMat != null)
        {
            RenderSettings.skybox = skyboxMat;
        }
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.1f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.76f, 0.88f, 0.96f, 1f);
        RenderSettings.fogStartDistance = 24f;
        RenderSettings.fogEndDistance = 95f;
        DynamicGI.UpdateEnvironment();

        // 3. Camera Skybox & URP Post-Processing
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
            camData.volumeLayerMask = ~0;
            EditorUtility.SetDirty(camData);
        }

        // 4. Global Volume with Light Bloom and Warm-Contrast Color Adjustments
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
        }

        if (!profile.TryGet(out Bloom bloom))
        {
            bloom = profile.Add<Bloom>(true);
        }
        bloom.active = true;
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 0.95f;
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 0.35f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.65f;
        bloom.tint.overrideState = true;
        bloom.tint.value = new Color(1.0f, 0.97f, 0.92f, 1f);

        if (!profile.TryGet(out ColorAdjustments colorAdj))
        {
            colorAdj = profile.Add<ColorAdjustments>(true);
        }
        colorAdj.active = true;
        colorAdj.postExposure.overrideState = true;
        colorAdj.postExposure.value = 0.12f;
        colorAdj.contrast.overrideState = true;
        colorAdj.contrast.value = 12f;
        colorAdj.colorFilter.overrideState = true;
        colorAdj.colorFilter.value = new Color(1.0f, 0.98f, 0.94f, 1f);
        colorAdj.saturation.overrideState = true;
        colorAdj.saturation.value = 14f;

        if (!profile.TryGet(out Tonemapping tonemapping))
        {
            tonemapping = profile.Add<Tonemapping>(true);
        }
        tonemapping.active = true;
        tonemapping.mode.overrideState = true;
        tonemapping.mode.value = TonemappingMode.ACES;

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();

        Volume globalVolume = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)
            .FirstOrDefault(v => v.isGlobal);
        if (globalVolume == null)
        {
            GameObject volObj = new GameObject("Global Volume");
            volObj.layer = 0;
            globalVolume = volObj.AddComponent<Volume>();
        }
        globalVolume.isGlobal = true;
        globalVolume.priority = 0f;
        globalVolume.weight = 1f;
        globalVolume.sharedProfile = profile;
        EditorUtility.SetDirty(globalVolume);
    }

    private static Material FindDaytimeSkyboxMaterial()
    {
        Material preferred = AssetDatabase.LoadAssetAtPath<Material>(PreferredSkyboxPath);
        if (preferred != null) return preferred;

        string[] guids = AssetDatabase.FindAssets("t:Material Day", new[] { "Assets/Fantasy Skybox FREE" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Contains("Sunless"))
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) return mat;
            }
        }
        return null;
    }

    private static void ApplyWaterMaterialToSceneRiver(Material waterMat)
    {
        if (waterMat == null) return;

        Renderer riverRenderer = null;
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null && gm.riverRenderer != null)
        {
            riverRenderer = gm.riverRenderer;
        }

        if (riverRenderer == null)
        {
            GameObject riverObj = GameObject.Find("River");
            if (riverObj != null)
            {
                riverRenderer = riverObj.GetComponent<Renderer>();
            }
        }

        if (riverRenderer != null)
        {
            riverRenderer.sharedMaterial = waterMat;
            EditorUtility.SetDirty(riverRenderer);
            if (gm != null && gm.riverRenderer == null)
            {
                gm.riverRenderer = riverRenderer;
                EditorUtility.SetDirty(gm);
            }
        }
    }

    private static void EnsureSceneInBuildSettings(string scenePath)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        int existingIdx = scenes.FindIndex(s => s.path == scenePath);
        if (existingIdx >= 0)
        {
            scenes[existingIdx].enabled = true;
        }
        else
        {
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // =========================================================================
    // 1. URP MATERIAL CONVERSION (FIX ALL PINK MATERIALS)
    // =========================================================================

    private static void ConvertAllProjectMaterialsToURP()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Shader urpParticleUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (urpLit == null)
        {
            Debug.LogError("[CanalKeeper] Universal Render Pipeline/Lit shader not found!");
            return;
        }

        // Convert every .mat in Assets/Materials and Assets/Art/Models
        string[] searchFolders = new[] { "Assets/Materials", "Assets/Art/Models" }
            .Where(AssetDatabase.IsValidFolder)
            .ToArray();

        if (searchFolders.Length > 0)
        {
            string[] matGuids = AssetDatabase.FindAssets("t:Material", searchFolders);
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null)
                {
                    ConvertMaterialToURPLit(mat, urpLit);
                }
            }
        }

        // Style core gameplay materials with rich URP/Lit colors & textures
        Texture2D rocksTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Rocks_Diffuse.png");
        Texture2D barkTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Bark_NormalTree.png");

        Material matGround = GetOrCreateURPMaterial("Assets/Materials/Mat_Ground.mat", urpLit);
        ConfigureURPLitMaterial(matGround, new Color(0.28f, 0.56f, 0.23f, 1f), null, 0f, 0.08f);

        Material matDam = GetOrCreateURPMaterial("Assets/Materials/Mat_Dam.mat", urpLit);
        ConfigureURPLitMaterial(matDam, new Color(0.58f, 0.59f, 0.56f, 1f), rocksTex, 0f, 0.14f, new Vector2(2f, 1f));

        Material matWood = GetOrCreateURPMaterial("Assets/Materials/Mat_Wood.mat", urpLit);
        ConfigureURPLitMaterial(matWood, new Color(0.62f, 0.36f, 0.17f, 1f), barkTex, 0f, 0.22f);

        Material matSteel = GetOrCreateURPMaterial("Assets/Materials/Mat_Steel.mat", urpLit);
        ConfigureURPLitMaterial(matSteel, new Color(0.76f, 0.80f, 0.85f, 1f), null, 0.72f, 0.62f);

        Material matGold = GetOrCreateURPMaterial("Assets/Materials/Mat_Gold.mat", urpLit);
        ConfigureURPLitMaterial(matGold, new Color(0.96f, 0.76f, 0.24f, 1f), null, 0.78f, 0.70f);

        // Ensure Ground, DamWall, and WheelSlot_1/2/3 use converted URP materials
        GameObject groundObj = GameObject.Find("Ground");
        if (groundObj != null && groundObj.TryGetComponent<Renderer>(out var groundRend))
        {
            groundRend.sharedMaterial = matGround;
            EditorUtility.SetDirty(groundRend);
        }

        GameObject damObj = GameObject.Find("DamWall");
        if (damObj != null && damObj.TryGetComponent<Renderer>(out var damRend))
        {
            damRend.sharedMaterial = matDam;
            EditorUtility.SetDirty(damRend);
        }

        Material splashMat = null;
        if (urpParticleUnlit != null)
        {
            splashMat = AssetDatabase.LoadAssetAtPath<Material>($"{ArtMaterialsDir}/SplashParticle_URP.mat");
            if (splashMat == null)
            {
                splashMat = new Material(urpParticleUnlit);
                AssetDatabase.CreateAsset(splashMat, $"{ArtMaterialsDir}/SplashParticle_URP.mat");
            }
            else
            {
                splashMat.shader = urpParticleUnlit;
            }
            if (splashMat.HasProperty("_BaseColor")) splashMat.SetColor("_BaseColor", new Color(0.75f, 0.95f, 1.0f, 0.9f));
            EditorUtility.SetDirty(splashMat);
        }

        WaterWheelSlot[] slots = Object.FindObjectsByType<WaterWheelSlot>(FindObjectsSortMode.None);
        foreach (var slot in slots)
        {
            foreach (Renderer r in slot.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer psr)
                {
                    if (splashMat != null)
                    {
                        psr.sharedMaterial = splashMat;
                        EditorUtility.SetDirty(psr);
                    }
                    continue;
                }

                string n = r.gameObject.name;
                if (n.Contains("Wood")) r.sharedMaterial = matWood;
                else if (n.Contains("Steel")) r.sharedMaterial = matSteel;
                else if (n.Contains("Gold") || n.Contains("Hydro")) r.sharedMaterial = matGold;
                else if (r.sharedMaterial != null) ConvertMaterialToURPLit(r.sharedMaterial, urpLit);
                EditorUtility.SetDirty(r);
            }
        }

        // Sweep any remaining scene renderers for stray Built-in/Standard materials
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer) continue;
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null || m.shader == null) continue;
                string sName = m.shader.name;
                if (sName.StartsWith("Universal Render Pipeline/") || sName.StartsWith("CanalKeeper/") || sName.StartsWith("Skybox/") || sName.StartsWith("UI/"))
                    continue;

                ConvertMaterialToURPLit(m, urpLit);
                changed = true;
            }
            if (changed) EditorUtility.SetDirty(r);
        }

        AssetDatabase.SaveAssets();
    }

    private static Material GetOrCreateURPMaterial(string path, Shader urpLit)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(urpLit);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != urpLit)
        {
            mat.shader = urpLit;
        }
        return mat;
    }

    private static void ConvertMaterialToURPLit(Material mat, Shader urpLit)
    {
        if (mat == null || urpLit == null) return;
        string sName = mat.shader != null ? mat.shader.name : string.Empty;
        if (sName.StartsWith("Universal Render Pipeline/") || sName.StartsWith("CanalKeeper/") || sName.StartsWith("Skybox/"))
            return;

        Color col = Color.white;
        if (mat.HasProperty("_BaseColor")) col = mat.GetColor("_BaseColor");
        else if (mat.HasProperty("_Color")) col = mat.GetColor("_Color");

        Texture tex = null;
        if (mat.HasProperty("_BaseMap")) tex = mat.GetTexture("_BaseMap");
        else if (mat.HasProperty("_MainTex")) tex = mat.GetTexture("_MainTex");

        float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
        float smoothness = mat.HasProperty("_Smoothness")
            ? mat.GetFloat("_Smoothness")
            : (mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.2f);

        mat.shader = urpLit;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
    }

    private static void ConfigureURPLitMaterial(
        Material mat,
        Color baseColor,
        Texture2D baseMap,
        float metallic,
        float smoothness,
        Vector2? tiling = null,
        Texture2D normalMap = null,
        bool alphaClip = false,
        float cutoff = 0.45f,
        bool doubleSided = false)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", baseMap);
            if (tiling.HasValue) mat.SetTextureScale("_BaseMap", tiling.Value);
        }
        if (normalMap != null && mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", normalMap);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

        if (alphaClip)
        {
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
        }
        else
        {
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = -1;
        }

        if (mat.HasProperty("_Cull"))
        {
            mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
        }

        EditorUtility.SetDirty(mat);
    }

    // =========================================================================
    // 2. COMPLETE RIVERSIDE VILLAGE ENVIRONMENT
    // =========================================================================

    private struct NatureMaterialSet
    {
        public Material bark;
        public Material twistedBark;
        public Material leaves;
        public Material pineLeaves;
        public Material twistedLeaves;
        public Material grass;
        public Material flowers;
        public Material rocks;
        public Material pathRocks;
        public Material mushrooms;
    }

    private static void BuildRiversideVillageEnvironment()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) return;

        // Expand ground plane so meadow reaches smoothly into horizon fog
        GameObject groundObj = GameObject.Find("Ground");
        if (groundObj != null)
        {
            groundObj.transform.localScale = new Vector3(8f, 1f, 8f);
            EditorUtility.SetDirty(groundObj.transform);
        }

        // Prepare textured URP/Lit materials for Buildings and Nature props
        Texture2D buildingTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BuildingsTexPath);
        Material buildingMat = GetOrCreateURPMaterial(VillageBuildingsMatPath, urpLit);
        ConfigureURPLitMaterial(buildingMat, Color.white, buildingTex, 0f, 0.16f);

        NatureMaterialSet natureMats = CreateOrUpdateNatureMaterials(urpLit);

        // Remove previous environment root for clean idempotent rebuilds
        GameObject existingRoot = GameObject.Find(VillageRootName);
        if (existingRoot != null)
        {
            Object.DestroyImmediate(existingRoot);
        }

        GameObject root = new GameObject(VillageRootName);
        Transform wallsParent = new GameObject("CanalWalls").transform;
        wallsParent.SetParent(root.transform, false);
        Transform villageParent = new GameObject("VillageBuildings").transform;
        villageParent.SetParent(root.transform, false);
        Transform bridgeParent = new GameObject("ArchedBridge").transform;
        bridgeParent.SetParent(root.transform, false);
        Transform natureParent = new GameObject("NatureProps").transform;
        natureParent.SetParent(root.transform, false);

        // A. Stone Canal Walls lining both sides of the river (X = -1.95 and +1.95)
        float[] wheelZs = { -3.2f, -0.2f, 2.8f };
        for (float z = -11.5f; z <= 11.5f; z += 1.0f)
        {
            bool inWheelBay = wheelZs.Any(wz => Mathf.Abs(z - wz) < 1.25f);
            // Left bank wall: leave open bays around the 3 water wheels so zero stonework clips the wheels
            if (!inWheelBay)
            {
                PlaceBuildingFbx(
                    "wall-block-half.fbx",
                    wallsParent,
                    new Vector3(-1.95f, 0f, z),
                    Quaternion.Euler(0f, 90f, 0f),
                    new Vector3(1.05f, 0.85f, 0.9f),
                    buildingMat);
            }

            // Right bank stone canal wall
            PlaceBuildingFbx(
                "wall-block-half.fbx",
                wallsParent,
                new Vector3(1.95f, 0f, z),
                Quaternion.Euler(0f, -90f, 0f),
                new Vector3(1.05f, 0.9f, 0.9f),
                buildingMat);
        }

        // Stone pillars & lanterns framing the canal banks and dam abutments (outside WheelSlot clear radius)
        float[] leftPillarZs = { -8.5f, -5.8f, 5.2f, 9.5f };
        foreach (float pz in leftPillarZs)
        {
            PlaceBuildingFbx("pillar-stone.fbx", wallsParent, new Vector3(-2.1f, 0f, pz), Quaternion.identity, new Vector3(1.1f, 1.15f, 1.1f), buildingMat);
        }
        float[] rightPillarZs = { -8.5f, -4.6f, 4.4f, 5.2f, 9.5f };
        foreach (float pz in rightPillarZs)
        {
            PlaceBuildingFbx("pillar-stone.fbx", wallsParent, new Vector3(2.1f, 0f, pz), Quaternion.identity, new Vector3(1.1f, 1.15f, 1.1f), buildingMat);
        }
        PlaceBuildingFbx("lantern.fbx", wallsParent, new Vector3(2.55f, 0f, -3.5f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.15f, buildingMat);
        PlaceBuildingFbx("lantern.fbx", wallsParent, new Vector3(2.55f, 0f, 2.2f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.15f, buildingMat);
        PlaceBuildingFbx("lantern.fbx", wallsParent, new Vector3(-2.55f, 0f, 6.2f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.15f, buildingMat);

        // B. Arched Stone & Wood Bridge crossing the canal at Z = 7.6 (behind the dam)
        BuildArchedBridge(bridgeParent, new Vector3(0f, 0f, 7.6f), buildingMat);

        // C. Cozy Village Cottages, Fences, Market Props & Background Windmill
        BuildCottage(villageParent, "Cottage_RightFront", new Vector3(5.6f, 0f, -1.6f), -96f, 1.35f, buildingMat, true);
        BuildCottage(villageParent, "Cottage_RightBack", new Vector3(6.2f, 0f, 4.5f), -112f, 1.4f, buildingMat, false);
        BuildCottage(villageParent, "Cottage_LeftMid", new Vector3(-6.9f, 0f, 0.8f), 86f, 1.35f, buildingMat, true);
        BuildCottage(villageParent, "Cottage_LeftBack", new Vector3(-6.1f, 0f, 8.4f), 125f, 1.35f, buildingMat, false);

        // Landmark Windmill & Village Details
        PlaceBuildingFbx("windmill.fbx", villageParent, new Vector3(5.8f, 0f, 11.2f), Quaternion.Euler(0f, -145f, 0f), Vector3.one * 1.65f, buildingMat);
        PlaceBuildingFbx("fountain-round.fbx", villageParent, new Vector3(4.1f, 0f, 1.6f), Quaternion.identity, Vector3.one * 1.1f, buildingMat);
        PlaceBuildingFbx("stall-green.fbx", villageParent, new Vector3(3.6f, 0f, -4.4f), Quaternion.Euler(0f, -70f, 0f), Vector3.one * 1.2f, buildingMat);
        PlaceBuildingFbx("stall-red.fbx", villageParent, new Vector3(3.8f, 0f, -6.2f), Quaternion.Euler(0f, -55f, 0f), Vector3.one * 1.2f, buildingMat);
        PlaceBuildingFbx("cart.fbx", villageParent, new Vector3(4.5f, 0f, 0.2f), Quaternion.Euler(0f, 25f, 0f), Vector3.one * 1.15f, buildingMat);
        PlaceBuildingFbx("cart-high.fbx", villageParent, new Vector3(-5.2f, 0f, -5.8f), Quaternion.Euler(0f, 145f, 0f), Vector3.one * 1.15f, buildingMat);

        // Wooden fences framing right riverbank & left cottage yard (well clear of WheelSlots)
        for (float fz = -7.5f; fz <= -4.5f; fz += 1.2f)
        {
            PlaceBuildingFbx("fence.fbx", villageParent, new Vector3(2.85f, 0f, fz), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.15f, buildingMat);
        }
        for (float fz = 2.6f; fz <= 6.2f; fz += 1.2f)
        {
            PlaceBuildingFbx("fence.fbx", villageParent, new Vector3(3.05f, 0f, fz), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.15f, buildingMat);
        }
        for (float fz = -2.2f; fz <= 3.6f; fz += 1.2f)
        {
            PlaceBuildingFbx("fence.fbx", villageParent, new Vector3(-5.25f, 0f, fz), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.15f, buildingMat);
        }

        // D. Dense Stylized Nature: Trees, Bushes, Rocks, Flowers & Grass Clusters
        PopulateNatureProps(natureParent, natureMats);

        AssetDatabase.SaveAssets();
    }

    private static NatureMaterialSet CreateOrUpdateNatureMaterials(Shader urpLit)
    {
        NatureMaterialSet set = new NatureMaterialSet();

        set.bark = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_Bark_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.bark,
            Color.white,
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Bark_NormalTree.png"),
            0f, 0.10f, null,
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Bark_NormalTree_Normal.png"));

        set.twistedBark = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_TwistedBark_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.twistedBark,
            Color.white,
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Bark_TwistedTree.png"),
            0f, 0.10f, null,
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Bark_TwistedTree_Normal.png"));

        set.leaves = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_Leaves_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.leaves,
            new Color(0.92f, 1.0f, 0.88f, 1f),
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Leaves_NormalTree_C.png"),
            0f, 0.12f, null, null, true, 0.45f, true);

        set.pineLeaves = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_PineLeaves_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.pineLeaves,
            new Color(0.88f, 0.98f, 0.88f, 1f),
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Leaf_Pine_C.png"),
            0f, 0.10f, null, null, true, 0.45f, true);

        set.twistedLeaves = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_TwistedLeaves_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.twistedLeaves,
            new Color(0.95f, 1.0f, 0.86f, 1f),
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Leaves_TwistedTree_C.png"),
            0f, 0.12f, null, null, true, 0.45f, true);

        set.grass = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_Grass_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.grass,
            new Color(0.90f, 1.0f, 0.85f, 1f),
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Grass.png"),
            0f, 0.08f, null, null, true, 0.38f, true);

        set.flowers = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_Flowers_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.flowers,
            Color.white,
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Flowers.png"),
            0f, 0.12f, null, null, true, 0.40f, true);

        set.rocks = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_Rocks_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.rocks,
            Color.white,
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Rocks_Diffuse.png"),
            0f, 0.15f);

        set.pathRocks = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_PathRocks_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.pathRocks,
            Color.white,
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/PathRocks_Diffuse.png"),
            0f, 0.15f);

        set.mushrooms = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Nature_Mushrooms_URP.mat", urpLit);
        ConfigureURPLitMaterial(
            set.mushrooms,
            Color.white,
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Mushrooms.png"),
            0f, 0.18f);

        return set;
    }

    private static void BuildCottage(Transform parent, string name, Vector3 pos, float rotY, float scale, Material mat, bool woodStyle)
    {
        GameObject cottage = new GameObject(name);
        cottage.transform.SetParent(parent, false);
        cottage.transform.position = pos;
        cottage.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        cottage.transform.localScale = Vector3.one * scale;

        string doorWall = woodStyle ? "wall-wood-door.fbx" : "wall-door.fbx";
        string winWall = woodStyle ? "wall-wood-window-shutters.fbx" : "wall-window-shutters.fbx";
        string sideWall = woodStyle ? "wall-wood-detail-cross.fbx" : "wall-detail-cross.fbx";
        string backWall = woodStyle ? "wall-wood.fbx" : "wall.fbx";

        // 2x2 modular cottage walls
        PlaceBuildingFbx(doorWall, cottage.transform, new Vector3(-0.5f, 0f, 0.5f), Quaternion.identity, Vector3.one, mat, true);
        PlaceBuildingFbx(winWall, cottage.transform, new Vector3(0.5f, 0f, 0.5f), Quaternion.identity, Vector3.one, mat, true);
        PlaceBuildingFbx(backWall, cottage.transform, new Vector3(-0.5f, 0f, -0.5f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, mat, true);
        PlaceBuildingFbx(winWall, cottage.transform, new Vector3(0.5f, 0f, -0.5f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, mat, true);

        PlaceBuildingFbx(sideWall, cottage.transform, new Vector3(-1.0f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), Vector3.one, mat, true);
        PlaceBuildingFbx(sideWall, cottage.transform, new Vector3(1.0f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, mat, true);

        // Pitched gable roof + chimney
        PlaceBuildingFbx("roof-high-gable.fbx", cottage.transform, new Vector3(-0.5f, 1.0f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.1f, 1.15f, 1.1f), mat, true);
        PlaceBuildingFbx("roof-high-gable.fbx", cottage.transform, new Vector3(0.5f, 1.0f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.1f, 1.15f, 1.1f), mat, true);
        PlaceBuildingFbx("roof-high-gable-end.fbx", cottage.transform, new Vector3(-1.0f, 1.0f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.1f, 1.15f, 1.1f), mat, true);
        PlaceBuildingFbx("roof-high-gable-end.fbx", cottage.transform, new Vector3(1.0f, 1.0f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.1f, 1.15f, 1.1f), mat, true);
        PlaceBuildingFbx("chimney.fbx", cottage.transform, new Vector3(0.45f, 1.55f, -0.25f), Quaternion.identity, Vector3.one * 1.05f, mat, true);
    }

    private static void BuildArchedBridge(Transform parent, Vector3 centerPos, Material mat)
    {
        GameObject bridge = new GameObject("CanalBridge");
        bridge.transform.SetParent(parent, false);
        bridge.transform.position = centerPos;

        // Stone arches spanning the canal
        PlaceBuildingFbx("wall-arch.fbx", bridge.transform, new Vector3(-1.1f, 0f, 0.65f), Quaternion.identity, new Vector3(1.25f, 1.05f, 0.85f), mat, true);
        PlaceBuildingFbx("wall-arch.fbx", bridge.transform, new Vector3(1.1f, 0f, 0.65f), Quaternion.identity, new Vector3(1.25f, 1.05f, 0.85f), mat, true);
        PlaceBuildingFbx("wall-arch.fbx", bridge.transform, new Vector3(-1.1f, 0f, -0.65f), Quaternion.identity, new Vector3(1.25f, 1.05f, 0.85f), mat, true);
        PlaceBuildingFbx("wall-arch.fbx", bridge.transform, new Vector3(1.1f, 0f, -0.65f), Quaternion.identity, new Vector3(1.25f, 1.05f, 0.85f), mat, true);

        // Wooden plank deck across the canal
        for (float x = -2.0f; x <= 2.0f; x += 1.0f)
        {
            PlaceBuildingFbx("planks.fbx", bridge.transform, new Vector3(x, 0.92f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.5f, 1.0f, 1.05f), mat, true);
            PlaceBuildingFbx("fence.fbx", bridge.transform, new Vector3(x, 0.98f, 0.72f), Quaternion.identity, Vector3.one * 1.0f, mat, true);
            PlaceBuildingFbx("fence.fbx", bridge.transform, new Vector3(x, 0.98f, -0.72f), Quaternion.identity, Vector3.one * 1.0f, mat, true);
        }

        // Stone stairs on both banks
        PlaceBuildingFbx("stairs-wide-stone.fbx", bridge.transform, new Vector3(-2.85f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.45f, 0.95f, 1.1f), mat, true);
        PlaceBuildingFbx("stairs-wide-stone.fbx", bridge.transform, new Vector3(2.85f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.45f, 0.95f, 1.1f), mat, true);
    }

    private static void PopulateNatureProps(Transform parent, NatureMaterialSet mats)
    {
        string[] deciduousTrees = { "CommonTree_1.fbx", "CommonTree_2.fbx", "CommonTree_3.fbx", "CommonTree_4.fbx", "CommonTree_5.fbx" };
        string[] pineTrees = { "Pine_1.fbx", "Pine_2.fbx", "Pine_3.fbx", "Pine_4.fbx", "Pine_5.fbx" };
        string[] bushes = { "Bush_Common.fbx", "Bush_Common_Flowers.fbx" };
        string[] rocks = { "Rock_Medium_1.fbx", "Rock_Medium_2.fbx", "Rock_Medium_3.fbx", "Pebble_Round_1.fbx", "Pebble_Round_3.fbx" };
        string[] grasses = { "Grass_Common_Short.fbx", "Grass_Common_Tall.fbx", "Grass_Wispy_Short.fbx", "Clover_1.fbx" };
        string[] flowers = { "Flower_3_Group.fbx", "Flower_4_Group.fbx", "Fern_1.fbx" };

        // Hand-placed hero framing trees along left/right riverbanks and behind the dam
        Vector3[] heroTreePositions =
        {
            // Right bank framing
            new Vector3(4.8f, 0f, -8.2f),
            new Vector3(8.4f, 0f, -5.0f),
            new Vector3(9.2f, 0f, -0.8f),
            new Vector3(8.8f, 0f, 3.2f),
            new Vector3(9.6f, 0f, 7.8f),
            new Vector3(4.0f, 0f, 9.8f),
            // Left bank framing (well clear of WheelSlot colliders)
            new Vector3(-5.6f, 0f, -8.0f),
            new Vector3(-8.8f, 0f, -4.5f),
            new Vector3(-9.5f, 0f, -0.5f),
            new Vector3(-9.2f, 0f, 4.2f),
            new Vector3(-4.2f, 0f, 9.6f),
            new Vector3(-9.4f, 0f, 10.2f),
            // Lush forest backdrop behind the dam & bridge
            new Vector3(-12.5f, 0f, 13.5f),
            new Vector3(-8.2f, 0f, 14.0f),
            new Vector3(-4.0f, 0f, 13.8f),
            new Vector3(-0.6f, 0f, 15.2f),
            new Vector3(2.8f, 0f, 14.2f),
            new Vector3(8.5f, 0f, 14.5f),
            new Vector3(12.2f, 0f, 13.0f),
            new Vector3(-14.0f, 0f, 18.0f),
            new Vector3(-9.5f, 0f, 18.5f),
            new Vector3(-5.0f, 0f, 17.8f),
            new Vector3(0.5f, 0f, 18.8f),
            new Vector3(5.2f, 0f, 18.0f),
            new Vector3(10.0f, 0f, 18.5f),
            new Vector3(14.2f, 0f, 17.5f),
            new Vector3(-11.5f, 0f, 22.5f),
            new Vector3(-6.0f, 0f, 22.0f),
            new Vector3(-1.0f, 0f, 23.0f),
            new Vector3(4.5f, 0f, 22.5f),
            new Vector3(11.0f, 0f, 22.0f),
            // Outer valley trees
            new Vector3(-13.2f, 0f, -2.5f),
            new Vector3(-12.8f, 0f, 5.5f),
            new Vector3(13.0f, 0f, -3.0f),
            new Vector3(12.8f, 0f, 5.2f)
        };

        System.Random rng = new System.Random(241990);

        for (int i = 0; i < heroTreePositions.Length; i++)
        {
            bool usePine = (i % 3 == 0) || heroTreePositions[i].z > 13.5f;
            string fbx = usePine
                ? pineTrees[rng.Next(pineTrees.Length)]
                : deciduousTrees[rng.Next(deciduousTrees.Length)];
            float s = (float)(0.85 + rng.NextDouble() * 0.45);
            float ry = (float)(rng.NextDouble() * 360.0);
            PlaceNatureFbx(fbx, parent, heroTreePositions[i], Quaternion.Euler(0f, ry, 0f), Vector3.one * s, mats);
        }

        // Bushes tucked along banks, cottages, and dam shoulders
        int bushCount = 0;
        for (int attempt = 0; attempt < 160 && bushCount < 38; attempt++)
        {
            float x = (float)(-12.5 + rng.NextDouble() * 25.0);
            float z = (float)(-9.5 + rng.NextDouble() * 24.0);
            if (IsInProtectedZone(x, z, 2.35f)) continue;

            string fbx = bushes[rng.Next(bushes.Length)];
            float s = (float)(0.75 + rng.NextDouble() * 0.55);
            float ry = (float)(rng.NextDouble() * 360.0);
            PlaceNatureFbx(fbx, parent, new Vector3(x, 0f, z), Quaternion.Euler(0f, ry, 0f), Vector3.one * s, mats);
            bushCount++;
        }

        // Rocks & boulders lining the canal shoulders and dam abutments
        Vector3[] bankRocks =
        {
            new Vector3(2.45f, 0f, -7.2f), new Vector3(2.5f, 0f, -1.8f), new Vector3(2.45f, 0f, 3.8f),
            new Vector3(2.6f, 0f, 5.6f), new Vector3(2.5f, 0f, 9.8f),
            new Vector3(-2.55f, 0f, -6.5f), new Vector3(-2.55f, 0f, 5.6f), new Vector3(-2.55f, 0f, 9.4f)
        };
        foreach (Vector3 rp in bankRocks)
        {
            string fbx = rocks[rng.Next(3)];
            float s = (float)(0.65 + rng.NextDouble() * 0.45);
            PlaceNatureFbx(fbx, parent, rp, Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f), Vector3.one * s, mats);
        }

        int rockCount = 0;
        for (int attempt = 0; attempt < 100 && rockCount < 22; attempt++)
        {
            float x = (float)(-11.5 + rng.NextDouble() * 23.0);
            float z = (float)(-9.0 + rng.NextDouble() * 22.0);
            if (IsInProtectedZone(x, z, 2.3f)) continue;

            string fbx = rocks[rng.Next(rocks.Length)];
            float s = (float)(0.55 + rng.NextDouble() * 0.55);
            PlaceNatureFbx(fbx, parent, new Vector3(x, 0f, z), Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f), Vector3.one * s, mats);
            rockCount++;
        }

        // Dense grass & flower clusters across the meadow so there is zero empty flat ground
        int grassCount = 0;
        for (int attempt = 0; attempt < 300 && grassCount < 95; attempt++)
        {
            float x = (float)(-12.0 + rng.NextDouble() * 24.0);
            float z = (float)(-9.5 + rng.NextDouble() * 24.5);
            if (Mathf.Abs(x) < 2.25f) continue; // keep out of river water
            if (IsNearAnyWheelSlot(x, z, WheelSlotClearRadius)) continue;
            if (IsInCottageFootprint(x, z)) continue;

            bool useFlower = (attempt % 4 == 0);
            string fbx = useFlower ? flowers[rng.Next(flowers.Length)] : grasses[rng.Next(grasses.Length)];
            float s = (float)(0.85 + rng.NextDouble() * 0.65);
            PlaceNatureFbx(fbx, parent, new Vector3(x, 0f, z), Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f), Vector3.one * s, mats);
            grassCount++;
        }
    }

    private static bool IsNearAnyWheelSlot(float x, float z, float clearRadius)
    {
        float[] wheelZs = { -3.2f, -0.2f, 2.8f };
        Vector2 p = new Vector2(x, z);
        foreach (float wz in wheelZs)
        {
            // Keep clear radius around both the WheelSlot center (-2.3, wz) and the wheel mesh (-1.2, wz)
            if (Vector2.Distance(p, new Vector2(-2.3f, wz)) < clearRadius) return true;
            if (Vector2.Distance(p, new Vector2(-1.2f, wz)) < clearRadius) return true;
        }
        return false;
    }

    private static bool IsInProtectedZone(float x, float z, float riverMargin)
    {
        // Keep river channel clear
        if (Mathf.Abs(x) < riverMargin) return true;
        // Keep 2.5u clear radius around all 3 WheelSlots and their wooden wheels
        if (IsNearAnyWheelSlot(x, z, WheelSlotClearRadius)) return true;
        // Keep bridge approaches clear
        if (Mathf.Abs(x) < 4.2f && z > 6.0f && z < 9.2f) return true;
        // Keep cottages & village square clear
        if (IsInCottageFootprint(x, z)) return true;
        return false;
    }

    private static bool IsInCottageFootprint(float x, float z)
    {
        // Right Front Cottage (5.6, -1.6)
        if (Vector2.Distance(new Vector2(x, z), new Vector2(5.6f, -1.6f)) < 2.6f) return true;
        // Right Back Cottage (6.2, 4.5)
        if (Vector2.Distance(new Vector2(x, z), new Vector2(6.2f, 4.5f)) < 2.6f) return true;
        // Left Mid Cottage (-6.9, 0.8)
        if (Vector2.Distance(new Vector2(x, z), new Vector2(-6.9f, 0.8f)) < 2.6f) return true;
        // Left Back Cottage (-6.1, 8.4)
        if (Vector2.Distance(new Vector2(x, z), new Vector2(-6.1f, 8.4f)) < 2.6f) return true;
        // Windmill (5.8, 11.2)
        if (Vector2.Distance(new Vector2(x, z), new Vector2(5.8f, 11.2f)) < 2.4f) return true;
        // Fountain (4.1, 1.6)
        if (Vector2.Distance(new Vector2(x, z), new Vector2(4.1f, 1.6f)) < 1.6f) return true;
        return false;
    }

    private static GameObject PlaceBuildingFbx(
        string fbxName,
        Transform parent,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale,
        Material buildingMat,
        bool localSpace = false)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BuildingsFbxDir}/{fbxName}");
        if (prefab == null) return null;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (inst == null) inst = Object.Instantiate(prefab, parent);

        if (localSpace)
        {
            inst.transform.localPosition = position;
            inst.transform.localRotation = rotation;
            inst.transform.localScale = scale;
        }
        else
        {
            inst.transform.position = position;
            inst.transform.rotation = rotation;
            inst.transform.localScale = scale;
        }

        foreach (Collider col in inst.GetComponentsInChildren<Collider>(true))
        {
            Object.DestroyImmediate(col);
        }

        if (buildingMat != null)
        {
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = buildingMat;
                r.sharedMaterials = mats;
            }
        }
        return inst;
    }

    private static GameObject PlaceNatureFbx(
        string fbxName,
        Transform parent,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale,
        NatureMaterialSet natureMats)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{NatureFbxDir}/{fbxName}");
        if (prefab == null) return null;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (inst == null) inst = Object.Instantiate(prefab, parent);

        inst.transform.position = position;
        inst.transform.rotation = rotation;
        inst.transform.localScale = scale;

        foreach (Collider col in inst.GetComponentsInChildren<Collider>(true))
        {
            Object.DestroyImmediate(col);
        }

        string lowerFbx = fbxName.ToLowerInvariant();
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
        {
            Material[] orig = r.sharedMaterials;
            Material[] mapped = new Material[orig.Length];
            for (int i = 0; i < orig.Length; i++)
            {
                string matName = (orig[i] != null ? orig[i].name : string.Empty).ToLowerInvariant();
                mapped[i] = ResolveNatureMaterial(lowerFbx, matName, natureMats);
            }
            r.sharedMaterials = mapped;
        }

        return inst;
    }

    private static Material ResolveNatureMaterial(string lowerFbx, string matName, NatureMaterialSet mats)
    {
        if (matName.Contains("bark") || matName.Contains("wood") || matName.Contains("trunk"))
            return lowerFbx.Contains("twisted") ? mats.twistedBark : mats.bark;

        if (matName.Contains("pine") || lowerFbx.Contains("pine"))
            return mats.pineLeaves;

        if (matName.Contains("leaf") || matName.Contains("leaves") || matName.Contains("foliage") || matName.Contains("bush"))
            return lowerFbx.Contains("twisted") ? mats.twistedLeaves : mats.leaves;

        if (matName.Contains("flower") || matName.Contains("petal"))
            return mats.flowers;

        if (matName.Contains("grass") || matName.Contains("clover") || matName.Contains("fern") || matName.Contains("plant"))
            return mats.grass;

        if (matName.Contains("path"))
            return mats.pathRocks;

        if (matName.Contains("rock") || matName.Contains("pebble") || matName.Contains("stone"))
            return mats.rocks;

        if (matName.Contains("mushroom"))
            return mats.mushrooms;

        // Fallback by FBX filename
        if (lowerFbx.Contains("flower") || lowerFbx.Contains("petal")) return mats.flowers;
        if (lowerFbx.Contains("grass") || lowerFbx.Contains("clover") || lowerFbx.Contains("fern") || lowerFbx.Contains("plant")) return mats.grass;
        if (lowerFbx.Contains("rockpath")) return mats.pathRocks;
        if (lowerFbx.Contains("rock") || lowerFbx.Contains("pebble")) return mats.rocks;
        if (lowerFbx.Contains("mushroom")) return mats.mushrooms;
        if (lowerFbx.Contains("bush")) return mats.leaves;
        return mats.bark;
    }

    // =========================================================================
    // 3. FLATTERING 3/4 CAMERA ANGLE
    // =========================================================================

    private static void ConfigureFlatteringCameraAngle()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(2.8f, 6.2f, -10.8f);
            cam.transform.LookAt(new Vector3(-0.4f, 1.3f, 2.5f));
            cam.fieldOfView = 55f;
            cam.clearFlags = CameraClearFlags.Skybox;
            EditorUtility.SetDirty(cam.transform);
            EditorUtility.SetDirty(cam);
        }

        // Gently orient WheelSlot world-space labels toward the 3/4 camera angle
        foreach (WaterWheelSlot slot in Object.FindObjectsByType<WaterWheelSlot>(FindObjectsSortMode.None))
        {
            Transform labelCanvas = slot.transform.Find("WorldLabelCanvas");
            if (labelCanvas != null && cam != null)
            {
                labelCanvas.rotation = cam.transform.rotation;
                EditorUtility.SetDirty(labelCanvas);
            }
        }
    }

    // =========================================================================
    // 4. POLISH: CLEAR WHEELSLOTS, FLOATING WHEEL LABELS & TOP HUD READABILITY
    // =========================================================================

    private static void ClearPropsAroundWheelSlots(float clearRadius)
    {
        GameObject villageRoot = GameObject.Find(VillageRootName);
        if (villageRoot == null) return;

        WaterWheelSlot[] slots = Object.FindObjectsByType<WaterWheelSlot>(FindObjectsSortMode.None);
        if (slots.Length == 0) return;

        // Collect 2D (XZ) centers for each WheelSlot and its wheel mesh
        var centers = new System.Collections.Generic.List<Vector2>();
        foreach (var slot in slots)
        {
            Vector3 sp = slot.transform.position;
            centers.Add(new Vector2(sp.x, sp.z));
            Transform t1 = slot.transform.Find("Tier1_WoodWheel");
            if (t1 != null)
            {
                Vector3 wp = t1.position;
                centers.Add(new Vector2(wp.x, wp.z));
            }
        }

        Transform natureGroup = villageRoot.transform.Find("NatureProps");
        if (natureGroup != null)
        {
            for (int i = natureGroup.childCount - 1; i >= 0; i--)
            {
                Transform child = natureGroup.GetChild(i);
                Vector2 cp = new Vector2(child.position.x, child.position.z);
                if (centers.Any(c => Vector2.Distance(cp, c) < clearRadius))
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }
    }

    private static void PolishFloatingWheelLabels()
    {
        // Hide off-screen world-space wheel labels; GameplayHUD now hosts a clean bottom HorizontalLayoutGroup row!
        WaterWheelSlot[] slots = Object.FindObjectsByType<WaterWheelSlot>(FindObjectsSortMode.None);
        foreach (WaterWheelSlot slot in slots)
        {
            Transform wCanvasTr = slot.transform.Find("WorldLabelCanvas");
            if (wCanvasTr != null)
            {
                wCanvasTr.gameObject.SetActive(false);
                EditorUtility.SetDirty(wCanvasTr.gameObject);
            }
        }
    }

    private static void PolishTopHUDReadability()
    {
        GameObject hud = GameObject.Find("GameplayHUD");
        if (hud == null)
        {
            UIManager ui = Object.FindFirstObjectByType<UIManager>();
            if (ui != null) hud = ui.gameplayHudPanel;
        }
        if (hud == null) return;

        Sprite pillSprite = LoadOrConfigureSlicedSprite(KenneyPillSpritePath, new Vector4(24, 24, 24, 24));
        Sprite borderSprite = LoadOrConfigureSlicedSprite(KenneyBorderSpritePath, new Vector4(24, 24, 24, 24));

        // 1. Main dark semi-transparent rounded top HUD backing bar
        Transform barTr = hud.transform.Find(TopHudBackingName);
        GameObject barObj;
        if (barTr == null)
        {
            barObj = new GameObject(TopHudBackingName);
            barObj.transform.SetParent(hud.transform, false);
        }
        else
        {
            barObj = barTr.gameObject;
        }
        barObj.transform.SetAsFirstSibling();

        Image barImg = GetOrAddComponent<Image>(barObj);
        RectTransform barRt = barImg.rectTransform;
        barRt.anchorMin = new Vector2(0f, 1f);
        barRt.anchorMax = new Vector2(1f, 1f);
        barRt.pivot = new Vector2(0.5f, 1f);
        barRt.anchoredPosition = new Vector2(0f, -14f);
        barRt.sizeDelta = new Vector2(-32f, 232f);

        if (pillSprite != null)
        {
            barImg.sprite = pillSprite;
            barImg.type = Image.Type.Sliced;
        }
        barImg.color = new Color(0.05f, 0.09f, 0.16f, 0.72f);
        barImg.raycastTarget = false;
        EditorUtility.SetDirty(barImg);

        // 2. Subtle nested dark pills behind StageTitle, Money/Income, and Water Quality
        CreateOrUpdateHudSubPill(
            barObj.transform,
            "StageTitlePill",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -44f), new Vector2(540f, 56f),
            borderSprite ?? pillSprite,
            new Color(0.08f, 0.16f, 0.28f, 0.78f));

        CreateOrUpdateHudSubPill(
            barObj.transform,
            "EconomyPill",
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(248f, -152f), new Vector2(456f, 134f),
            pillSprite,
            new Color(0.03f, 0.07f, 0.12f, 0.58f));

        CreateOrUpdateHudSubPill(
            barObj.transform,
            "WaterQualityPill",
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-202f, -142f), new Vector2(368f, 114f),
            pillSprite,
            new Color(0.03f, 0.07f, 0.12f, 0.58f));

        // 3. Add crisp outline & drop shadow to top HUD texts for maximum legibility over bright sky/trees
        string[] topHudTexts = { "StageTitle", "MoneyText", "IncomeRateText", "WQLabel" };
        foreach (string textName in topHudTexts)
        {
            Transform t = hud.transform.Find(textName);
            if (t != null && t.TryGetComponent<Text>(out Text txt))
            {
                txt.fontStyle = FontStyle.Bold;
                ApplyTextOutlineAndShadow(t.gameObject, new Color(0f, 0f, 0f, 0.75f), new Color(0f, 0f, 0f, 0.65f));
                EditorUtility.SetDirty(txt);
            }
        }
    }

    private static void CreateOrUpdateHudSubPill(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Sprite sprite,
        Color color)
    {
        Transform existing = parent.Find(name);
        GameObject obj = existing != null ? existing.gameObject : new GameObject(name);
        if (existing == null) obj.transform.SetParent(parent, false);

        Image img = GetOrAddComponent<Image>(obj);
        SetRect(img.rectTransform, anchorMin, anchorMax, anchoredPos, sizeDelta);
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }
        img.color = color;
        img.raycastTarget = false;
        EditorUtility.SetDirty(img);
    }

    private static void ApplyTextOutlineAndShadow(GameObject go, Color outlineColor, Color shadowColor)
    {
        Outline outline = GetOrAddComponent<Outline>(go);
        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Shadow shadow = GetOrAddComponent<Shadow>(go);
        shadow.effectColor = shadowColor;
        shadow.effectDistance = new Vector2(0f, -2.5f);
    }

    private static Sprite LoadOrConfigureSlicedSprite(string assetPath, Vector4 border)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            bool isMainSheet = assetPath == MainMenuLogoAssetPath
                            || assetPath == MainMenuBgAssetPath
                            || assetPath == LevelSpritesheetPath
                            || assetPath == CustomButtonsSheetPath;
            int targetMaxSize = (assetPath == MainMenuBgAssetPath || assetPath == LevelSpritesheetPath || assetPath == CustomButtonsSheetPath) ? 4096 : 2048;
            FilterMode targetFilter = isMainSheet ? FilterMode.Trilinear : FilterMode.Bilinear;
            bool needsReimport = importer.textureType != TextureImporterType.Sprite
                                 || importer.spriteImportMode != SpriteImportMode.Single
                                 || importer.spriteBorder != border
                                 || importer.mipmapEnabled != isMainSheet
                                 || (isMainSheet && importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter)
                                 || importer.filterMode != targetFilter
                                 || importer.maxTextureSize != targetMaxSize
                                 || importer.textureCompression != TextureImporterCompression.Uncompressed;
            if (needsReimport)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.mipmapEnabled = isMainSheet;
                if (isMainSheet) importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                importer.filterMode = targetFilter;
                importer.maxTextureSize = targetMaxSize;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void OptimizeAllUISpritesAndVisualCrispness()
    {
        // 1. Reimport all UI textures under Assets/Art/UI/ with Bilinear, Uncompressed, Mipmaps OFF, MaxSize 2048/4096
        if (AssetDatabase.IsValidFolder("Assets/Art/UI"))
        {
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/UI" });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in texGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;

                    bool isMainFour = path.Equals(MainMenuLogoAssetPath, System.StringComparison.OrdinalIgnoreCase)
                                   || path.Equals(MainMenuBgAssetPath, System.StringComparison.OrdinalIgnoreCase)
                                   || path.Equals(LevelSpritesheetPath, System.StringComparison.OrdinalIgnoreCase)
                                   || path.Equals(CustomButtonsSheetPath, System.StringComparison.OrdinalIgnoreCase);
                    bool isHeroSheet = path.Equals(MainMenuBgAssetPath, System.StringComparison.OrdinalIgnoreCase)
                                    || path.Equals(LevelSpritesheetPath, System.StringComparison.OrdinalIgnoreCase)
                                    || path.Equals(CustomButtonsSheetPath, System.StringComparison.OrdinalIgnoreCase);
                    int targetMaxSize = isHeroSheet ? 4096 : 2048;
                    FilterMode targetFilter = isMainFour ? FilterMode.Trilinear : FilterMode.Bilinear;

                    bool changed = false;
                    if (ti.filterMode != targetFilter) { ti.filterMode = targetFilter; changed = true; }
                    if (ti.mipmapEnabled != isMainFour) { ti.mipmapEnabled = isMainFour; changed = true; }
                    if (isMainFour && ti.mipmapFilter != TextureImporterMipFilter.KaiserFilter) { ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter; changed = true; }
                    if (ti.maxTextureSize != targetMaxSize) { ti.maxTextureSize = targetMaxSize; changed = true; }
                    if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (ti.anisoLevel < 4) { ti.anisoLevel = 4; changed = true; }

                    // Ensure Standalone platform override also uses Uncompressed + targetMaxSize
                    TextureImporterPlatformSettings standalone = ti.GetPlatformTextureSettings("Standalone");
                    if (standalone.overridden && (standalone.textureCompression != TextureImporterCompression.Uncompressed || standalone.maxTextureSize < targetMaxSize))
                    {
                        standalone.textureCompression = TextureImporterCompression.Uncompressed;
                        standalone.maxTextureSize = targetMaxSize;
                        ti.SetPlatformTextureSettings(standalone);
                        changed = true;
                    }

                    // Ensure single sprites are Sprite type without altering Multiple-sliced LevelUI_Spritesheet
                    if (ti.textureType != TextureImporterType.Sprite)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        changed = true;
                    }

                    if (changed)
                    {
                        ti.SaveAndReimport();
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        // 2. Enforce CanvasScaler (Scale With Screen Size, 1080x1920, Match 0.5) & crisp unstretched Text
        Canvas mainCanvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .FirstOrDefault(c => c.renderMode == RenderMode.ScreenSpaceOverlay);
        if (mainCanvas != null)
        {
            CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(mainCanvas.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            EditorUtility.SetDirty(scaler);

            foreach (Text txt in mainCanvas.GetComponentsInChildren<Text>(true))
            {
                if (txt.rectTransform.localScale != Vector3.one)
                {
                    txt.rectTransform.localScale = Vector3.one;
                }
                EditorUtility.SetDirty(txt);
            }
        }

        // 3. Ensure 3D Anisotropic Filtering & 4x MSAA in QualitySettings
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
    }

    // =========================================================================
    // 5. FULL CONTENT UPGRADE: SPLASH, CREDITS, 10 LEVELS, 4 UPGRADES,
    //    3 WHEEL EVOLUTIONS & 4 POOLED RIVER DEBRIS TYPES
    // =========================================================================

    private static void UpgradeGameContentAndUIInScene()
    {
        Directory.CreateDirectory("Assets/ScriptableObjects");
        Directory.CreateDirectory(LevelsFolder);

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        UIManager ui = Object.FindFirstObjectByType<UIManager>();
        ObjectPooler pooler = Object.FindFirstObjectByType<ObjectPooler>();
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (builtinFont == null) builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // 1. Create / update 10 LevelStageData ScriptableObjects
        LevelStageData[] levels = CreateOrUpdateTenLevels();

        // 2. Create / update 4 UpgradeData ScriptableObjects
        UpgradeData upgWheel = CreateOrLoadAsset<UpgradeData>("Assets/ScriptableObjects/Upgrade_Turbine.asset");
        upgWheel.upgradeId = "wheel_power";
        upgWheel.upgradeName = "Water Wheel Speed/Power";
        upgWheel.description = "+$4/s & +12% spin speed per wheel";
        upgWheel.upgradeType = UpgradeType.WheelTurbineOutput;
        upgWheel.baseCost = 80;
        upgWheel.costGrowth = 1.5f;
        upgWheel.valuePerLevel = 4f;
        upgWheel.maxLevel = 10;
        EditorUtility.SetDirty(upgWheel);

        UpgradeData upgWidth = CreateOrLoadAsset<UpgradeData>("Assets/ScriptableObjects/Upgrade_DamFlow.asset");
        upgWidth.upgradeId = "canal_width";
        upgWidth.upgradeName = "Canal Width";
        upgWidth.description = "+15% total canal income multiplier";
        upgWidth.upgradeType = UpgradeType.CanalFlowEfficiency;
        upgWidth.baseCost = 100;
        upgWidth.costGrowth = 1.55f;
        upgWidth.valuePerLevel = 0.15f;
        upgWidth.maxLevel = 10;
        EditorUtility.SetDirty(upgWidth);

        UpgradeData upgFilter = CreateOrLoadAsset<UpgradeData>("Assets/ScriptableObjects/Upgrade_BioFilter.asset");
        upgFilter.upgradeId = "river_filter";
        upgFilter.upgradeName = "River Filter";
        upgFilter.description = "-12% water pollution rate";
        upgFilter.upgradeType = UpgradeType.WaterPurifierFilter;
        upgFilter.baseCost = 90;
        upgFilter.costGrowth = 1.5f;
        upgFilter.valuePerLevel = 0.12f;
        upgFilter.maxLevel = 10;
        EditorUtility.SetDirty(upgFilter);

        UpgradeData upgValve = CreateOrLoadAsset<UpgradeData>(ValveUpgradeAssetPath);
        upgValve.upgradeId = "dam_valve";
        upgValve.upgradeName = "Dam Valve Automation";
        upgValve.description = "+12% dam boost & -10% slam penalty";
        upgValve.upgradeType = UpgradeType.DamValveAutomation;
        upgValve.baseCost = 120;
        upgValve.costGrowth = 1.55f;
        upgValve.valuePerLevel = 0.12f;
        upgValve.maxLevel = 10;
        EditorUtility.SetDirty(upgValve);

        if (gm != null)
        {
            gm.stages = levels;
            gm.turbineUpgradeData = upgWheel;
            gm.flowUpgradeData = upgWidth;
            gm.filterUpgradeData = upgFilter;
            gm.valveUpgradeData = upgValve;

            RiverDebrisSpawner spawner = gm.GetComponent<RiverDebrisSpawner>();
            if (spawner == null) spawner = gm.gameObject.AddComponent<RiverDebrisSpawner>();
            gm.debrisSpawner = spawner;
            EditorUtility.SetDirty(gm);
        }

        // 3. Upgrade Splash Screen, Credits Screen, 10-Level Select & 4-Card Shop UI
        if (ui != null && canvas != null)
        {
            UpdateSplashTextOnlyCanalKeeper(ui);
            BuildOrUpdateCreditsUI(canvas, ui, builtinFont);
            BuildOrUpdateTenLevelSelectUI(ui, builtinFont);
            BuildOrUpdateFourUpgradeShopUI(ui, builtinFont);
            EditorUtility.SetDirty(ui);
        }

        // 4. Upgrade 3 Visible Wheel Evolution Tiers on WheelSlot_1/2/3
        UpgradeWheelSlotEvolutionVisuals();

        // 5. Setup 4 Pooled River Debris Templates & Pools in ObjectPooler
        if (pooler != null)
        {
            SetupPooledRiverDebris(pooler);
            EditorUtility.SetDirty(pooler);
        }

        // 6. Setup 3-State Dam Gate Animator, Physics Sluice Gate & Spillway VFX
        SetupDamGateAnimatorAndVfx(gm);

        // 7. Setup Cinemachine Impulse Rig (Brain + CinemachineCamera + Listener + Source)
        SetupCinemachineImpulseRig(gm);

        // 8. Add SFX Mute Toggle to SettingsPanel (backed by PlayerPrefs)
        if (ui != null)
        {
            BuildOrUpdateSfxMuteToggle(ui, builtinFont);
            EditorUtility.SetDirty(ui);
        }

        // 9. Wire DailyChallengeService (REST + Offline Fallback) & Full Cozy Kenney UI Makeover
        if (gm != null && gm.GetComponent<DailyChallengeService>() == null)
        {
            gm.gameObject.AddComponent<DailyChallengeService>();
        }
        if (ui != null && canvas != null)
        {
            ApplyCozyKenneyUIMakeover(canvas, ui, builtinFont);
            EditorUtility.SetDirty(ui);
        }

        AssetDatabase.SaveAssets();
    }

    private static LevelStageData[] CreateOrUpdateTenLevels()
    {
        LevelStageData[] levels = new LevelStageData[10];
        string[] names =
        {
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
        double[] starts = { 60, 85, 110, 140, 175, 210, 260, 310, 370, 450 };
        double[] targets = { 450, 850, 1400, 1900, 2800, 4000, 5600, 6800, 9200, 13000 };
        float[] drains = { 4.2f, 4.8f, 5.5f, 4.4f, 6.2f, 6.8f, 7.4f, 5.2f, 8.2f, 9.0f };
        float[] flows = { 0.90f, 1.00f, 1.10f, 0.95f, 1.25f, 1.35f, 1.45f, 1.05f, 1.55f, 1.70f };
        float[] spawns = { 4.8f, 4.3f, 3.8f, 5.0f, 3.4f, 3.1f, 2.8f, 4.6f, 2.5f, 2.2f };
        int[] bonuses = { 120, 180, 260, 340, 450, 580, 740, 900, 1150, 1600 };
        Color[] grounds =
        {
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
            string assetPath = $"{LevelsFolder}/Level_{i + 1:00}.asset";
            LevelStageData st = CreateOrLoadAsset<LevelStageData>(assetPath);
            st.levelNumber = i + 1;
            st.stageTitle = names[i];
            st.startingMoney = starts[i];
            st.targetMoney = targets[i];
            st.qualityDrainRate = drains[i];
            st.qualityRecoverRate = 4.8f;
            st.minWinQuality = 50f;
            st.completionBonusCoins = bonuses[i];
            st.flowSpeed = flows[i];
            st.debrisSpawnInterval = spawns[i];
            st.isRestStage = (i == 3 || i == 7);
            st.restBeatInterval = st.isRestStage ? 14f : 20f;
            st.restBeatDuration = st.isRestStage ? 6f : 5f;
            st.groundColor = grounds[i];
            EditorUtility.SetDirty(st);
            levels[i] = st;
        }
        return levels;
    }

    private static void UpdateSplashTextOnlyCanalKeeper(UIManager ui)
    {
        if (ui.splashPanel == null) return;
        Transform t = ui.splashPanel.transform.Find("SplashTxt");
        if (t != null && t.TryGetComponent<Text>(out Text txt))
        {
            txt.text = "CANAL KEEPER";
            txt.fontSize = 68;
            txt.fontStyle = FontStyle.Bold;
            EditorUtility.SetDirty(txt);
        }
    }

    private static void BuildOrUpdateCreditsUI(Canvas canvas, UIManager ui, Font font)
    {
        // Main Menu: locate existing CreditsBtn recursively so we NEVER create a duplicate stray blue bar!
        if (ui.mainMenuPanel != null)
        {
            Transform existingCredBtn = FindChildRecursive(ui.mainMenuPanel.transform, "CreditsBtn");
            Button credBtn = existingCredBtn != null
                ? existingCredBtn.GetComponent<Button>()
                : CreateButton(ui.mainMenuPanel.transform, "CreditsBtn", "CREDITS", font, 36, new Color(0.22f, 0.42f, 0.56f), Color.white);
            credBtn.onClick.RemoveAllListeners();
            credBtn.onClick.AddListener(ui.OnClickOpenCredits);
            EditorUtility.SetDirty(credBtn);
        }

        // Pause Menu: adjust spacing cleanly and add PauseCreditsBtn
        if (ui.pausePanel != null)
        {
            RepositionChild(ui.pausePanel.transform, "ResumeBtn", new Vector2(0.5f, 0.58f), new Vector2(520, 98));
            RepositionChild(ui.pausePanel.transform, "PauseRetryBtn", new Vector2(0.5f, 0.46f), new Vector2(520, 98));

            Transform existingPCred = ui.pausePanel.transform.Find("PauseCreditsBtn");
            Button pCredBtn = existingPCred != null
                ? existingPCred.GetComponent<Button>()
                : CreateButton(ui.pausePanel.transform, "PauseCreditsBtn", "CREDITS", font, 34, new Color(0.22f, 0.42f, 0.56f), Color.white);
            SetRect(pCredBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(520, 98));
            pCredBtn.onClick.RemoveAllListeners();
            pCredBtn.onClick.AddListener(ui.OnClickOpenCredits);
            EditorUtility.SetDirty(pCredBtn);

            RepositionChild(ui.pausePanel.transform, "PauseMenuBtn", new Vector2(0.5f, 0.22f), new Vector2(520, 98));
        }

        // Credits Panel Overlay
        Transform existingPanel = canvas.transform.Find("CreditsPanel");
        if (existingPanel != null)
        {
            Object.DestroyImmediate(existingPanel.gameObject);
        }

        GameObject creditsObj = CreatePanel(canvas.transform, "CreditsPanel", new Color(0.06f, 0.11f, 0.18f, 0.97f));
        ui.creditsPanel = creditsObj;

        Sprite pillSprite = LoadOrConfigureSlicedSprite(KenneyPillSpritePath, new Vector4(24, 24, 24, 24));
        GameObject card = CreatePanel(creditsObj.transform, "CreditsCard", new Color(0.11f, 0.18f, 0.28f, 0.96f));
        SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(900, 920));
        if (pillSprite != null && card.TryGetComponent<Image>(out Image cardImg))
        {
            cardImg.sprite = pillSprite;
            cardImg.type = Image.Type.Sliced;
        }

        Text header = CreateText(card.transform, "CreditsHeader", "CREDITS", font, 56, new Color(0.45f, 0.92f, 1f));
        header.fontStyle = FontStyle.Bold;
        SetRect(header.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(800, 90));

        string creditsBody =
            "CANAL KEEPER\n\n" +
            "3D Art & Environment Assets:\n" +
            "• Stylized Nature MegaKit by Quaternius\n" +
            "• Fantasy Town Kit by Kenney\n\n" +
            "UI & Skybox Assets:\n" +
            "• UI Pack by Kenney\n" +
            "• Fantasy Skybox FREE by Render Knight\n\n" +
            "Thank you for playing!";

        Text body = CreateText(card.transform, "CreditsBody", creditsBody, font, 32, Color.white);
        body.alignment = TextAnchor.MiddleCenter;
        body.lineSpacing = 1.25f;
        SetRect(body.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.48f), Vector2.zero, new Vector2(820, 620));

        Button backBtn = CreateButton(creditsObj.transform, "CreditsBackBtn", "BACK / CLOSE", font, 36, new Color(0.22f, 0.65f, 0.38f), Color.white);
        SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(480, 100));
        backBtn.onClick.AddListener(ui.OnClickCloseCredits);

        creditsObj.SetActive(false);
    }

    private static void BuildOrUpdateTenLevelSelectUI(UIManager ui, Font font)
    {
        if (ui.levelSelectPanel == null) return;
        Transform panel = ui.levelSelectPanel.transform;

        // Clear old StageBtn_* buttons so we build a clean 2x5 grid for all 10 levels
        for (int i = panel.childCount - 1; i >= 0; i--)
        {
            Transform child = panel.GetChild(i);
            if (child.name.StartsWith("StageBtn_"))
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        ui.levelButtons = new Button[10];
        ui.levelButtonLabels = new Text[10];

        for (int i = 0; i < 10; i++)
        {
            int capturedIndex = i;
            int col = i % 2;
            int row = i / 2;
            float anchorX = col == 0 ? 0.27f : 0.73f;
            float anchorY = 0.76f - row * 0.135f;

            Button lb = CreateButton(panel, $"StageBtn_{i + 1}", $"Level {i + 1}", font, 24, new Color(0.16f, 0.45f, 0.68f), Color.white);
            SetRect(lb.GetComponent<RectTransform>(), new Vector2(anchorX, anchorY), new Vector2(anchorX, anchorY), Vector2.zero, new Vector2(455, 118));
            lb.onClick.AddListener(() => ui.OnClickSelectLevel(capturedIndex));

            Text lbl = lb.GetComponentInChildren<Text>();
            if (lbl != null)
            {
                lbl.resizeTextForBestFit = true;
                lbl.resizeTextMinSize = 16;
                lbl.resizeTextMaxSize = 24;
            }

            ui.levelButtons[i] = lb;
            ui.levelButtonLabels[i] = lbl;
        }
    }

    private static void BuildOrUpdateFourUpgradeShopUI(UIManager ui, Font font)
    {
        if (ui.shopPanel == null) return;
        Transform panel = ui.shopPanel.transform;

        // Clear old UpgradeCard_* so we build 4 cleanly spaced cards
        for (int i = panel.childCount - 1; i >= 0; i--)
        {
            Transform child = panel.GetChild(i);
            if (child.name.StartsWith("UpgradeCard_"))
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        ui.shopItemTitles = new Text[4];
        ui.shopItemCosts = new Text[4];
        ui.shopBuyButtons = new Button[4];

        for (int i = 0; i < 4; i++)
        {
            int capturedType = i;
            float anchorY = 0.69f - i * 0.155f;

            GameObject card = CreatePanel(panel, $"UpgradeCard_{i}", new Color(0.20f, 0.24f, 0.34f, 1f));
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, anchorY), new Vector2(0.5f, anchorY), Vector2.zero, new Vector2(900, 142));

            Text tInfo = CreateText(card.transform, "Info", "Upgrade", font, 25, Color.white);
            tInfo.alignment = TextAnchor.MiddleLeft;
            tInfo.resizeTextForBestFit = true;
            tInfo.resizeTextMinSize = 18;
            tInfo.resizeTextMaxSize = 26;
            SetRect(tInfo.rectTransform, new Vector2(0.35f, 0.5f), new Vector2(0.35f, 0.5f), Vector2.zero, new Vector2(560, 122));
            ui.shopItemTitles[i] = tInfo;

            Button buyB = CreateButton(card.transform, "BuyBtn", "Upgrade: 80", font, 24, new Color(0.2f, 0.68f, 0.35f), Color.white);
            SetRect(buyB.GetComponent<RectTransform>(), new Vector2(0.83f, 0.5f), new Vector2(0.83f, 0.5f), Vector2.zero, new Vector2(250, 96));
            buyB.onClick.AddListener(() => ui.OnClickBuyUpgrade(capturedType));
            ui.shopBuyButtons[i] = buyB;
            ui.shopItemCosts[i] = buyB.GetComponentInChildren<Text>();
        }
    }

    private static void UpgradeWheelSlotEvolutionVisuals()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) return;

        Material matWood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Wood.mat");
        Material matSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Steel.mat");
        Material matGold = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Gold.mat");

        Material matGoldGlow = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Mat_GoldGlow_URP.mat", urpLit);
        ConfigureURPLitMaterial(matGoldGlow, new Color(1.0f, 0.88f, 0.35f, 1f), null, 0.5f, 0.85f);
        if (matGoldGlow.HasProperty("_EmissionColor"))
        {
            matGoldGlow.EnableKeyword("_EMISSION");
            matGoldGlow.SetColor("_EmissionColor", new Color(0.55f, 0.92f, 1.0f, 1f) * 2.2f);
            EditorUtility.SetDirty(matGoldGlow);
        }

        WaterWheelSlot[] slots = Object.FindObjectsByType<WaterWheelSlot>(FindObjectsSortMode.None);
        foreach (WaterWheelSlot slot in slots)
        {
            // Tier 1: Basic wooden water wheel
            Transform t1 = slot.transform.Find("Tier1_WoodWheel");
            if (t1 != null)
            {
                t1.localPosition = new Vector3(1.1f, 0.2f, 0f);
                t1.localRotation = Quaternion.Euler(0f, 0f, 90f);
                t1.localScale = new Vector3(1.5f, 0.35f, 1.5f);
                if (matWood != null && t1.TryGetComponent<Renderer>(out var r1)) r1.sharedMaterial = matWood;
            }

            // Tier 2: Reinforced iron/timber wheel (larger scale + iron rim & timber core)
            Transform t2 = slot.transform.Find("Tier2_SteelTurbine");
            if (t2 != null)
            {
                t2.localPosition = new Vector3(1.1f, 0.28f, 0f);
                t2.localRotation = Quaternion.Euler(0f, 0f, 90f);
                t2.localScale = new Vector3(1.85f, 0.46f, 1.85f);
                if (matSteel != null && t2.TryGetComponent<Renderer>(out var r2)) r2.sharedMaterial = matSteel;

                Transform timberCore = t2.Find("IronWheelTimberCore");
                if (timberCore == null)
                {
                    GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    core.name = "IronWheelTimberCore";
                    core.transform.SetParent(t2, false);
                    Object.DestroyImmediate(core.GetComponent<Collider>());
                    timberCore = core.transform;
                }
                timberCore.localPosition = Vector3.zero;
                timberCore.localRotation = Quaternion.identity;
                timberCore.localScale = new Vector3(0.68f, 1.18f, 0.68f);
                if (matWood != null && timberCore.TryGetComponent<Renderer>(out var rc)) rc.sharedMaterial = matWood;
            }

            // Tier 3: Golden turbine wheel (largest scale + glowing cyan-gold accent core)
            Transform t3 = slot.transform.Find("Tier3_HydroStation");
            if (t3 != null)
            {
                t3.localPosition = new Vector3(1.1f, 0.36f, 0f);
                t3.localRotation = Quaternion.Euler(0f, 0f, 90f);
                t3.localScale = new Vector3(2.15f, 0.56f, 2.15f);
                if (matGold != null && t3.TryGetComponent<Renderer>(out var r3)) r3.sharedMaterial = matGold;

                Transform glowCore = t3.Find("GoldenGlowAccent");
                if (glowCore == null)
                {
                    GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    glow.name = "GoldenGlowAccent";
                    glow.transform.SetParent(t3, false);
                    Object.DestroyImmediate(glow.GetComponent<Collider>());
                    glowCore = glow.transform;
                }
                glowCore.localPosition = Vector3.zero;
                glowCore.localRotation = Quaternion.identity;
                glowCore.localScale = new Vector3(0.55f, 1.25f, 0.55f);
                if (glowCore.TryGetComponent<Renderer>(out var rg)) rg.sharedMaterial = matGoldGlow;
            }

            EditorUtility.SetDirty(slot);
        }
    }

    private static void SetupPooledRiverDebris(ObjectPooler pooler)
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) return;

        Material leavesMat = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Debris_Leaves_URP.mat", urpLit);
        ConfigureURPLitMaterial(leavesMat, new Color(0.28f, 0.72f, 0.22f, 1f), null, 0f, 0.15f);

        Material plasticMat = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Debris_Plastic_URP.mat", urpLit);
        ConfigureURPLitMaterial(plasticMat, new Color(0.95f, 0.32f, 0.22f, 1f), null, 0.05f, 0.75f);

        Material oilMat = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Debris_OilSlick_URP.mat", urpLit);
        ConfigureURPLitMaterial(oilMat, new Color(0.11f, 0.09f, 0.15f, 1f), null, 0.65f, 0.92f);

        Texture2D barkTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureTexDir}/Bark_NormalTree.png");
        Material logMat = GetOrCreateURPMaterial($"{ArtMaterialsDir}/Debris_LogJam_URP.mat", urpLit);
        ConfigureURPLitMaterial(logMat, new Color(0.45f, 0.27f, 0.13f, 1f), barkTex, 0f, 0.12f);

        GameObject oldContainer = GameObject.Find("PooledDebris");
        if (oldContainer != null)
        {
            Object.DestroyImmediate(oldContainer);
        }

        GameObject container = new GameObject("PooledDebris");

        GameObject tplLeaves = CreateDebrisTemplate("Template_Leaves", DebrisType.Leaves, PrimitiveType.Cube, new Vector3(0.52f, 0.09f, 0.52f), Quaternion.Euler(0f, 25f, 0f), leavesMat, container.transform);
        GameObject tplPlastic = CreateDebrisTemplate("Template_PlasticTrash", DebrisType.PlasticTrash, PrimitiveType.Cube, new Vector3(0.52f, 0.34f, 0.44f), Quaternion.identity, plasticMat, container.transform);
        GameObject tplOil = CreateDebrisTemplate("Template_OilSlick", DebrisType.OilSlick, PrimitiveType.Cylinder, new Vector3(1.25f, 0.04f, 1.25f), Quaternion.identity, oilMat, container.transform);
        GameObject tplLog = CreateDebrisTemplate("Template_HeavyLogJam", DebrisType.HeavyLogJam, PrimitiveType.Cylinder, new Vector3(0.44f, 1.25f, 0.44f), Quaternion.Euler(0f, 0f, 90f), logMat, container.transform);

        pooler.InitializeDebrisPools(tplLeaves, tplPlastic, tplOil, tplLog, container.transform);
    }

    private static GameObject CreateDebrisTemplate(
        string name,
        DebrisType type,
        PrimitiveType primitive,
        Vector3 scale,
        Quaternion rot,
        Material mat,
        Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(primitive);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        go.transform.localRotation = rot;

        if (go.TryGetComponent<Renderer>(out Renderer r))
        {
            r.sharedMaterial = mat;
        }

        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        RiverDebris rd = go.AddComponent<RiverDebris>();
        rd.debrisType = type;

        go.SetActive(false);
        return go;
    }

    private static void RepositionChild(Transform parent, string childName, Vector2 anchor, Vector2 sizeDelta)
    {
        Transform t = parent.Find(childName);
        if (t != null && t.TryGetComponent<RectTransform>(out RectTransform rt))
        {
            SetRect(rt, anchor, anchor, Vector2.zero, sizeDelta);
            EditorUtility.SetDirty(rt);
        }
    }

    // =========================================================================
    // 6. DAM GATE 3-STATE ANIMATOR, SPILLWAY VFX, CINEMACHINE & SFX MUTE
    // =========================================================================

    private static void SetupDamGateAnimatorAndVfx(GameManager gm)
    {
        Directory.CreateDirectory(AnimationsFolder);

        // 1. Create 3 AnimationClips (Open, Moving, Closed) targeting SluiceGate localPosition.y
        AnimationClip openClip = CreateOrUpdateGateClip($"{AnimationsFolder}/DamGate_Open.anim", 0.72f, 0.72f, 0.25f, false);
        AnimationClip movingClip = CreateOrUpdateGateClip($"{AnimationsFolder}/DamGate_Moving.anim", 0.72f, -0.10f, 0.42f, true);
        AnimationClip closedClip = CreateOrUpdateGateClip($"{AnimationsFolder}/DamGate_Closed.anim", -0.10f, -0.10f, 0.25f, false);

        // 2. Create 3-State AnimatorController at Assets/Art/Animations/DamGate.controller
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(DamGateControllerPath);
        if (controller != null)
        {
            AssetDatabase.DeleteAsset(DamGateControllerPath);
        }
        controller = AnimatorController.CreateAnimatorControllerAtPath(DamGateControllerPath);
        controller.AddParameter("IsClosed", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState stateOpen = sm.AddState("Open");
        stateOpen.motion = openClip;
        sm.defaultState = stateOpen;

        AnimatorState stateMoving = sm.AddState("Moving");
        stateMoving.motion = movingClip;

        AnimatorState stateClosed = sm.AddState("Closed");
        stateClosed.motion = closedClip;

        // Transitions: Open <-> Moving <-> Closed
        AnimatorStateTransition openToMoving = stateOpen.AddTransition(stateMoving);
        openToMoving.hasExitTime = false;
        openToMoving.duration = 0.08f;
        openToMoving.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");

        AnimatorStateTransition closedToMoving = stateClosed.AddTransition(stateMoving);
        closedToMoving.hasExitTime = false;
        closedToMoving.duration = 0.08f;
        closedToMoving.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");

        AnimatorStateTransition movingToClosed = stateMoving.AddTransition(stateClosed);
        movingToClosed.hasExitTime = false;
        movingToClosed.duration = 0.08f;
        movingToClosed.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
        movingToClosed.AddCondition(AnimatorConditionMode.If, 0, "IsClosed");

        AnimatorStateTransition movingToOpen = stateMoving.AddTransition(stateOpen);
        movingToOpen.hasExitTime = false;
        movingToOpen.duration = 0.08f;
        movingToOpen.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
        movingToOpen.AddCondition(AnimatorConditionMode.IfNot, 0, "IsClosed");

        EditorUtility.SetDirty(controller);

        // 3. Configure DamWall with Animator, physical SluiceGate, SpillwayWaterfallVFX & DamGateController
        GameObject damWall = GameObject.Find("DamWall");
        if (damWall == null) return;

        Animator anim = GetOrAddComponent<Animator>(damWall);
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;

        // Physical sliding sluice gate child
        Transform gateTr = damWall.transform.Find("SluiceGate");
        GameObject gateObj;
        if (gateTr == null)
        {
            gateObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gateObj.name = "SluiceGate";
            gateObj.transform.SetParent(damWall.transform, false);
        }
        else
        {
            gateObj = gateTr.gameObject;
        }

        gateObj.transform.localPosition = new Vector3(0f, 0.72f, -0.45f);
        gateObj.transform.localRotation = Quaternion.identity;
        gateObj.transform.localScale = new Vector3(0.68f, 0.92f, 0.35f);

        Material steelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Steel.mat");
        if (steelMat != null && gateObj.TryGetComponent<Renderer>(out Renderer gateRend))
        {
            gateRend.sharedMaterial = steelMat;
        }

        Rigidbody gateRb = GetOrAddComponent<Rigidbody>(gateObj);
        gateRb.isKinematic = true;
        gateRb.useGravity = false;

        // Spillway waterfall / white foam burst ParticleSystem
        Transform vfxTr = damWall.transform.Find("SpillwayWaterfallVFX");
        GameObject vfxObj;
        if (vfxTr == null)
        {
            vfxObj = new GameObject("SpillwayWaterfallVFX");
            vfxObj.transform.SetParent(damWall.transform, false);
        }
        else
        {
            vfxObj = vfxTr.gameObject;
        }

        vfxObj.transform.localPosition = new Vector3(0f, -0.22f, -0.62f);
        vfxObj.transform.localRotation = Quaternion.Euler(20f, 180f, 0f);
        vfxObj.transform.localScale = Vector3.one;

        ParticleSystem ps = GetOrAddComponent<ParticleSystem>(vfxObj);
        if (ps != null)
        {
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = 0.75f;
            main.startSpeed = 3.6f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startColor = new Color(0.90f, 0.98f, 1.0f, 0.88f);
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 52f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.8f, 0.35f, 0.25f);
        }

        ParticleSystemRenderer psr = vfxObj.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            Material splashMat = AssetDatabase.LoadAssetAtPath<Material>($"{ArtMaterialsDir}/SplashParticle_URP.mat");
            if (splashMat != null) psr.sharedMaterial = splashMat;
        }

        // Cinemachine Impulse Source on DamWall for gate slam impact
        CinemachineImpulseSource damImpulse = GetOrAddComponent<CinemachineImpulseSource>(damWall);
        ConfigureImpulseSource(damImpulse, new Vector3(0.06f, -0.22f, 0.05f), 0.26f);

        DamGateController gateCtrl = GetOrAddComponent<DamGateController>(damWall);
        gateCtrl.gateAnimator = anim;
        gateCtrl.sluiceGateTransform = gateObj.transform;
        gateCtrl.sluiceGateBody = gateRb;
        gateCtrl.spillwayWaterfallVfx = ps;
        gateCtrl.impulseSource = damImpulse;
        gateCtrl.openLocalY = 0.72f;
        gateCtrl.closedLocalY = -0.10f;
        EditorUtility.SetDirty(gateCtrl);

        if (gm != null)
        {
            gm.damGateController = gateCtrl;
            EditorUtility.SetDirty(gm);
        }
    }

    private static AnimationClip CreateOrUpdateGateClip(string path, float startY, float endY, float duration, bool loop)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        else
        {
            clip.ClearCurves();
        }

        AnimationCurve curve = AnimationCurve.EaseInOut(0f, startY, duration, endY);
        clip.SetCurve("SluiceGate", typeof(Transform), "localPosition.y", curve);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void SetupCinemachineImpulseRig(GameManager gm)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            CinemachineBrain brain = GetOrAddComponent<CinemachineBrain>(cam.gameObject);
            EditorUtility.SetDirty(brain);

            GameObject cmCamObj = GameObject.Find("CanalCinemachineCam");
            if (cmCamObj == null)
            {
                cmCamObj = new GameObject("CanalCinemachineCam");
            }
            cmCamObj.transform.position = cam.transform.position;
            cmCamObj.transform.rotation = cam.transform.rotation;

            CinemachineCamera cmCam = GetOrAddComponent<CinemachineCamera>(cmCamObj);
            cmCam.Lens.FieldOfView = cam.fieldOfView;
            cmCam.Priority.Value = 10;

            CinemachineImpulseListener listener = GetOrAddComponent<CinemachineImpulseListener>(cmCamObj);
            listener.Gain = 1.0f;

            MenuCameraDrift drift = GetOrAddComponent<MenuCameraDrift>(cmCamObj);
            drift.focusTarget = new Vector3(-0.35f, 1.35f, 2.5f);
            drift.CaptureGameplayPose();

            EditorUtility.SetDirty(cmCam);
            EditorUtility.SetDirty(listener);
            EditorUtility.SetDirty(drift);
        }

        if (gm != null)
        {
            CinemachineImpulseSource gmImpulse = GetOrAddComponent<CinemachineImpulseSource>(gm.gameObject);
            ConfigureImpulseSource(gmImpulse, new Vector3(0.08f, -0.18f, 0.05f), 0.22f);
            gm.impulseSource = gmImpulse;
            EditorUtility.SetDirty(gmImpulse);
            EditorUtility.SetDirty(gm);
        }
    }

    private static void ConfigureImpulseSource(CinemachineImpulseSource source, Vector3 velocity, float duration)
    {
        if (source == null) return;
        source.DefaultVelocity = velocity;
        source.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
        source.ImpulseDefinition.ImpulseDuration = duration;
        source.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        EditorUtility.SetDirty(source);
    }

    private static void BuildOrUpdateSfxMuteToggle(UIManager ui, Font font)
    {
        if (ui.settingsPanel == null) return;
        Transform panel = ui.settingsPanel.transform;

        Transform existing = panel.Find("SfxMuteToggle");
        if (existing != null)
        {
            ui.sfxMuteToggle = existing.GetComponent<Toggle>();
            return;
        }

        GameObject toggleObj = new GameObject("SfxMuteToggle");
        toggleObj.transform.SetParent(panel, false);
        RectTransform rt = toggleObj.AddComponent<RectTransform>();
        SetRect(rt, new Vector2(0.5f, 0.29f), new Vector2(0.5f, 0.29f), Vector2.zero, new Vector2(460, 64));

        Toggle toggle = toggleObj.AddComponent<Toggle>();
        toggle.isOn = false;

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(toggleObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.25f, 0.30f, 0.38f, 1f);
        SetRect(bgImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(56f, 56f));

        GameObject checkObj = new GameObject("Checkmark");
        checkObj.transform.SetParent(bgObj.transform, false);
        Image checkImg = checkObj.AddComponent<Image>();
        checkImg.color = new Color(0.95f, 0.35f, 0.30f, 1f);
        SetRect(checkImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f));

        Text lbl = CreateText(toggleObj.transform, "Label", "Mute SFX", font, 32, Color.white);
        lbl.alignment = TextAnchor.MiddleLeft;
        SetRect(lbl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(260f, 0f), new Vector2(360f, 60f));

        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;
        ui.sfxMuteToggle = toggle;
    }

    // =========================================================================
    // 7. COZY KENNEY UI PACK MAKEOVER & DAILY CHALLENGE BADGES
    // =========================================================================

    private static void ApplyCozyKenneyUIMakeover(Canvas canvas, UIManager ui, Font font)
    {
        Vector4 btnBorder = new Vector4(24, 28, 24, 28);
        Vector4 pillBorder = new Vector4(24, 24, 24, 24);
        Vector4 sliderBorder = new Vector4(12, 12, 12, 12);

        Sprite sprBlue = LoadOrConfigureSlicedSprite(KenneyBlueBtnPath, btnBorder);
        Sprite sprGreen = LoadOrConfigureSlicedSprite(KenneyGreenBtnPath, btnBorder);
        Sprite sprYellow = LoadOrConfigureSlicedSprite(KenneyYellowBtnPath, btnBorder);
        Sprite sprRed = LoadOrConfigureSlicedSprite(KenneyRedBtnPath, btnBorder);
        Sprite sprSquareBlue = LoadOrConfigureSlicedSprite(KenneySquareBlueBtnPath, btnBorder);
        Sprite sprGreyFlat = LoadOrConfigureSlicedSprite(KenneyPillSpritePath, pillBorder);
        Sprite sprGreyDepth = LoadOrConfigureSlicedSprite(KenneyGreyDepthPath, btnBorder);
        Sprite sprBorder = LoadOrConfigureSlicedSprite(KenneyBorderSpritePath, pillBorder);
        Sprite sprSliderBg = LoadOrConfigureSlicedSprite(KenneySliderBgPath, sliderBorder);
        Sprite sprSliderFill = LoadOrConfigureSlicedSprite(KenneySliderFillPath, sliderBorder);

        // 0. Live 3D Splash / Intro Screen Overhaul (Transparent background + Stylized Title Card + 2s Kenney Loading Bar)
        if (ui.splashPanel != null)
        {
            StylePanelBackdrop(ui.splashPanel, new Color(0f, 0f, 0f, 0f));
            if (ui.splashPanel.TryGetComponent<Image>(out Image spBg)) spBg.raycastTarget = false;

            // Remove legacy plain SplashTxt if present directly on root
            Transform oldSplashTxt = ui.splashPanel.transform.Find("SplashTxt");
            if (oldSplashTxt != null) Object.DestroyImmediate(oldSplashTxt.gameObject);

            // Stylized Title Card with subtle Kenney banner
            Transform titleCardTr = ui.splashPanel.transform.Find("SplashTitleCard");
            GameObject titleCardObj = titleCardTr != null ? titleCardTr.gameObject : new GameObject("SplashTitleCard");
            if (titleCardTr == null) titleCardObj.transform.SetParent(ui.splashPanel.transform, false);
            Image cardBannerImg = GetOrAddComponent<Image>(titleCardObj);
            SetRect(cardBannerImg.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(780, 210));
            ApplySlicedSprite(cardBannerImg, sprGreyDepth ?? sprGreyFlat, new Color(0.06f, 0.13f, 0.24f, 0.82f));
            cardBannerImg.raycastTarget = false;
            ui.splashTitleCard = cardBannerImg.rectTransform;

            Transform splashLogoTr = titleCardObj.transform.Find("SplashLogoText");
            Text splashLogo = splashLogoTr != null
                ? splashLogoTr.GetComponent<Text>()
                : CreateText(titleCardObj.transform, "SplashLogoText", "CANAL KEEPER", font, 72, Color.white);
            splashLogo.text = "CANAL KEEPER";
            splashLogo.font = font;
            splashLogo.fontSize = 72;
            splashLogo.fontStyle = FontStyle.Bold;
            splashLogo.alignment = TextAnchor.MiddleCenter;
            splashLogo.raycastTarget = false;
            SetRect(splashLogo.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(740, 120));
            ApplyStylizedGoldTitleEffects(splashLogo.gameObject);

            Transform splashSubTr = titleCardObj.transform.Find("SplashSubtitle");
            Text splashSub = splashSubTr != null
                ? splashSubTr.GetComponent<Text>()
                : CreateText(titleCardObj.transform, "SplashSubtitle", "RIVERSIDE HYDRO TYCOON", font, 24, new Color(0.78f, 0.94f, 1f));
            splashSub.text = "RIVERSIDE HYDRO TYCOON";
            splashSub.font = font;
            splashSub.fontSize = 24;
            splashSub.fontStyle = FontStyle.Bold;
            splashSub.raycastTarget = false;
            SetRect(splashSub.rectTransform, new Vector2(0.5f, 0.20f), new Vector2(0.5f, 0.20f), Vector2.zero, new Vector2(680, 44));
            ApplyTextOutlineAndShadow(splashSub.gameObject, new Color(0.03f, 0.08f, 0.16f, 0.9f), new Color(0f, 0f, 0f, 0.7f));

            // Sleek 2-second Animated Kenney Loading Bar right below the title card
            Transform loadBarTr = ui.splashPanel.transform.Find("SplashLoadingBar");
            if (loadBarTr != null) Object.DestroyImmediate(loadBarTr.gameObject);

            GameObject loadBarObj = new GameObject("SplashLoadingBar");
            loadBarObj.transform.SetParent(ui.splashPanel.transform, false);
            Image trackImg = loadBarObj.AddComponent<Image>();
            SetRect(trackImg.rectTransform, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(620, 44));
            ApplySlicedSprite(trackImg, sprSliderBg ?? sprGreyFlat, new Color(0.08f, 0.14f, 0.22f, 0.90f));
            trackImg.raycastTarget = false;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(loadBarObj.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            StretchFull(fillAreaRt);
            fillAreaRt.offsetMin = new Vector2(6f, 6f);
            fillAreaRt.offsetMax = new Vector2(-6f, -6f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            Image fillImg = fillObj.AddComponent<Image>();
            StretchFull(fillImg.rectTransform);
            ApplySlicedSprite(fillImg, sprSliderFill ?? sprGreen, new Color(0.28f, 0.88f, 0.96f, 1f));
            fillImg.raycastTarget = false;

            Slider loadSlider = loadBarObj.AddComponent<Slider>();
            loadSlider.interactable = false;
            loadSlider.minValue = 0f;
            loadSlider.maxValue = 1f;
            loadSlider.value = 0f;
            loadSlider.fillRect = fillImg.rectTransform;
            ui.splashLoadingSlider = loadSlider;

            Transform loadLblTr = ui.splashPanel.transform.Find("SplashLoadingLabel");
            Text loadLbl = loadLblTr != null
                ? loadLblTr.GetComponent<Text>()
                : CreateText(ui.splashPanel.transform, "SplashLoadingLabel", "Loading Riverside Village...", font, 24, Color.white);
            loadLbl.font = font;
            loadLbl.fontSize = 24;
            loadLbl.fontStyle = FontStyle.Bold;
            loadLbl.raycastTarget = false;
            SetRect(loadLbl.rectTransform, new Vector2(0.5f, 0.395f), new Vector2(0.5f, 0.395f), Vector2.zero, new Vector2(640, 42));
            ApplyTextOutlineAndShadow(loadLbl.gameObject, new Color(0.03f, 0.08f, 0.16f, 0.92f), new Color(0f, 0f, 0f, 0.75f));
            ui.splashLoadingLabel = loadLbl;
        }

        // 1. Premium Published-Style Main Menu Redesign (Preserving MainMenu_BG behind it!)
        if (ui.mainMenuPanel != null)
        {
            RedesignPremiumMainMenu(ui, font, sprBlue, sprGreen, sprYellow, sprRed, sprGreyFlat, sprGreyDepth, sprBorder);
        }

        // 2. Gameplay HUD Top Overhaul (NO dark full-width backdrop! Wooden Level Banner, Cash Card, WQ Card, Pause)
        if (ui.gameplayHudPanel != null)
        {
            RedesignPremiumGameplayTopHud(ui, font, sprBlue, sprGreen, sprYellow, sprSquareBlue, sprGreyFlat, sprBorder, sprSliderBg, sprSliderFill);
        }

        // 3. Level Select Panel Premium Redesign (3 Themed Groups + Top-Right Coin Pill + Ribbon Header)
        if (ui.levelSelectPanel != null)
        {
            RedesignPremiumLevelSelect(ui, font, sprBlue, sprGreen, sprYellow, sprRed, sprGreyFlat, sprGreyDepth, sprBorder);
        }

        // 4. Shop / Upgrades Panel Makeover
        if (ui.shopPanel != null)
        {
            StylePanelBackdrop(ui.shopPanel, new Color(0.07f, 0.11f, 0.19f, 0.94f));
            StyleChildText(ui.shopPanel.transform, "ShopHeader", 48, new Color(1f, 0.90f, 0.45f), true);
            StyleChildText(ui.shopPanel.transform, "ShopCoins", 36, new Color(1f, 0.88f, 0.30f), true);
            for (int i = 0; i < 4; i++)
            {
                Transform card = ui.shopPanel.transform.Find($"UpgradeCard_{i}");
                if (card != null)
                {
                    if (card.TryGetComponent<Image>(out Image cImg))
                        ApplySlicedSprite(cImg, sprGreyDepth ?? sprGreyFlat, new Color(0.14f, 0.21f, 0.32f, 0.96f));
                    StyleChildText(card, "Info", 24, Color.white, true);
                    StyleButtonKenney(card, "BuyBtn", sprGreen, Color.white, 24);
                }
            }
            StyleButtonKenney(ui.shopPanel.transform, "ShopBackBtn", sprRed, Color.white, 32);
        }

        // 5. Pause Panel Makeover
        if (ui.pausePanel != null)
        {
            StylePanelBackdrop(ui.pausePanel, new Color(0.03f, 0.06f, 0.12f, 0.84f));
            StyleChildText(ui.pausePanel.transform, "PauseTitle", 52, Color.white, true);
            StyleButtonKenney(ui.pausePanel.transform, "ResumeBtn", sprGreen, Color.white, 34);
            StyleButtonKenney(ui.pausePanel.transform, "PauseRetryBtn", sprYellow, Color.white, 32);
            StyleButtonKenney(ui.pausePanel.transform, "PauseCreditsBtn", sprBlue, Color.white, 32);
            StyleButtonKenney(ui.pausePanel.transform, "PauseMenuBtn", sprRed, Color.white, 32);
        }

        // 6. Settings Panel Makeover
        if (ui.settingsPanel != null)
        {
            StylePanelBackdrop(ui.settingsPanel, new Color(0.06f, 0.10f, 0.18f, 0.94f));
            StyleChildText(ui.settingsPanel.transform, "SetHeader", 48, new Color(0.75f, 0.95f, 1f), true);
            StyleChildText(ui.settingsPanel.transform, "MasterLbl", 32, Color.white, true);
            StyleChildText(ui.settingsPanel.transform, "SfxLbl", 32, Color.white, true);
            StyleButtonKenney(ui.settingsPanel.transform, "SetBackBtn", sprGreen, Color.white, 32);
        }

        // 7. Credits Panel Makeover
        if (ui.creditsPanel != null)
        {
            StyleButtonKenney(ui.creditsPanel.transform, "CreditsBackBtn", sprGreen, Color.white, 34);
        }

        // 8. Victory / GameOver (EndRunPanel) Premium Overhaul & Mock Ad Panel Makeover
        if (ui.endRunPanel != null)
        {
            RedesignPremiumEndRunPanel(ui, font, sprBlue, sprGreen, sprYellow, sprGreyFlat, sprGreyDepth, sprBorder);
        }

        if (ui.mockAdPanel != null)
        {
            StyleButtonKenney(ui.mockAdPanel.transform, "CloseAdBtn", sprGreen, Color.white, 32);
        }

        // 9. Attach smooth hover/press UIButtonFeedback to every Button in the Canvas
        foreach (Button btn in canvas.GetComponentsInChildren<Button>(true))
        {
            if (btn.GetComponent<UIButtonFeedback>() == null)
            {
                btn.gameObject.AddComponent<UIButtonFeedback>();
            }
            EditorUtility.SetDirty(btn.gameObject);
        }

        // 10. Enforce Exclusive Panel Visibility in Edit Mode (Zero ghost overlapping text!)
        if (ui.splashPanel != null) ui.splashPanel.SetActive(false);
        if (ui.mainMenuPanel != null) ui.mainMenuPanel.SetActive(true);
        if (ui.levelSelectPanel != null) ui.levelSelectPanel.SetActive(false);
        if (ui.gameplayHudPanel != null) ui.gameplayHudPanel.SetActive(false);
        if (ui.pausePanel != null) ui.pausePanel.SetActive(false);
        if (ui.endRunPanel != null) ui.endRunPanel.SetActive(false);
        if (ui.shopPanel != null) ui.shopPanel.SetActive(false);
        if (ui.settingsPanel != null) ui.settingsPanel.SetActive(false);
        if (ui.creditsPanel != null) ui.creditsPanel.SetActive(false);
        if (ui.mockAdPanel != null) ui.mockAdPanel.SetActive(false);
        if (ui.offlineBannerPanel != null) ui.offlineBannerPanel.SetActive(false);
    }

    private static Text CreateOrUpdateDailyBadge(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Sprite sprite,
        Font font,
        int fontSize)
    {
        Transform existing = parent.Find(name);
        GameObject badgeObj = existing != null ? existing.gameObject : new GameObject(name);
        if (existing == null) badgeObj.transform.SetParent(parent, false);

        Image img = GetOrAddComponent<Image>(badgeObj);
        SetRect(img.rectTransform, anchorMin, anchorMax, anchoredPos, sizeDelta);
        ApplySlicedSprite(img, sprite, new Color(0.08f, 0.14f, 0.24f, 0.86f));
        img.raycastTarget = false;

        Transform txtTr = badgeObj.transform.Find("DailyText");
        Text txt;
        if (txtTr == null)
        {
            txt = CreateText(badgeObj.transform, "DailyText", "Checking Daily Challenge...", font, fontSize, new Color(1f, 0.92f, 0.45f));
        }
        else
        {
            txt = GetOrAddComponent<Text>(txtTr.gameObject);
        }

        txt.font = font;
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 14;
        txt.resizeTextMaxSize = fontSize;
        txt.raycastTarget = false;
        StretchFull(txt.rectTransform);
        txt.rectTransform.offsetMin = new Vector2(14f, 4f);
        txt.rectTransform.offsetMax = new Vector2(-14f, -4f);
        ApplyTextOutlineAndShadow(txt.gameObject, new Color(0f, 0f, 0f, 0.80f), new Color(0f, 0f, 0f, 0.65f));
        EditorUtility.SetDirty(txt);
        return txt;
    }

    private static void StylePanelBackdrop(GameObject panel, Color color)
    {
        if (panel != null && panel.TryGetComponent<Image>(out Image img))
        {
            img.color = color;
            EditorUtility.SetDirty(img);
        }
    }

    private static void ApplySlicedSprite(Image img, Sprite sprite, Color tint)
    {
        if (img == null) return;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }
        img.color = tint;
        EditorUtility.SetDirty(img);
    }

    private static void StyleButtonKenney(Transform parent, string childName, Sprite sprite, Color tint, int fontSize)
    {
        Transform t = parent.Find(childName);
        if (t == null) return;
        if (t.TryGetComponent<Image>(out Image img))
        {
            ApplySlicedSprite(img, sprite, tint);
        }
        if (t.TryGetComponent<Button>(out Button btn))
        {
            StyleButtonLabel(btn, fontSize);
            if (btn.GetComponent<UIButtonFeedback>() == null)
                btn.gameObject.AddComponent<UIButtonFeedback>();
            EditorUtility.SetDirty(btn);
        }
    }

    private static void StyleButtonLabel(Button btn, int fontSize)
    {
        if (btn == null) return;
        Text txt = btn.GetComponentInChildren<Text>(true);
        if (txt != null)
        {
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 15;
            txt.resizeTextMaxSize = fontSize;
            ApplyTextOutlineAndShadow(txt.gameObject, new Color(0f, 0f, 0f, 0.80f), new Color(0f, 0f, 0f, 0.65f));
            EditorUtility.SetDirty(txt);
        }
    }

    private static void StyleChildText(Transform parent, string childName, int fontSize, Color color, bool bold)
    {
        Transform t = parent.Find(childName);
        if (t == null || !t.TryGetComponent<Text>(out Text txt)) return;
        txt.fontSize = fontSize;
        txt.color = color;
        txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        ApplyTextOutlineAndShadow(txt.gameObject, new Color(0f, 0f, 0f, 0.80f), new Color(0f, 0f, 0f, 0.65f));
        EditorUtility.SetDirty(txt);
    }

    private static void SetChildRect(Transform parent, string childName, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        Transform t = parent.Find(childName);
        if (t != null && t.TryGetComponent<RectTransform>(out RectTransform rt))
        {
            SetRect(rt, anchorMin, anchorMax, anchoredPos, sizeDelta);
            EditorUtility.SetDirty(rt);
        }
    }

    private static void ApplyStylizedGoldTitleEffects(GameObject go)
    {
        UITextGradient grad = GetOrAddComponent<UITextGradient>(go);
        grad.topColor = new Color32(255, 253, 240, 255);
        grad.bottomColor = new Color32(255, 198, 56, 255);

        Outline outline = GetOrAddComponent<Outline>(go);
        outline.effectColor = new Color(0.04f, 0.10f, 0.24f, 0.96f);
        outline.effectDistance = new Vector2(3f, -3f);

        Shadow shadow = GetOrAddComponent<Shadow>(go);
        shadow.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.78f);
        shadow.effectDistance = new Vector2(0f, -6f);

        EditorUtility.SetDirty(go);
    }

    private static void RedesignPremiumMainMenu(
        UIManager ui,
        Font font,
        Sprite sprBlue,
        Sprite sprGreen,
        Sprite sprYellow,
        Sprite sprRed,
        Sprite sprGreyFlat,
        Sprite sprGreyDepth,
        Sprite sprBorder)
    {
        Transform mm = ui.mainMenuPanel.transform;
        StylePanelBackdrop(ui.mainMenuPanel, new Color(0f, 0f, 0f, 0f));
        if (ui.mainMenuPanel.TryGetComponent<Image>(out Image mmBg)) mmBg.raycastTarget = false;

        Sprite sprStar = LoadOrConfigureSlicedSprite(KenneyStarPath, Vector4.zero);
        Sprite sprCoin = LoadOrConfigureSlicedSprite(KenneyCoinRoundPath, Vector4.zero);
        Sprite sprDrop = LoadOrConfigureSlicedSprite(KenneyBlueRoundPath, Vector4.zero);
        Sprite sprPlayIcon = LoadOrConfigureSlicedSprite(KenneyPlayIconPath, Vector4.zero);
        Sprite sprGreyGloss = LoadOrConfigureSlicedSprite(KenneyGreyGlossPath, new Vector4(24, 28, 24, 28));

        // Preserve single canonical interactive buttons and destroy any stray duplicate blue bars!
        Transform playTr = FindChildRecursive(mm, "PlayBtn");
        Transform shopTr = FindChildRecursive(mm, "ShopBtn");
        Transform dailyTr = FindChildRecursive(mm, "DailyBtn");
        Transform setTr = FindChildRecursive(mm, "SettingsBtn");
        Transform credTr = FindChildRecursive(mm, "CreditsBtn");

        // Remove any duplicate sibling CreditsBtn/PlayBtn/etc. that could sit behind PlayBtn
        foreach (Transform child in mm.GetComponentsInChildren<Transform>(true))
        {
            if (child == null || child == mm) continue;
            if (child.name == "CreditsBtn" && child != credTr) Object.DestroyImmediate(child.gameObject);
            else if (child.name == "PlayBtn" && child != playTr) Object.DestroyImmediate(child.gameObject);
            else if (child.name == "ShopBtn" && child != shopTr) Object.DestroyImmediate(child.gameObject);
            else if (child.name == "SettingsBtn" && child != setTr) Object.DestroyImmediate(child.gameObject);
            else if (child.name == "DailyBtn" && child != dailyTr) Object.DestroyImmediate(child.gameObject);
        }

        if (playTr != null) playTr.SetParent(mm, false);
        if (shopTr != null) shopTr.SetParent(mm, false);
        if (dailyTr != null) dailyTr.SetParent(mm, false);
        if (setTr != null) setTr.SetParent(mm, false);
        if (credTr != null) credTr.SetParent(mm, false);

        // Clean up legacy layout containers we are replacing
        string[] legacyNames = { "MainMenuCard", "MenuTitleBanner", "LevelsBtn", "TitleLogoGroup", "MenuButtonStack", "FooterCredit", "Title" };
        foreach (string leg in legacyNames)
        {
            Transform old = mm.Find(leg);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        // Preserve or create MainMenu_BG at sibling index 0 behind all UI
        Transform bgTr = mm.Find("MainMenu_BG");
        if (bgTr == null && File.Exists(MainMenuBgAssetPath))
        {
            Sprite bgSprite = LoadOrConfigureSlicedSprite(MainMenuBgAssetPath, Vector4.zero);
            if (bgSprite != null)
            {
                GameObject bgObj = new GameObject("MainMenu_BG");
                bgObj.transform.SetParent(mm, false);
                Image bgImg = bgObj.AddComponent<Image>();
                bgImg.sprite = bgSprite;
                bgImg.color = Color.white;
                bgImg.preserveAspect = false;
                bgImg.raycastTarget = false;
                StretchFull(bgImg.rectTransform);
                bgTr = bgObj.transform;
            }
        }
        if (bgTr != null)
        {
            bgTr.SetAsFirstSibling();
            if (bgTr.TryGetComponent<Image>(out Image existingBgImg))
            {
                existingBgImg.raycastTarget = false;
            }
        }

        // 1. TOP HUD BAR (Top-Left Daily Bonus & Top-Right Coins Pill with >=24px top margin so neither clips)
        Transform menuCoinsTr = FindChildRecursive(mm, "MenuCoins");
        if (menuCoinsTr == null && ui.menuCoinsText != null) menuCoinsTr = ui.menuCoinsText.transform;
        if (menuCoinsTr != null) menuCoinsTr.SetParent(mm, false);

        Transform coinsPillTr = mm.Find("MenuCoinsPill");
        if (coinsPillTr != null) Object.DestroyImmediate(coinsPillTr.gameObject);

        GameObject coinsPillObj = new GameObject("MenuCoinsPill");
        coinsPillObj.transform.SetParent(mm, false);
        Image pillBg = coinsPillObj.AddComponent<Image>();
        RectTransform pillRt = pillBg.rectTransform;
        pillRt.anchorMin = new Vector2(1f, 1f);
        pillRt.anchorMax = new Vector2(1f, 1f);
        pillRt.pivot = new Vector2(1f, 1f);
        pillRt.anchoredPosition = new Vector2(-28f, -28f);
        pillRt.sizeDelta = new Vector2(360f, 70f);
        ApplySlicedSprite(pillBg, sprGreyFlat, new Color(0.05f, 0.09f, 0.16f, 0.86f));
        pillBg.raycastTarget = false;

        // Subtle gold/yellow border around Coin Pill
        GameObject pillBorderObj = new GameObject("GoldBorder");
        pillBorderObj.transform.SetParent(coinsPillObj.transform, false);
        Image borderImg = pillBorderObj.AddComponent<Image>();
        StretchFull(borderImg.rectTransform);
        ApplySlicedSprite(borderImg, sprBorder ?? sprGreyFlat, new Color(1.0f, 0.82f, 0.22f, 0.95f));
        borderImg.raycastTarget = false;

        // Spinning Gold Coin Icon on left of pill
        GameObject coinIconObj = new GameObject("SpinningCoinIcon");
        coinIconObj.transform.SetParent(coinsPillObj.transform, false);
        Image coinImg = coinIconObj.AddComponent<Image>();
        SetRect(coinImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(52f, 52f));
        if (sprCoin != null) coinImg.sprite = sprCoin;
        coinImg.color = new Color(1.0f, 0.86f, 0.22f, 1f);
        coinImg.raycastTarget = false;
        UIMenuPolishAnimator coinAnim = coinIconObj.AddComponent<UIMenuPolishAnimator>();
        coinAnim.motionType = UIPolishMotionType.SpinCoin;
        coinAnim.speed = 1.6f;

        if (sprStar != null)
        {
            GameObject coinStar = new GameObject("CoinStar");
            coinStar.transform.SetParent(coinIconObj.transform, false);
            Image csImg = coinStar.AddComponent<Image>();
            SetRect(csImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
            csImg.sprite = sprStar;
            csImg.color = new Color(1f, 0.98f, 0.82f, 1f);
            csImg.raycastTarget = false;
        }

        // Bind existing MenuCoins text inside the Top-Right Coin Pill
        if (menuCoinsTr != null)
        {
            menuCoinsTr.SetParent(coinsPillObj.transform, false);
            if (menuCoinsTr.TryGetComponent<Text>(out Text coinsTxt))
            {
                coinsTxt.font = font;
                coinsTxt.fontSize = 31;
                coinsTxt.fontStyle = FontStyle.Bold;
                coinsTxt.color = new Color(1.0f, 0.88f, 0.28f, 1f);
                coinsTxt.alignment = TextAnchor.MiddleLeft;
                coinsTxt.resizeTextForBestFit = true;
                coinsTxt.resizeTextMinSize = 20;
                coinsTxt.resizeTextMaxSize = 32;
                coinsTxt.raycastTarget = false;
                RectTransform cRt = coinsTxt.rectTransform;
                cRt.anchorMin = new Vector2(0f, 0f);
                cRt.anchorMax = new Vector2(1f, 1f);
                cRt.offsetMin = new Vector2(82f, 6f);
                cRt.offsetMax = new Vector2(-18f, -6f);
                ApplyTextOutlineAndShadow(coinsTxt.gameObject, new Color(0.04f, 0.08f, 0.16f, 0.95f), new Color(0f, 0f, 0f, 0.75f));
                ui.menuCoinsText = coinsTxt;
            }
        }

        // Top-Left Compact Daily Challenge Badge (top-pivot with 28px top padding — never clips!)
        ui.menuDailyChallengeText = CreateOrUpdateDailyBadge(
            mm,
            "MenuDailyBadge",
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(28f, -28f), new Vector2(420f, 62f),
            sprBorder ?? sprGreyFlat,
            font, 20);
        Transform dailyBadgeTr = mm.Find("MenuDailyBadge");
        if (dailyBadgeTr != null && dailyBadgeTr.TryGetComponent<RectTransform>(out RectTransform dbRt))
        {
            dbRt.pivot = new Vector2(0f, 1f);
            dbRt.anchoredPosition = new Vector2(28f, -28f);
        }

        // 2. LOWERED & ENLARGED 3D TRANSPARENT TITLE LOGO (1060x380, Preserve Aspect ON) + CLEAN SKY GAP ABOVE RED RIBBON
        GameObject titleGroup = new GameObject("TitleLogoGroup");
        titleGroup.transform.SetParent(mm, false);
        RectTransform tgRt = titleGroup.AddComponent<RectTransform>();
        tgRt.anchorMin = new Vector2(0.5f, 1f);
        tgRt.anchorMax = new Vector2(0.5f, 1f);
        tgRt.pivot = new Vector2(0.5f, 1f);
        tgRt.anchoredPosition = new Vector2(0f, -134f);
        tgRt.sizeDelta = new Vector2(1080f, 560f);

        Sprite logoSprite = File.Exists(MainMenuLogoAssetPath)
            ? LoadOrConfigureSlicedSprite(MainMenuLogoAssetPath, Vector4.zero)
            : null;

        GameObject logoObj = new GameObject("CanalKeeperLogo");
        logoObj.transform.SetParent(titleGroup.transform, false);
        Image logoImg = logoObj.AddComponent<Image>();
        RectTransform logoRt = logoImg.rectTransform;
        logoRt.anchorMin = new Vector2(0.5f, 1f);
        logoRt.anchorMax = new Vector2(0.5f, 1f);
        logoRt.pivot = new Vector2(0.5f, 1f);
        logoRt.anchoredPosition = new Vector2(0f, -8f);
        logoRt.sizeDelta = new Vector2(1060f, 380f);
        if (logoSprite != null) logoImg.sprite = logoSprite;
        logoImg.preserveAspect = true;
        logoImg.color = Color.white;
        logoImg.raycastTarget = false;

        // Premium Red Star-Studded Ribbon Banner lowered ~40px for clean sky breathing room
        var customBtns = LoadCustomButtonSprites();
        Sprite sprRedRibbon = GetCustomBtn(customBtns, "CanalKeeper_Buttons_0");
        Sprite sprPlayCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_10");
        Sprite sprShopCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_16");
        Sprite sprDailyCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_17");
        Sprite sprSettingsCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_24");
        Sprite sprCreditsCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_25");

        GameObject ribbonObj = new GameObject("TitleRibbon");
        ribbonObj.transform.SetParent(titleGroup.transform, false);
        Image ribbonImg = ribbonObj.AddComponent<Image>();
        RectTransform ribRt = ribbonImg.rectTransform;
        ribRt.anchorMin = new Vector2(0.5f, 1f);
        ribRt.anchorMax = new Vector2(0.5f, 1f);
        ribRt.pivot = new Vector2(0.5f, 1f);
        ribRt.anchoredPosition = new Vector2(0f, -388f);
        ribRt.sizeDelta = new Vector2(710f, 152f);
        if (sprRedRibbon != null)
        {
            ribbonImg.sprite = sprRedRibbon;
            ribbonImg.type = Image.Type.Simple;
            ribbonImg.preserveAspect = true;
            ribbonImg.color = Color.white;
        }
        else
        {
            ApplySlicedSprite(ribbonImg, sprRed ?? sprYellow, new Color(0.96f, 0.34f, 0.24f, 1f));
        }
        ribbonImg.raycastTarget = false;

        // Dead-center vertically inside the wide red band, cream-to-soft-gold gradient, tight burgundy outline
        Text subTxt = CreateText(ribbonObj.transform, "SubtitleText", "WATER POWER TYCOON", font, 31, Color.white);
        subTxt.fontStyle = FontStyle.Bold;
        subTxt.alignment = TextAnchor.MiddleCenter;
        subTxt.resizeTextForBestFit = true;
        subTxt.resizeTextMinSize = 22;
        subTxt.resizeTextMaxSize = 34;
        subTxt.raycastTarget = false;
        SetRect(subTxt.rectTransform, new Vector2(0.5f, 0.51f), new Vector2(0.5f, 0.51f), Vector2.zero, new Vector2(410f, 52f));

        UITextGradient subGrad = GetOrAddComponent<UITextGradient>(subTxt.gameObject);
        subGrad.topColor = new Color32(255, 248, 220, 255);    // #FFF8DC warm cream
        subGrad.bottomColor = new Color32(255, 209, 102, 255); // #FFD166 soft gold

        Outline subOut = GetOrAddComponent<Outline>(subTxt.gameObject);
        subOut.effectColor = new Color(0.22f, 0.04f, 0.04f, 0.96f);
        subOut.effectDistance = new Vector2(1.4f, -1.4f);

        Shadow subSh = subTxt.gameObject.AddComponent<Shadow>();
        subSh.effectColor = new Color(0.08f, 0.02f, 0.02f, 0.60f);
        subSh.effectDistance = new Vector2(0f, -2.5f);

        // 3. CLEAN LAYOUTGROUP BUTTON STACK USING CUSTOM CanalKeeper_Buttons.png SPRITES
        GameObject stackObj = new GameObject("MenuButtonStack");
        stackObj.transform.SetParent(mm, false);
        RectTransform stackRt = stackObj.AddComponent<RectTransform>();
        stackRt.anchorMin = new Vector2(0.5f, 0f);
        stackRt.anchorMax = new Vector2(0.5f, 0f);
        stackRt.pivot = new Vector2(0.5f, 0f);
        stackRt.anchoredPosition = new Vector2(0f, 76f);
        stackRt.sizeDelta = new Vector2(680f, 348f);

        VerticalLayoutGroup vlg = stackObj.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Row 1: Chunky Green "PLAY / LEVEL SELECT" Custom Sprite Button
        if (playTr != null)
        {
            playTr.SetParent(stackObj.transform, false);
            playTr.GetComponent<RectTransform>().sizeDelta = new Vector2(600f, 128f);
            LayoutElement playLe = GetOrAddComponent<LayoutElement>(playTr.gameObject);
            playLe.preferredHeight = 128f;
            if (sprPlayCustom != null)
            {
                ApplyCustomButtonSprite(playTr, sprPlayCustom, true);
            }
            else
            {
                StyleButtonKenney(stackObj.transform, "PlayBtn", sprGreen, Color.white, 36);
            }
            if (playTr.TryGetComponent<Button>(out Button playBtn))
            {
                playBtn.onClick.RemoveAllListeners();
                playBtn.onClick.AddListener(ui.OnClickOpenLevelSelect);
            }
            UIMenuPolishAnimator bounce = GetOrAddComponent<UIMenuPolishAnimator>(playTr.gameObject);
            bounce.motionType = UIPolishMotionType.GentleBounce;
            bounce.speed = 2.2f;
            bounce.amplitude = 0.05f;
        }

        // Row 2: UPGRADE SHOP (Orange) | DAILY REWARDS (Red)
        GameObject row2 = CreateButtonRow(stackObj.transform, "ButtonRow_2", 100f, 16f);
        if (shopTr != null)
        {
            shopTr.SetParent(row2.transform, false);
            if (sprShopCustom != null) ApplyCustomButtonSprite(shopTr, sprShopCustom, true);
            else StyleButtonKenney(row2.transform, "ShopBtn", sprYellow, new Color(1.0f, 0.72f, 0.20f, 1f), 25);
        }

        Button dailyBtn = dailyTr != null
            ? dailyTr.GetComponent<Button>()
            : CreateButton(row2.transform, "DailyBtn", "★ DAILY", font, 25, Color.white, Color.white);
        dailyBtn.transform.SetParent(row2.transform, false);
        dailyBtn.onClick.RemoveAllListeners();
        dailyBtn.onClick.AddListener(ui.OnClickDailyChallenge);
        if (sprDailyCustom != null) ApplyCustomButtonSprite(dailyBtn.transform, sprDailyCustom, true);
        else StyleButtonKenney(row2.transform, "DailyBtn", sprRed, new Color(1.0f, 0.44f, 0.34f, 1f), 25);

        // Row 3: SETTINGS (Blue) | CREDITS (Purple)
        GameObject row3 = CreateButtonRow(stackObj.transform, "ButtonRow_3", 100f, 16f);
        if (setTr != null)
        {
            setTr.SetParent(row3.transform, false);
            if (sprSettingsCustom != null) ApplyCustomButtonSprite(setTr, sprSettingsCustom, true);
            else StyleButtonKenney(row3.transform, "SettingsBtn", sprBlue, new Color(0.30f, 0.86f, 1.0f, 1f), 25);
        }

        if (credTr != null)
        {
            credTr.SetParent(row3.transform, false);
            if (sprCreditsCustom != null) ApplyCustomButtonSprite(credTr, sprCreditsCustom, true);
            else StyleButtonKenney(row3.transform, "CreditsBtn", sprGreyGloss ?? sprGreyDepth, new Color(0.62f, 0.46f, 0.92f, 1f), 25);
        }

        // 4. FOOTER CREDIT (Clean bottom margin below MenuButtonStack)
        Text footer = CreateText(mm, "FooterCredit", "CG223 Game Programming · Kaiynat Aeel Ahmed · 241990", font, 22, new Color(0.96f, 0.98f, 1f, 0.92f));
        footer.fontStyle = FontStyle.Bold;
        footer.raycastTarget = false;
        SetRect(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(960f, 38f));
        ApplyTextOutlineAndShadow(footer.gameObject, new Color(0.03f, 0.06f, 0.14f, 0.95f), new Color(0f, 0f, 0f, 0.80f));
        EditorUtility.SetDirty(footer);

        // 5. OFFLINE EARNINGS MODAL OVERLAY (Centered popup with dimmed backdrop — NEVER overlaps buttons or footer!)
        if (ui.offlineBannerPanel != null)
        {
            Transform offRoot = ui.offlineBannerPanel.transform;
            offRoot.SetAsLastSibling();
            StretchFull(offRoot.GetComponent<RectTransform>());
            if (offRoot.TryGetComponent<Image>(out Image dimBg))
            {
                dimBg.sprite = null;
                dimBg.color = new Color(0.02f, 0.05f, 0.10f, 0.72f);
                dimBg.raycastTarget = true;
            }

            Transform offTxtTr = FindChildRecursive(offRoot, "OffTxt");
            Transform offOkTr = FindChildRecursive(offRoot, "OffOk");

            Transform existingCard = offRoot.Find("OfflineModalCard");
            if (existingCard != null)
            {
                if (offTxtTr != null) offTxtTr.SetParent(offRoot, false);
                if (offOkTr != null) offOkTr.SetParent(offRoot, false);
                Object.DestroyImmediate(existingCard.gameObject);
            }

            GameObject modalCard = new GameObject("OfflineModalCard");
            modalCard.transform.SetParent(offRoot, false);
            Image cardImg = modalCard.AddComponent<Image>();
            SetRect(cardImg.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(780f, 390f));
            ApplySlicedSprite(cardImg, sprGreyDepth ?? sprGreyFlat, new Color(0.08f, 0.15f, 0.26f, 0.98f));

            GameObject modalBorder = new GameObject("ModalGoldBorder");
            modalBorder.transform.SetParent(modalCard.transform, false);
            Image mbImg = modalBorder.AddComponent<Image>();
            StretchFull(mbImg.rectTransform);
            ApplySlicedSprite(mbImg, sprBorder ?? sprGreyFlat, new Color(1.0f, 0.82f, 0.24f, 0.95f));
            mbImg.raycastTarget = false;

            Text modalHeader = CreateText(modalCard.transform, "OfflineHeader", "WELCOME BACK!", font, 46, new Color(1.0f, 0.92f, 0.45f));
            modalHeader.fontStyle = FontStyle.Bold;
            modalHeader.raycastTarget = false;
            SetRect(modalHeader.rectTransform, new Vector2(0.5f, 0.83f), new Vector2(0.5f, 0.83f), Vector2.zero, new Vector2(700f, 66f));
            Outline mhOut = modalHeader.gameObject.AddComponent<Outline>();
            mhOut.effectColor = new Color(0.18f, 0.08f, 0.02f, 0.95f);
            mhOut.effectDistance = new Vector2(1.2f, -1.2f);
            Shadow mhSh = modalHeader.gameObject.AddComponent<Shadow>();
            mhSh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            mhSh.effectDistance = new Vector2(0f, -2.5f);

            if (offTxtTr != null)
            {
                offTxtTr.SetParent(modalCard.transform, false);
                if (offTxtTr.TryGetComponent<Text>(out Text offTxt))
                {
                    foreach (Shadow s in offTxt.GetComponents<Shadow>()) Object.DestroyImmediate(s);
                    offTxt.font = font;
                    offTxt.fontSize = 32;
                    offTxt.fontStyle = FontStyle.Bold;
                    offTxt.color = Color.white;
                    offTxt.alignment = TextAnchor.MiddleCenter;
                    offTxt.resizeTextForBestFit = true;
                    offTxt.resizeTextMinSize = 24;
                    offTxt.resizeTextMaxSize = 34;
                    offTxt.lineSpacing = 1.2f;
                    offTxt.raycastTarget = false;
                    SetRect(offTxt.rectTransform, new Vector2(0.5f, 0.53f), new Vector2(0.5f, 0.53f), Vector2.zero, new Vector2(680f, 108f));
                    Outline otOut = offTxt.gameObject.AddComponent<Outline>();
                    otOut.effectColor = new Color(0.04f, 0.08f, 0.14f, 0.92f);
                    otOut.effectDistance = new Vector2(1.2f, -1.2f);
                    Shadow otSh = offTxt.gameObject.AddComponent<Shadow>();
                    otSh.effectColor = new Color(0f, 0f, 0f, 0.58f);
                    otSh.effectDistance = new Vector2(0f, -2f);
                }
            }

            if (offOkTr != null)
            {
                offOkTr.SetParent(modalCard.transform, false);
                offOkTr.SetAsLastSibling();
                SetRect(offOkTr.GetComponent<RectTransform>(), new Vector2(0.5f, 0.20f), new Vector2(0.5f, 0.20f), Vector2.zero, new Vector2(320f, 90f));
                Text okTxt = offOkTr.GetComponentInChildren<Text>(true);
                if (okTxt != null)
                {
                    okTxt.text = "COLLECT!";
                    okTxt.fontSize = 32;
                    okTxt.fontStyle = FontStyle.Bold;
                    okTxt.raycastTarget = false;
                }
                StyleButtonKenney(modalCard.transform, "OffOk", sprGreen, Color.white, 32);
                if (offOkTr.TryGetComponent<Image>(out Image okImg))
                {
                    okImg.raycastTarget = true;
                }
                if (offOkTr.TryGetComponent<Button>(out Button okBtn))
                {
                    okBtn.interactable = true;
                    okBtn.onClick.RemoveAllListeners();
                    okBtn.onClick.AddListener(ui.OnClickDismissOffline);
                }
            }
        }
    }

    private static GameObject CreateButtonRow(Transform parent, string name, float height, float spacing)
    {
        GameObject row = new GameObject(name);
        row.transform.SetParent(parent, false);
        RectTransform rt = row.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(680f, height);

        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = height;

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        return row;
    }

    private static Transform FindChildRecursive(Transform root, string childName)
    {
        if (root == null) return null;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == childName) return t;
        }
        return null;
    }

    private static void CreateRibbonWing(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color color)
    {
        GameObject wing = new GameObject(name);
        wing.transform.SetParent(parent, false);
        wing.transform.SetAsFirstSibling();
        Image img = wing.AddComponent<Image>();
        SetRect(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        ApplySlicedSprite(img, sprite, color);
        img.raycastTarget = false;
    }

    private static void CreateTitleSparkle(Transform parent, string name, Vector2 pos, float size, Sprite sprite, Color color, float phase)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        SetRect(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;

        UIMenuPolishAnimator anim = go.AddComponent<UIMenuPolishAnimator>();
        anim.motionType = UIPolishMotionType.TwinkleSparkle;
        anim.speed = 2.6f;
        anim.amplitude = 0.20f;
        anim.phaseOffset = phase;
    }

    private static void AddButtonCornerIcon(Transform btnTr, Sprite sprite, Color color)
    {
        if (btnTr == null || sprite == null) return;
        Transform existing = btnTr.Find("BtnBadgeIcon");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject iconObj = new GameObject("BtnBadgeIcon");
        iconObj.transform.SetParent(btnTr, false);
        Image img = iconObj.AddComponent<Image>();
        SetRect(img.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -22f), new Vector2(30f, 30f));
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
    }

    private static void RedesignPremiumLevelSelect(
        UIManager ui,
        Font font,
        Sprite sprBlue,
        Sprite sprGreen,
        Sprite sprYellow,
        Sprite sprRed,
        Sprite sprGreyFlat,
        Sprite sprGreyDepth,
        Sprite sprBorder)
    {
        Transform panel = ui.levelSelectPanel.transform;
        StylePanelBackdrop(ui.levelSelectPanel, new Color(0f, 0f, 0f, 0f));

        // Load all sliced sprites from Assets/Art/UI/LevelUI_Spritesheet.png
        var sheetSprites = AssetDatabase.LoadAllAssetsAtPath(LevelSpritesheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite GetSheetSprite(string sliceName) =>
            sheetSprites.TryGetValue(sliceName, out Sprite s) ? s : null;

        Sprite sprUnlockedTile = GetSheetSprite("LevelUI_Spritesheet_0");
        Sprite sprLockedTile = GetSheetSprite("LevelUI_Spritesheet_1");
        Sprite sprPadlock = GetSheetSprite("LevelUI_Spritesheet_2");
        Sprite sprGoldStar = GetSheetSprite("LevelUI_Spritesheet_3") ?? LoadOrConfigureSlicedSprite(KenneyStarPath, Vector4.zero);
        Sprite sprHeaderSelect = GetSheetSprite("LevelUI_Spritesheet_19");
        Sprite sprHeaderLevel = GetSheetSprite("LevelUI_Spritesheet_20");
        Sprite sprHeaderSparkleL = GetSheetSprite("LevelUI_Spritesheet_17");
        Sprite sprHeaderSparkleR = GetSheetSprite("LevelUI_Spritesheet_22");

        // Exact left-to-right slice mapping for cream numbers 1..10
        string[] numberSliceNames =
        {
            "LevelUI_Spritesheet_14", // 1
            "LevelUI_Spritesheet_6",  // 2
            "LevelUI_Spritesheet_7",  // 3
            "LevelUI_Spritesheet_8",  // 4
            "LevelUI_Spritesheet_9",  // 5
            "LevelUI_Spritesheet_15", // 6
            "LevelUI_Spritesheet_16", // 7
            "LevelUI_Spritesheet_10", // 8
            "LevelUI_Spritesheet_11", // 9
            "LevelUI_Spritesheet_12"  // 10
        };

        ui.levelUnlockedTileSprite = sprUnlockedTile;
        ui.levelLockedTileSprite = sprLockedTile;

        Sprite sprCoin = LoadOrConfigureSlicedSprite(KenneyCoinRoundPath, Vector4.zero);
        Sprite sprBg = File.Exists(MainMenuBgAssetPath)
            ? LoadOrConfigureSlicedSprite(MainMenuBgAssetPath, Vector4.zero)
            : null;

        // Clean existing children except LvlBackBtn
        for (int i = panel.childCount - 1; i >= 0; i--)
        {
            Transform child = panel.GetChild(i);
            if (child.name == "LvlBackBtn") continue;
            Object.DestroyImmediate(child.gameObject);
        }

        // 1. Bright Soft Sky-Tinted MainMenu_BG.jpeg Background (NOT a heavy dark blue wall!)
        if (sprBg != null)
        {
            GameObject bgObj = new GameObject("LevelSelect_BG");
            bgObj.transform.SetParent(panel, false);
            bgObj.transform.SetAsFirstSibling();
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = sprBg;
            bgImg.color = new Color(0.92f, 0.96f, 1.0f, 1.0f);
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;
            StretchFull(bgImg.rectTransform);
        }

        // 2. Top-Center Sliced "Select Level" Magenta Header (Preserve Aspect ON)
        GameObject headerObj = new GameObject("SelectLevelHeader");
        headerObj.transform.SetParent(panel, false);
        RectTransform hdrRt = headerObj.AddComponent<RectTransform>();
        hdrRt.anchorMin = new Vector2(0.5f, 1f);
        hdrRt.anchorMax = new Vector2(0.5f, 1f);
        hdrRt.pivot = new Vector2(0.5f, 1f);
        hdrRt.anchoredPosition = new Vector2(0f, -112f);
        hdrRt.sizeDelta = new Vector2(760f, 138f);

        HorizontalLayoutGroup hdrHlg = headerObj.AddComponent<HorizontalLayoutGroup>();
        hdrHlg.spacing = 14f;
        hdrHlg.childAlignment = TextAnchor.MiddleCenter;
        hdrHlg.childControlWidth = false;
        hdrHlg.childControlHeight = false;
        hdrHlg.childForceExpandWidth = false;
        hdrHlg.childForceExpandHeight = false;

        if (sprHeaderSparkleL != null)
            CreateHeaderSpritePart(headerObj.transform, "HeaderSparkleL", sprHeaderSparkleL, new Vector2(64f, 68f));
        if (sprHeaderSelect != null)
            CreateHeaderSpritePart(headerObj.transform, "HeaderSelect", sprHeaderSelect, new Vector2(315f, 130f));
        if (sprHeaderLevel != null)
            CreateHeaderSpritePart(headerObj.transform, "HeaderLevel", sprHeaderLevel, new Vector2(276f, 126f));
        if (sprHeaderSparkleR != null)
            CreateHeaderSpritePart(headerObj.transform, "HeaderSparkleR", sprHeaderSparkleR, new Vector2(64f, 68f));

        // 3. Top-Right Gold Coin Pill matching Main Menu (28px top/right margin)
        GameObject coinsPill = new GameObject("LevelSelectCoinsPill");
        coinsPill.transform.SetParent(panel, false);
        Image pillBg = coinsPill.AddComponent<Image>();
        RectTransform pillRt = pillBg.rectTransform;
        pillRt.anchorMin = new Vector2(1f, 1f);
        pillRt.anchorMax = new Vector2(1f, 1f);
        pillRt.pivot = new Vector2(1f, 1f);
        pillRt.anchoredPosition = new Vector2(-28f, -28f);
        pillRt.sizeDelta = new Vector2(350f, 70f);
        ApplySlicedSprite(pillBg, sprGreyFlat, new Color(0.05f, 0.09f, 0.16f, 0.86f));
        pillBg.raycastTarget = false;

        GameObject borderObj = new GameObject("GoldBorder");
        borderObj.transform.SetParent(coinsPill.transform, false);
        Image borderImg = borderObj.AddComponent<Image>();
        StretchFull(borderImg.rectTransform);
        ApplySlicedSprite(borderImg, sprBorder ?? sprGreyFlat, new Color(1.0f, 0.82f, 0.22f, 0.95f));
        borderImg.raycastTarget = false;

        GameObject coinIcon = new GameObject("SpinningCoinIcon");
        coinIcon.transform.SetParent(coinsPill.transform, false);
        Image coinImg = coinIcon.AddComponent<Image>();
        SetRect(coinImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(48f, 48f));
        if (sprCoin != null) coinImg.sprite = sprCoin;
        coinImg.color = new Color(1.0f, 0.86f, 0.22f, 1f);
        coinImg.raycastTarget = false;
        UIMenuPolishAnimator coinAnim = coinIcon.AddComponent<UIMenuPolishAnimator>();
        coinAnim.motionType = UIPolishMotionType.SpinCoin;
        coinAnim.speed = 1.6f;

        Text lsCoinsTxt = CreateText(coinsPill.transform, "LevelSelectCoins", "COINS: 150", font, 28, new Color(1.0f, 0.88f, 0.28f));
        lsCoinsTxt.fontStyle = FontStyle.Bold;
        lsCoinsTxt.alignment = TextAnchor.MiddleLeft;
        lsCoinsTxt.resizeTextForBestFit = true;
        lsCoinsTxt.resizeTextMinSize = 18;
        lsCoinsTxt.resizeTextMaxSize = 30;
        lsCoinsTxt.raycastTarget = false;
        RectTransform lscRt = lsCoinsTxt.rectTransform;
        lscRt.anchorMin = Vector2.zero;
        lscRt.anchorMax = Vector2.one;
        lscRt.offsetMin = new Vector2(76f, 6f);
        lscRt.offsetMax = new Vector2(-14f, -6f);
        ApplyTextOutlineAndShadow(lsCoinsTxt.gameObject, new Color(0.04f, 0.08f, 0.16f, 0.95f), new Color(0f, 0f, 0f, 0.75f));
        ui.levelSelectCoinsText = lsCoinsTxt;

        // 4. 5x2 Wooden Level Grid (All 10 Playable Levels)
        GameObject gridObj = new GameObject("LevelGridContainer");
        gridObj.transform.SetParent(panel, false);
        RectTransform gridRt = gridObj.AddComponent<RectTransform>();
        SetRect(gridRt, new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(820f, 380f));

        GridLayoutGroup glg = gridObj.AddComponent<GridLayoutGroup>();
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 5;
        glg.cellSize = new Vector2(126f, 126f);
        glg.spacing = new Vector2(28f, 44f);
        glg.childAlignment = TextAnchor.MiddleCenter;

        ui.levelButtons = new Button[10];
        ui.levelButtonLabels = new Text[10];

        for (int i = 0; i < 10; i++)
        {
            int capturedIndex = i;
            GameObject tileObj = new GameObject($"StageBtn_{i + 1}");
            tileObj.transform.SetParent(gridObj.transform, false);

            Image tileImg = tileObj.AddComponent<Image>();
            tileImg.sprite = sprUnlockedTile ?? sprBlue;
            tileImg.preserveAspect = true;
            tileImg.color = Color.white;

            Button btn = tileObj.AddComponent<Button>();
            btn.targetGraphic = tileImg;
            btn.onClick.AddListener(() => ui.OnClickSelectLevel(capturedIndex));
            tileObj.AddComponent<UIButtonFeedback>();

            Shadow tileSh = tileObj.AddComponent<Shadow>();
            tileSh.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.55f);
            tileSh.effectDistance = new Vector2(0f, -6f);

            // Center Cream Number Sprite (Unlocked)
            GameObject numObj = new GameObject("NumberImg");
            numObj.transform.SetParent(tileObj.transform, false);
            Image numImg = numObj.AddComponent<Image>();
            numImg.sprite = GetSheetSprite(numberSliceNames[i]);
            numImg.preserveAspect = true;
            numImg.color = Color.white;
            numImg.raycastTarget = false;
            SetRect(numImg.rectTransform, new Vector2(0.5f, 0.46f), new Vector2(0.5f, 0.46f), Vector2.zero, new Vector2(68f, 68f));

            // Top Edge Row of 3 Gold Star Sprites (Unlocked)
            GameObject starsRow = new GameObject("StarsRow");
            starsRow.transform.SetParent(tileObj.transform, false);
            RectTransform srRt = starsRow.AddComponent<RectTransform>();
            SetRect(srRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 6f), new Vector2(118f, 38f));

            float[] starXs = { -36f, 0f, 36f };
            float[] starYs = { -3f, 3f, -3f };
            float[] starSz = { 34f, 40f, 34f };
            for (int s = 0; s < 3; s++)
            {
                GameObject sObj = new GameObject($"Star_{s + 1}");
                sObj.transform.SetParent(starsRow.transform, false);
                Image sImg = sObj.AddComponent<Image>();
                sImg.sprite = sprGoldStar;
                sImg.preserveAspect = true;
                sImg.color = Color.white;
                sImg.raycastTarget = false;
                SetRect(sImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(starXs[s], starYs[s]), new Vector2(starSz[s], starSz[s]));
            }

            // Center Orange Padlock Sprite (Locked)
            GameObject lockObj = new GameObject("PadlockImg");
            lockObj.transform.SetParent(tileObj.transform, false);
            Image lockImg = lockObj.AddComponent<Image>();
            lockImg.sprite = sprPadlock;
            lockImg.preserveAspect = true;
            lockImg.color = Color.white;
            lockImg.raycastTarget = false;
            SetRect(lockImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 76f));
            lockObj.SetActive(false);

            ui.levelButtons[i] = btn;
            ui.levelButtonLabels[i] = null;
        }

        // 5. Centered Rounded "BACK TO MENU" Button at Bottom
        Transform backTr = panel.Find("LvlBackBtn");
        Button backBtn = backTr != null
            ? backTr.GetComponent<Button>()
            : CreateButton(panel, "LvlBackBtn", "BACK TO MENU", font, 32, Color.white, Color.white);
        backBtn.transform.SetAsLastSibling();
        SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(440f, 94f));
        Text backTxt = backBtn.GetComponentInChildren<Text>(true);
        if (backTxt != null) backTxt.text = "BACK TO MENU";
        backBtn.onClick.RemoveAllListeners();
        backBtn.onClick.AddListener(ui.OnClickOpenMenu);
        StyleButtonKenney(panel, "LvlBackBtn", sprBlue, new Color(0.32f, 0.72f, 0.94f, 1f), 32);
        Shadow backSh = GetOrAddComponent<Shadow>(backBtn.gameObject);
        backSh.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.78f);
        backSh.effectDistance = new Vector2(0f, -7f);
    }

    private static void CreateHeaderSpritePart(Transform parent, string name, Sprite sprite, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = Color.white;
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = size;
    }

    private static Transform CreateLevelGroupContainer(
        Transform parent,
        string name,
        string groupTitle,
        Vector2 anchorPos,
        Vector2 sizeDelta,
        Sprite sprBg,
        Sprite sprBorder,
        Font font)
    {
        GameObject groupObj = new GameObject(name);
        groupObj.transform.SetParent(parent, false);
        Image bgImg = groupObj.AddComponent<Image>();
        SetRect(bgImg.rectTransform, anchorPos, anchorPos, Vector2.zero, sizeDelta);
        ApplySlicedSprite(bgImg, sprBg, new Color(0.05f, 0.09f, 0.17f, 0.80f));
        bgImg.raycastTarget = false;

        GameObject borderObj = new GameObject("GroupGoldBorder");
        borderObj.transform.SetParent(groupObj.transform, false);
        Image borderImg = borderObj.AddComponent<Image>();
        StretchFull(borderImg.rectTransform);
        ApplySlicedSprite(borderImg, sprBorder ?? sprBg, new Color(1.0f, 0.80f, 0.24f, 0.85f));
        borderImg.raycastTarget = false;

        Text titleTxt = CreateText(groupObj.transform, "GroupTitle", groupTitle, font, 26, new Color(1.0f, 0.88f, 0.38f));
        titleTxt.fontStyle = FontStyle.Bold;
        titleTxt.alignment = TextAnchor.MiddleLeft;
        titleTxt.raycastTarget = false;
        SetRect(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -34f), new Vector2(-56f, 44f));
        ApplyTextOutlineAndShadow(titleTxt.gameObject, new Color(0.03f, 0.06f, 0.12f, 0.95f), new Color(0f, 0f, 0f, 0.75f));

        return groupObj.transform;
    }

    private static void CreateThemedLevelCard(
        Transform groupParent,
        UIManager ui,
        int levelIndex,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Sprite cardSprite,
        Sprite badgeSprite,
        Font font)
    {
        int capturedIndex = levelIndex;
        Button btn = CreateButton(groupParent, $"StageBtn_{levelIndex + 1}", $"Level {levelIndex + 1}", font, 21, Color.white, Color.white);
        SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, sizeDelta);

        if (btn.TryGetComponent<Image>(out Image cardImg))
        {
            ApplySlicedSprite(cardImg, cardSprite, new Color(0.28f, 0.72f, 0.98f, 1f));
        }

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => ui.OnClickSelectLevel(capturedIndex));

        if (btn.GetComponent<UIButtonFeedback>() == null)
            btn.gameObject.AddComponent<UIButtonFeedback>();

        Shadow cardSh = GetOrAddComponent<Shadow>(btn.gameObject);
        cardSh.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.70f);
        cardSh.effectDistance = new Vector2(0f, -6f);

        // Top-Left Level Number Badge
        GameObject badgeObj = new GameObject("LvlBadge");
        badgeObj.transform.SetParent(btn.transform, false);
        Image badgeImg = badgeObj.AddComponent<Image>();
        SetRect(badgeImg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(46f, 44f));
        ApplySlicedSprite(badgeImg, badgeSprite, new Color(0.07f, 0.12f, 0.22f, 0.92f));
        badgeImg.raycastTarget = false;

        Text numTxt = CreateText(badgeObj.transform, "Num", $"{levelIndex + 1}", font, 22, new Color(1.0f, 0.88f, 0.30f));
        numTxt.fontStyle = FontStyle.Bold;
        numTxt.raycastTarget = false;
        StretchFull(numTxt.rectTransform);
        ApplyTextOutlineAndShadow(numTxt.gameObject, new Color(0f, 0f, 0f, 0.9f), new Color(0f, 0f, 0f, 0.7f));

        // Center Level Name, Goal & 3 Star Slots
        Text lbl = btn.GetComponentInChildren<Text>(true);
        if (lbl != null && lbl.gameObject != numTxt.gameObject)
        {
            lbl.font = font;
            lbl.fontSize = 21;
            lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 15;
            lbl.resizeTextMaxSize = 22;
            lbl.lineSpacing = 1.2f;
            lbl.raycastTarget = false;
            RectTransform lRt = lbl.rectTransform;
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = new Vector2(12f, 14f);
            lRt.offsetMax = new Vector2(-12f, -44f);
            ApplyTextOutlineAndShadow(lbl.gameObject, new Color(0.03f, 0.06f, 0.14f, 0.95f), new Color(0f, 0f, 0f, 0.75f));
            ui.levelButtonLabels[levelIndex] = lbl;
        }

        ui.levelButtons[levelIndex] = btn;
    }

    private static T GetOrAddComponent<T>(GameObject go) where T : Component
    {
        if (go == null) return null;
        T comp = go.GetComponent<T>();
        if (comp == null) comp = go.AddComponent<T>();
        return comp;
    }

    private static void RedesignPremiumEndRunPanel(
        UIManager ui,
        Font font,
        Sprite sprBlue,
        Sprite sprGreen,
        Sprite sprYellow,
        Sprite sprGreyFlat,
        Sprite sprGreyDepth,
        Sprite sprBorder)
    {
        Transform panel = ui.endRunPanel.transform;
        StylePanelBackdrop(ui.endRunPanel, new Color(0.02f, 0.05f, 0.12f, 0.62f));

        Sprite sprStar = LoadOrConfigureSlicedSprite(KenneyStarPath, Vector4.zero);
        Sprite sprGreyGloss = LoadOrConfigureSlicedSprite(KenneyGreyGlossPath, new Vector4(24, 28, 24, 28));

        // Preserve existing EndRunPanel elements before rebuilding the curved card
        Transform titleTr = FindChildRecursive(panel, "EndTitle");
        Transform summaryTr = FindChildRecursive(panel, "EndSummary");
        Transform adTr = FindChildRecursive(panel, "WatchAdBtn");
        Transform nextTr = FindChildRecursive(panel, "NextLevelBtn");
        Transform retryTr = FindChildRecursive(panel, "RetryEndBtn");
        Transform shopTr = FindChildRecursive(panel, "ShopEndBtn");
        Transform menuTr = FindChildRecursive(panel, "EndMainMenuBtn");

        if (titleTr != null) titleTr.SetParent(panel, false);
        if (summaryTr != null) summaryTr.SetParent(panel, false);
        if (adTr != null) adTr.SetParent(panel, false);
        if (nextTr != null) nextTr.SetParent(panel, false);
        if (retryTr != null) retryTr.SetParent(panel, false);
        if (shopTr != null) shopTr.SetParent(panel, false);
        if (menuTr != null) menuTr.SetParent(panel, false);

        Transform oldCard = panel.Find("EndRunCard");
        if (oldCard != null) Object.DestroyImmediate(oldCard.gameObject);

        // 1. Tight, Compact Carved Wooden Board (~920x1180 centered, zero giant empty gaps!)
        var levelSprites = AssetDatabase.LoadAllAssetsAtPath(LevelSpritesheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);
        Sprite sprWoodBoard = levelSprites.TryGetValue("LevelUI_Spritesheet_0", out Sprite wb) ? wb : null;

        GameObject cardObj = new GameObject("EndRunCard");
        cardObj.transform.SetParent(panel, false);
        Image cardImg = cardObj.AddComponent<Image>();
        SetRect(cardImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 1180f));
        if (sprWoodBoard != null)
        {
            cardImg.sprite = sprWoodBoard;
            cardImg.type = Image.Type.Simple;
            cardImg.preserveAspect = false;
            cardImg.color = new Color(0.88f, 0.76f, 0.62f, 0.98f);
        }
        else
        {
            ApplySlicedSprite(cardImg, sprGreyDepth ?? sprGreyFlat, new Color(0.28f, 0.17f, 0.09f, 0.96f));
        }

        Shadow boardShadow = cardObj.AddComponent<Shadow>();
        boardShadow.effectColor = new Color(0.02f, 0.02f, 0.04f, 0.75f);
        boardShadow.effectDistance = new Vector2(0f, -14f);

        GameObject borderObj = new GameObject("EndRunGoldBorder");
        borderObj.transform.SetParent(cardObj.transform, false);
        Image borderImg = borderObj.AddComponent<Image>();
        StretchFull(borderImg.rectTransform);
        ApplySlicedSprite(borderImg, sprBorder ?? sprGreyFlat, new Color(1.0f, 0.84f, 0.30f, 0.92f));
        borderImg.raycastTarget = false;

        // Clean Vertical Layout container (40px top/bottom, 50px left/right; exact child widths preserved!)
        GameObject contentObj = new GameObject("EndRunContent");
        contentObj.transform.SetParent(cardObj.transform, false);
        RectTransform cRt = contentObj.AddComponent<RectTransform>();
        StretchFull(cRt);
        cRt.offsetMin = new Vector2(50f, 40f);
        cRt.offsetMax = new Vector2(-50f, -40f);

        VerticalLayoutGroup vlg = contentObj.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 18f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        // 2. Huge Crisp Header Title (~74pt) + Compact Centered Sub-Ribbon (520x74, NOT stretched full width!)
        if (titleTr != null)
        {
            titleTr.SetParent(contentObj.transform, false);
            titleTr.GetComponent<RectTransform>().sizeDelta = new Vector2(820f, 102f);
            LayoutElement le = GetOrAddComponent<LayoutElement>(titleTr.gameObject);
            le.preferredWidth = 820f;
            le.preferredHeight = 102f;
            if (titleTr.TryGetComponent<Text>(out Text endTitle))
            {
                foreach (Shadow sh in endTitle.GetComponents<Shadow>())
                {
                    Object.DestroyImmediate(sh);
                }

                endTitle.font = font;
                endTitle.text = "STAGE COMPLETE!";
                endTitle.fontSize = 74;
                endTitle.fontStyle = FontStyle.Bold;
                endTitle.color = Color.white;
                endTitle.alignment = TextAnchor.MiddleCenter;
                endTitle.resizeTextForBestFit = true;
                endTitle.resizeTextMinSize = 52;
                endTitle.resizeTextMaxSize = 78;
                endTitle.raycastTarget = false;

                UITextGradient grad = GetOrAddComponent<UITextGradient>(endTitle.gameObject);
                grad.topColor = new Color32(255, 248, 178, 255);
                grad.bottomColor = new Color32(255, 184, 28, 255);

                Outline tightOutline = endTitle.gameObject.AddComponent<Outline>();
                tightOutline.effectColor = new Color(0.04f, 0.08f, 0.20f, 0.96f);
                tightOutline.effectDistance = new Vector2(2.0f, -2.0f);

                Shadow softShadow = endTitle.gameObject.AddComponent<Shadow>();
                softShadow.effectColor = new Color(0.02f, 0.04f, 0.10f, 0.68f);
                softShadow.effectDistance = new Vector2(0f, -4.0f);

                GetOrAddComponent<UIMenuPolishAnimator>(endTitle.gameObject);
                ui.endTitleText = endTitle;
            }
        }

        // Compact Centered Sub-Ribbon (520x74px)
        GameObject subRibbon = new GameObject("EndSubtitleRibbon");
        subRibbon.transform.SetParent(contentObj.transform, false);
        Image subRibImg = subRibbon.AddComponent<Image>();
        subRibImg.rectTransform.sizeDelta = new Vector2(520f, 74f);
        ApplySlicedSprite(subRibImg, sprBlue, new Color(0.18f, 0.62f, 0.94f, 1f));
        subRibImg.raycastTarget = false;
        LayoutElement subLe = subRibbon.AddComponent<LayoutElement>();
        subLe.preferredWidth = 520f;
        subLe.preferredHeight = 74f;
        ui.endSubtitleRibbonImage = subRibImg;

        Text endSub = CreateText(subRibbon.transform, "EndSubtitle", "DAM GOOD JOB!", font, 36, Color.white);
        endSub.fontStyle = FontStyle.Bold;
        endSub.resizeTextForBestFit = true;
        endSub.resizeTextMinSize = 28;
        endSub.resizeTextMaxSize = 38;
        endSub.raycastTarget = false;
        StretchFull(endSub.rectTransform);
        Outline subOut = endSub.gameObject.AddComponent<Outline>();
        subOut.effectColor = new Color(0.04f, 0.08f, 0.20f, 0.95f);
        subOut.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow subSh = endSub.gameObject.AddComponent<Shadow>();
        subSh.effectColor = new Color(0.02f, 0.04f, 0.10f, 0.60f);
        subSh.effectDistance = new Vector2(0f, -2.5f);
        ui.endSubtitleText = endSub;

        // 3. 3 Centered Stars (~120px each, snug below subtitle bar)
        GameObject starsRow = new GameObject("EndStarsRow");
        starsRow.transform.SetParent(contentObj.transform, false);
        RectTransform srRt = starsRow.AddComponent<RectTransform>();
        srRt.sizeDelta = new Vector2(460f, 130f);
        LayoutElement srLe = starsRow.AddComponent<LayoutElement>();
        srLe.preferredWidth = 460f;
        srLe.preferredHeight = 130f;

        ui.endStarIcons = new Image[3];
        float[] starXs = { -145f, 0f, 145f };
        float[] starYs = { -6f, 8f, -6f };
        float[] starSizes = { 118f, 130f, 118f };
        for (int i = 0; i < 3; i++)
        {
            GameObject starObj = new GameObject($"Star_{i + 1}");
            starObj.transform.SetParent(starsRow.transform, false);
            Image sImg = starObj.AddComponent<Image>();
            SetRect(sImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(starXs[i], starYs[i]), new Vector2(starSizes[i], starSizes[i]));
            if (sprStar != null) sImg.sprite = sprStar;
            sImg.color = new Color(1.0f, 0.90f, 0.25f, 1f);
            sImg.raycastTarget = false;

            UIMenuPolishAnimator sAnim = starObj.AddComponent<UIMenuPolishAnimator>();
            sAnim.motionType = UIPolishMotionType.TwinkleSparkle;
            sAnim.speed = 2.4f;
            sAnim.amplitude = 0.10f;
            sAnim.phaseOffset = i * 0.9f;
            ui.endStarIcons[i] = sImg;
        }

        // 4. Stat Summary Box (800x145px, bold white/cream 34pt text)
        GameObject summaryPill = new GameObject("EndSummaryPill");
        summaryPill.transform.SetParent(contentObj.transform, false);
        Image spImg = summaryPill.AddComponent<Image>();
        spImg.rectTransform.sizeDelta = new Vector2(800f, 145f);
        ApplySlicedSprite(spImg, sprGreyFlat, new Color(0.18f, 0.11f, 0.06f, 0.90f));
        spImg.raycastTarget = false;
        LayoutElement spLe = summaryPill.AddComponent<LayoutElement>();
        spLe.preferredWidth = 800f;
        spLe.preferredHeight = 145f;

        GameObject spBorderObj = new GameObject("SummaryGoldBorder");
        spBorderObj.transform.SetParent(summaryPill.transform, false);
        Image spBImg = spBorderObj.AddComponent<Image>();
        StretchFull(spBImg.rectTransform);
        ApplySlicedSprite(spBImg, sprBorder ?? sprGreyFlat, new Color(1.0f, 0.84f, 0.30f, 0.88f));
        spBImg.raycastTarget = false;

        if (summaryTr != null)
        {
            summaryTr.SetParent(summaryPill.transform, false);
            if (summaryTr.TryGetComponent<Text>(out Text sumTxt))
            {
                sumTxt.font = font;
                sumTxt.supportRichText = true;
                sumTxt.fontSize = 34;
                sumTxt.fontStyle = FontStyle.Bold;
                sumTxt.color = Color.white;
                sumTxt.alignment = TextAnchor.MiddleCenter;
                sumTxt.resizeTextForBestFit = true;
                sumTxt.resizeTextMinSize = 26;
                sumTxt.resizeTextMaxSize = 36;
                sumTxt.lineSpacing = 1.28f;
                sumTxt.raycastTarget = false;
                StretchFull(sumTxt.rectTransform);
                sumTxt.rectTransform.offsetMin = new Vector2(24f, 12f);
                sumTxt.rectTransform.offsetMax = new Vector2(-24f, -12f);
                ApplyTextOutlineAndShadow(sumTxt.gameObject, new Color(0.06f, 0.03f, 0.01f, 0.95f), new Color(0f, 0f, 0f, 0.72f));
                ui.endSummaryText = sumTxt;
            }
        }

        // 5-8. HUGE FULL-WIDTH BUTTONS INSIDE 920px BOARD
        var customBtns = LoadCustomButtonSprites();
        Sprite sprAdCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_33");
        Sprite sprNextCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_15");
        Sprite sprRetryCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_30");
        Sprite sprShopCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_16");
        Sprite sprMenuCustom = GetCustomBtn(customBtns, "CanalKeeper_Buttons_31");

        // 5. BRIGHT OPAQUE Golden Ad Banner (640x160px, Preserve Aspect ON, RGB=255,255,255, A=255)
        if (adTr != null)
        {
            adTr.SetParent(contentObj.transform, false);
            adTr.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 160f);
            LayoutElement adLe = GetOrAddComponent<LayoutElement>(adTr.gameObject);
            adLe.preferredWidth = 640f;
            adLe.preferredHeight = 160f;
            if (sprAdCustom != null) ApplyCustomButtonSprite(adTr, sprAdCustom, true);
            else StyleButtonKenney(contentObj.transform, "WatchAdBtn", sprYellow, Color.white, 30);
            if (adTr.TryGetComponent<Image>(out Image adImg)) adImg.color = Color.white;
            if (adTr.TryGetComponent<Button>(out Button adBtn))
            {
                adBtn.interactable = true;
                ColorBlock cb = adBtn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = Color.white;
                cb.selectedColor = Color.white;
                adBtn.colors = cb;
            }
        }

        // 6A. Victory Primary Giant Green "NEXT LEVEL" (640x155px, Preserve Aspect ON)
        if (nextTr != null)
        {
            nextTr.SetParent(contentObj.transform, false);
            nextTr.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 155f);
            LayoutElement nxLe = GetOrAddComponent<LayoutElement>(nextTr.gameObject);
            nxLe.preferredWidth = 640f;
            nxLe.preferredHeight = 155f;
            if (sprNextCustom != null) ApplyCustomButtonSprite(nextTr, sprNextCustom, true);
            else StyleButtonKenney(contentObj.transform, "NextLevelBtn", sprGreen, Color.white, 36);
        }

        // 6B. Defeat Primary Giant Blue "RETRY" (640x155px, Preserve Aspect ON)
        Button defRetryBtn = CreateButton(contentObj.transform, "DefeatRetryPrimaryBtn", "RETRY", font, 34, Color.white, Color.white);
        defRetryBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 155f);
        LayoutElement drLe = GetOrAddComponent<LayoutElement>(defRetryBtn.gameObject);
        drLe.preferredWidth = 640f;
        drLe.preferredHeight = 155f;
        defRetryBtn.onClick.RemoveAllListeners();
        defRetryBtn.onClick.AddListener(ui.OnClickRetry);
        if (sprRetryCustom != null) ApplyCustomButtonSprite(defRetryBtn.transform, sprRetryCustom, true);
        else StyleButtonKenney(contentObj.transform, "DefeatRetryPrimaryBtn", sprBlue, Color.white, 34);
        ui.defeatRetryPrimaryButton = defRetryBtn;

        // 7. Big Bottom Action Row (390x145px each, 30px spacing -> 810x145px total)
        GameObject actionRow = CreateButtonRow(contentObj.transform, "EndActionRow", 145f, 30f);
        actionRow.GetComponent<RectTransform>().sizeDelta = new Vector2(810f, 145f);
        LayoutElement arLe = GetOrAddComponent<LayoutElement>(actionRow);
        arLe.preferredWidth = 810f;
        arLe.preferredHeight = 145f;

        if (retryTr != null)
        {
            retryTr.SetParent(actionRow.transform, false);
            retryTr.GetComponent<RectTransform>().sizeDelta = new Vector2(390f, 145f);
            if (sprRetryCustom != null) ApplyCustomButtonSprite(retryTr, sprRetryCustom, true);
            else StyleButtonKenney(actionRow.transform, "RetryEndBtn", sprBlue, Color.white, 30);
            ui.retrySecondaryButton = retryTr.GetComponent<Button>();
        }
        if (shopTr != null)
        {
            shopTr.SetParent(actionRow.transform, false);
            shopTr.GetComponent<RectTransform>().sizeDelta = new Vector2(390f, 145f);
            if (sprShopCustom != null) ApplyCustomButtonSprite(shopTr, sprShopCustom, true);
            else StyleButtonKenney(actionRow.transform, "ShopEndBtn", sprYellow, Color.white, 30);
        }
        Button defMenuBtn = CreateButton(actionRow.transform, "DefeatMenuSecondaryBtn", "MAIN MENU", font, 28, Color.white, Color.white);
        defMenuBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(390f, 145f);
        defMenuBtn.onClick.RemoveAllListeners();
        defMenuBtn.onClick.AddListener(ui.OnClickOpenMenu);
        if (sprMenuCustom != null) ApplyCustomButtonSprite(defMenuBtn.transform, sprMenuCustom, true);
        else StyleButtonKenney(actionRow.transform, "DefeatMenuSecondaryBtn", sprGreyGloss ?? sprGreyDepth, Color.white, 28);
        ui.defeatMenuSecondaryButton = defMenuBtn;

        // 8. Victory Bottom Centered "MAIN MENU" Button (390x135px, Preserve Aspect ON)
        Button endMenuBtn = menuTr != null
            ? menuTr.GetComponent<Button>()
            : CreateButton(contentObj.transform, "EndMainMenuBtn", "MAIN MENU", font, 28, Color.white, Color.white);
        endMenuBtn.transform.SetParent(contentObj.transform, false);
        endMenuBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(390f, 135f);
        LayoutElement emLe = GetOrAddComponent<LayoutElement>(endMenuBtn.gameObject);
        emLe.preferredWidth = 390f;
        emLe.preferredHeight = 135f;
        endMenuBtn.onClick.RemoveAllListeners();
        endMenuBtn.onClick.AddListener(ui.OnClickOpenMenu);
        if (sprMenuCustom != null) ApplyCustomButtonSprite(endMenuBtn.transform, sprMenuCustom, true);
        else StyleButtonKenney(contentObj.transform, "EndMainMenuBtn", sprGreyGloss ?? sprGreyDepth, Color.white, 28);
        ui.victoryMenuBottomButton = endMenuBtn;
    }

    private static System.Collections.Generic.Dictionary<string, Sprite> LoadCustomButtonSprites()
    {
        return AssetDatabase.LoadAllAssetsAtPath(CustomButtonsSheetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);
    }

    private static Sprite GetCustomBtn(System.Collections.Generic.Dictionary<string, Sprite> dict, string name)
    {
        return dict != null && dict.TryGetValue(name, out Sprite s) ? s : null;
    }

    private static void ApplyCustomButtonSprite(Transform btnTr, Sprite sprite, bool hideBakedLabelText)
    {
        if (btnTr == null || sprite == null) return;

        // Remove any legacy corner badge icons so the custom artwork shines cleanly
        Transform oldBadge = btnTr.Find("BtnBadgeIcon");
        if (oldBadge != null) Object.DestroyImmediate(oldBadge.gameObject);

        if (btnTr.TryGetComponent<Image>(out Image img))
        {
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            EditorUtility.SetDirty(img);
        }

        if (hideBakedLabelText)
        {
            foreach (Text t in btnTr.GetComponentsInChildren<Text>(true))
            {
                t.gameObject.SetActive(false);
            }
        }

        if (btnTr.GetComponent<UIButtonFeedback>() == null)
        {
            btnTr.gameObject.AddComponent<UIButtonFeedback>();
        }
        EditorUtility.SetDirty(btnTr.gameObject);
    }

    private static void BuildWheelSlotsHudRow(
        Transform hud,
        UIManager ui,
        System.Collections.Generic.Dictionary<string, Sprite> customBtns,
        Font font)
    {
        Transform existingRow = hud.Find("WheelSlotsHudRow");
        if (existingRow != null) Object.DestroyImmediate(existingRow.gameObject);

        Sprite woodPlate = GetCustomBtn(customBtns, "CanalKeeper_Buttons_62");

        GameObject rowObj = new GameObject("WheelSlotsHudRow");
        rowObj.transform.SetParent(hud, false);
        RectTransform rowRt = rowObj.AddComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0.5f, 0f);
        rowRt.anchorMax = new Vector2(0.5f, 0f);
        rowRt.pivot = new Vector2(0.5f, 0f);
        rowRt.anchoredPosition = new Vector2(0f, 178f);
        rowRt.sizeDelta = new Vector2(1010f, 138f);

        HorizontalLayoutGroup hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 16f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        var slots = gm != null && gm.wheelSlots != null && gm.wheelSlots.Count >= 3
            ? gm.wheelSlots
            : Object.FindObjectsByType<WaterWheelSlot>(FindObjectsSortMode.None).OrderBy(s => s.name).ToList();

        for (int i = 0; i < 3; i++)
        {
            int capturedIdx = i;
            GameObject btnObj = new GameObject($"WheelSlotHudBtn_{i + 1}");
            btnObj.transform.SetParent(rowObj.transform, false);

            Image bgImg = btnObj.AddComponent<Image>();
            if (woodPlate != null)
            {
                bgImg.sprite = woodPlate;
                bgImg.type = Image.Type.Simple;
                bgImg.preserveAspect = false;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = new Color(0.42f, 0.25f, 0.12f, 0.95f);
            }

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            btn.onClick.AddListener(() => ui.OnClickWheelSlotHud(capturedIdx));
            btnObj.AddComponent<UIButtonFeedback>();

            Shadow btnSh = btnObj.AddComponent<Shadow>();
            btnSh.effectColor = new Color(0.08f, 0.04f, 0.01f, 0.60f);
            btnSh.effectDistance = new Vector2(0f, -5f);

            Text label = CreateText(btnObj.transform, "WheelLabel", "BUILD WHEEL\n<color=#FFE680>$50</color>", font, 26, Color.white);
            label.supportRichText = true;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = 28;
            label.lineSpacing = 1.18f;
            label.raycastTarget = false;
            RectTransform lRt = label.rectTransform;
            StretchFull(lRt);
            lRt.offsetMin = new Vector2(16f, 12f);
            lRt.offsetMax = new Vector2(-16f, -12f);

            Outline lblOut = label.gameObject.AddComponent<Outline>();
            lblOut.effectColor = new Color(0.18f, 0.08f, 0.02f, 0.96f);
            lblOut.effectDistance = new Vector2(1.5f, -1.5f);

            Shadow lblSh = label.gameObject.AddComponent<Shadow>();
            lblSh.effectColor = new Color(0.05f, 0.02f, 0.01f, 0.65f);
            lblSh.effectDistance = new Vector2(0f, -2.5f);

            // Bind WaterWheelSlot.worldLabel directly to this crisp HUD text so RefreshLabel() updates it live!
            if (i < slots.Count && slots[i] != null)
            {
                SerializedObject slotSO = new SerializedObject(slots[i]);
                SerializedProperty lblProp = slotSO.FindProperty("worldLabel");
                if (lblProp != null)
                {
                    lblProp.objectReferenceValue = label;
                    slotSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(slots[i]);
                }
            }
        }
    }

    private static void RedesignPremiumGameplayTopHud(
        UIManager ui,
        Font font,
        Sprite sprBlue,
        Sprite sprGreen,
        Sprite sprYellow,
        Sprite sprSquareBlue,
        Sprite sprGreyFlat,
        Sprite sprBorder,
        Sprite sprSliderBg,
        Sprite sprSliderFill)
    {
        Transform hud = ui.gameplayHudPanel.transform;
        var customBtns = LoadCustomButtonSprites();

        Sprite sprWoodRibbon = GetCustomBtn(customBtns, "CanalKeeper_Buttons_59");
        Sprite sprWoodPlate = GetCustomBtn(customBtns, "CanalKeeper_Buttons_62");
        Sprite sprCoin = LoadOrConfigureSlicedSprite(KenneyCoinRoundPath, Vector4.zero);
        Sprite sprStar = LoadOrConfigureSlicedSprite(KenneyStarPath, Vector4.zero);
        Sprite sprDrop = LoadOrConfigureSlicedSprite(KenneyBlueRoundPath, Vector4.zero);

        // Preserve existing bound HUD elements before removing old containers
        Transform stageTitleTr = FindChildRecursive(hud, "StageTitle");
        Transform moneyTr = FindChildRecursive(hud, "MoneyText");
        Transform incomeTr = FindChildRecursive(hud, "IncomeRateText");
        Transform wqLabelTr = FindChildRecursive(hud, "WQLabel");
        Transform wqSliderTr = FindChildRecursive(hud, "WaterQualitySlider");
        Transform pauseTr = FindChildRecursive(hud, "PauseBtn");

        if (stageTitleTr != null) stageTitleTr.SetParent(hud, false);
        if (moneyTr != null) moneyTr.SetParent(hud, false);
        if (incomeTr != null) incomeTr.SetParent(hud, false);
        if (wqLabelTr != null) wqLabelTr.SetParent(hud, false);
        if (wqSliderTr != null) wqSliderTr.SetParent(hud, false);
        if (pauseTr != null) pauseTr.SetParent(hud, false);

        // 1. COMPLETELY REMOVE FULL-WIDTH DARK BACKDROP BAR & OLD CONTAINERS
        string[] removeNames = { TopHudBackingName, "HudLevelBanner", "HudCashCard", "HudWaterQualityCard", "HudDailyBadge" };
        foreach (string rn in removeNames)
        {
            Transform old = hud.Find(rn);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        // 2. TOP-CENTER: PROMINENT WOODEN LEVEL BANNER (~680x110px) + DAILY BONUS PILL (~24pt gold)
        GameObject lvlBanner = new GameObject("HudLevelBanner");
        lvlBanner.transform.SetParent(hud, false);
        Image bannerImg = lvlBanner.AddComponent<Image>();
        RectTransform lbRt = bannerImg.rectTransform;
        lbRt.anchorMin = new Vector2(0.5f, 1f);
        lbRt.anchorMax = new Vector2(0.5f, 1f);
        lbRt.pivot = new Vector2(0.5f, 1f);
        lbRt.anchoredPosition = new Vector2(0f, -18f);
        lbRt.sizeDelta = new Vector2(680f, 110f);
        if (sprWoodRibbon != null)
        {
            bannerImg.sprite = sprWoodRibbon;
            bannerImg.type = Image.Type.Simple;
            bannerImg.preserveAspect = false;
            bannerImg.color = Color.white;
        }
        else
        {
            ApplySlicedSprite(bannerImg, sprWoodPlate ?? sprGreyFlat, Color.white);
        }
        bannerImg.raycastTarget = false;

        if (stageTitleTr != null)
        {
            stageTitleTr.SetParent(lvlBanner.transform, false);
            if (stageTitleTr.TryGetComponent<Text>(out Text stTxt))
            {
                stTxt.font = font;
                stTxt.fontSize = 36;
                stTxt.fontStyle = FontStyle.Bold;
                stTxt.color = new Color(1.0f, 0.96f, 0.82f, 1f);
                stTxt.alignment = TextAnchor.MiddleCenter;
                stTxt.resizeTextForBestFit = true;
                stTxt.resizeTextMinSize = 26;
                stTxt.resizeTextMaxSize = 38;
                stTxt.raycastTarget = false;
                RectTransform stRt = stTxt.rectTransform;
                stRt.anchorMin = new Vector2(0f, 0f);
                stRt.anchorMax = new Vector2(1f, 1f);
                stRt.offsetMin = new Vector2(78f, 18f);
                stRt.offsetMax = new Vector2(-78f, -14f);
                ApplyTextOutlineAndShadow(stTxt.gameObject, new Color(0.14f, 0.06f, 0.02f, 0.96f), new Color(0f, 0f, 0f, 0.72f));
                ui.hudStageTitleText = stTxt;
            }
        }

        // Daily Bonus pill (~24pt bright yellow/gold)
        ui.hudDailyChallengeText = CreateOrUpdateDailyBadge(
            hud,
            "HudDailyBadge",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -140f), new Vector2(440f, 46f),
            sprBorder ?? sprGreyFlat,
            font, 24);
        Transform dailyTr = hud.Find("HudDailyBadge");
        if (dailyTr != null && dailyTr.TryGetComponent<RectTransform>(out RectTransform dRt))
        {
            dRt.pivot = new Vector2(0.5f, 1f);
            dRt.anchoredPosition = new Vector2(0f, -140f);
        }

        // 3. TOP-LEFT: PROMINENT CASH & INCOME WOODEN PILL (~470x146px, 36-38pt cash, 27pt income)
        GameObject cashCard = new GameObject("HudCashCard");
        cashCard.transform.SetParent(hud, false);
        Image cashBg = cashCard.AddComponent<Image>();
        RectTransform ccRt = cashBg.rectTransform;
        ccRt.anchorMin = new Vector2(0f, 1f);
        ccRt.anchorMax = new Vector2(0f, 1f);
        ccRt.pivot = new Vector2(0f, 1f);
        ccRt.anchoredPosition = new Vector2(24f, -200f);
        ccRt.sizeDelta = new Vector2(470f, 146f);
        if (sprWoodPlate != null)
        {
            cashBg.sprite = sprWoodPlate;
            cashBg.type = Image.Type.Simple;
            cashBg.preserveAspect = false;
            cashBg.color = Color.white;
        }
        else
        {
            ApplySlicedSprite(cashBg, sprGreyFlat, new Color(0.32f, 0.20f, 0.10f, 0.94f));
        }
        cashBg.raycastTarget = false;

        // Gold coin icon neatly inside left edge
        GameObject coinObj = new GameObject("CashCoinIcon");
        coinObj.transform.SetParent(cashCard.transform, false);
        Image coinImg = coinObj.AddComponent<Image>();
        SetRect(coinImg.rectTransform, new Vector2(0f, 0.60f), new Vector2(0f, 0.60f), new Vector2(56f, 0f), new Vector2(54f, 54f));
        if (sprCoin != null) coinImg.sprite = sprCoin;
        coinImg.color = new Color(1.0f, 0.86f, 0.22f, 1f);
        coinImg.raycastTarget = false;
        if (sprStar != null)
        {
            GameObject cs = new GameObject("CoinStar");
            cs.transform.SetParent(coinObj.transform, false);
            Image csImg = cs.AddComponent<Image>();
            SetRect(csImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
            csImg.sprite = sprStar;
            csImg.color = new Color(1f, 0.98f, 0.82f, 1f);
            csImg.raycastTarget = false;
        }

        if (moneyTr != null)
        {
            moneyTr.SetParent(cashCard.transform, false);
            if (moneyTr.TryGetComponent<Text>(out Text mTxt))
            {
                mTxt.font = font;
                mTxt.fontSize = 36;
                mTxt.fontStyle = FontStyle.Bold;
                mTxt.color = Color.white;
                mTxt.alignment = TextAnchor.MiddleLeft;
                mTxt.resizeTextForBestFit = true;
                mTxt.resizeTextMinSize = 24;
                mTxt.resizeTextMaxSize = 38;
                mTxt.raycastTarget = false;
                RectTransform mRt = mTxt.rectTransform;
                mRt.anchorMin = new Vector2(0f, 0f);
                mRt.anchorMax = new Vector2(1f, 1f);
                mRt.offsetMin = new Vector2(96f, 74f);
                mRt.offsetMax = new Vector2(-22f, -16f);
                ApplyTextOutlineAndShadow(mTxt.gameObject, new Color(0.14f, 0.06f, 0.02f, 0.96f), new Color(0f, 0f, 0f, 0.72f));
                ui.hudMoneyText = mTxt;
            }
        }

        if (incomeTr != null)
        {
            incomeTr.SetParent(cashCard.transform, false);
            if (incomeTr.TryGetComponent<Text>(out Text iTxt))
            {
                iTxt.font = font;
                iTxt.fontSize = 27;
                iTxt.fontStyle = FontStyle.Bold;
                iTxt.color = new Color(0.52f, 1.0f, 0.62f, 1f);
                iTxt.alignment = TextAnchor.MiddleLeft;
                iTxt.resizeTextForBestFit = true;
                iTxt.resizeTextMinSize = 20;
                iTxt.resizeTextMaxSize = 29;
                iTxt.raycastTarget = false;
                RectTransform iRt = iTxt.rectTransform;
                iRt.anchorMin = new Vector2(0f, 0f);
                iRt.anchorMax = new Vector2(1f, 1f);
                iRt.offsetMin = new Vector2(96f, 40f);
                iRt.offsetMax = new Vector2(-22f, -70f);
                ApplyTextOutlineAndShadow(iTxt.gameObject, new Color(0.06f, 0.16f, 0.06f, 0.95f), new Color(0f, 0f, 0f, 0.65f));
                ui.hudIncomeRateText = iTxt;
            }
        }

        // Goal progress bar cleanly inset inside the bottom groove with RectMask2D
        GameObject cashProgObj = new GameObject("CashGoalSlider");
        cashProgObj.transform.SetParent(cashCard.transform, false);
        Image cpTrack = cashProgObj.AddComponent<Image>();
        RectTransform cpRt = cpTrack.rectTransform;
        cpRt.anchorMin = new Vector2(0f, 0f);
        cpRt.anchorMax = new Vector2(1f, 0f);
        cpRt.pivot = new Vector2(0.5f, 0f);
        cpRt.anchoredPosition = new Vector2(0f, 16f);
        cpRt.sizeDelta = new Vector2(-64f, 20f);
        ApplySlicedSprite(cpTrack, sprSliderBg ?? sprGreyFlat, new Color(0.14f, 0.08f, 0.04f, 0.90f));
        cpTrack.raycastTarget = false;
        cashProgObj.AddComponent<RectMask2D>();

        GameObject cpFillArea = new GameObject("FillArea");
        cpFillArea.transform.SetParent(cashProgObj.transform, false);
        RectTransform cpFaRt = cpFillArea.AddComponent<RectTransform>();
        StretchFull(cpFaRt);
        cpFaRt.offsetMin = new Vector2(3f, 2f);
        cpFaRt.offsetMax = new Vector2(-3f, -2f);

        GameObject cpFillObj = new GameObject("Fill");
        cpFillObj.transform.SetParent(cpFillArea.transform, false);
        Image cpFill = cpFillObj.AddComponent<Image>();
        StretchFull(cpFill.rectTransform);
        ApplySlicedSprite(cpFill, sprSliderFill ?? sprGreyFlat, new Color(0.45f, 0.92f, 0.35f, 1f));
        cpFill.raycastTarget = false;

        Slider cashSlider = cashProgObj.AddComponent<Slider>();
        cashSlider.interactable = false;
        cashSlider.minValue = 0f;
        cashSlider.maxValue = 1f;
        cashSlider.value = 0f;
        cashSlider.fillRect = cpFill.rectTransform;
        ui.hudCashProgressSlider = cashSlider;

        // 4. TOP-RIGHT: GLOSSY CYAN/BLUE WATER QUALITY CONTAINER (~470x146px, bright WHITE 26pt label, thicker blue bar)
        GameObject wqCard = new GameObject("HudWaterQualityCard");
        wqCard.transform.SetParent(hud, false);
        Image wqBg = wqCard.AddComponent<Image>();
        RectTransform wqcRt = wqBg.rectTransform;
        wqcRt.anchorMin = new Vector2(1f, 1f);
        wqcRt.anchorMax = new Vector2(1f, 1f);
        wqcRt.pivot = new Vector2(1f, 1f);
        wqcRt.anchoredPosition = new Vector2(-24f, -200f);
        wqcRt.sizeDelta = new Vector2(470f, 146f);
        ApplySlicedSprite(wqBg, sprBlue, new Color(0.22f, 0.74f, 0.98f, 0.96f));
        wqBg.raycastTarget = false;

        // Blue water droplet icon comfortably inside left padding
        GameObject dropObj = new GameObject("WaterDropletIcon");
        dropObj.transform.SetParent(wqCard.transform, false);
        Image dropImg = dropObj.AddComponent<Image>();
        SetRect(dropImg.rectTransform, new Vector2(0f, 0.56f), new Vector2(0f, 0.56f), new Vector2(52f, 0f), new Vector2(48f, 48f));
        if (sprDrop != null) dropImg.sprite = sprDrop;
        dropImg.color = new Color(0.55f, 0.96f, 1.0f, 1f);
        dropImg.raycastTarget = false;

        if (wqLabelTr != null)
        {
            wqLabelTr.SetParent(wqCard.transform, false);
            if (wqLabelTr.TryGetComponent<Text>(out Text wqTxt))
            {
                wqTxt.font = font;
                wqTxt.text = "WATER QUALITY: 100%";
                wqTxt.fontSize = 26;
                wqTxt.fontStyle = FontStyle.Bold;
                wqTxt.color = Color.white;
                wqTxt.alignment = TextAnchor.MiddleLeft;
                wqTxt.resizeTextForBestFit = true;
                wqTxt.resizeTextMinSize = 20;
                wqTxt.resizeTextMaxSize = 27;
                wqTxt.raycastTarget = false;
                RectTransform wqlRt = wqTxt.rectTransform;
                wqlRt.anchorMin = new Vector2(0f, 0f);
                wqlRt.anchorMax = new Vector2(1f, 1f);
                wqlRt.offsetMin = new Vector2(90f, 74f);
                wqlRt.offsetMax = new Vector2(-22f, -18f);
                ApplyTextOutlineAndShadow(wqTxt.gameObject, new Color(0.03f, 0.12f, 0.24f, 0.96f), new Color(0f, 0f, 0f, 0.70f));
                ui.hudWaterQualityLabel = wqTxt;
            }
        }

        if (wqSliderTr != null)
        {
            wqSliderTr.SetParent(wqCard.transform, false);
            RectTransform wqsRt = wqSliderTr.GetComponent<RectTransform>();
            wqsRt.anchorMin = new Vector2(0f, 0f);
            wqsRt.anchorMax = new Vector2(1f, 1f);
            wqsRt.offsetMin = new Vector2(90f, 22f);
            wqsRt.offsetMax = new Vector2(-26f, -84f);
            GetOrAddComponent<RectMask2D>(wqSliderTr.gameObject);

            if (wqSliderTr.TryGetComponent<Image>(out Image sBg))
                ApplySlicedSprite(sBg, sprSliderBg ?? sprGreyFlat, new Color(0.06f, 0.16f, 0.28f, 0.94f));
            if (ui.hudWaterQualityFill != null)
                ApplySlicedSprite(ui.hudWaterQualityFill, sprSliderFill ?? sprGreyFlat, new Color(0.24f, 0.90f, 1.0f, 1f));
        }

        // Chunky rounded blue 3D square Pause Button (||) at far top-right corner
        if (pauseTr != null)
        {
            RectTransform pRt = pauseTr.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(1f, 1f);
            pRt.anchoredPosition = new Vector2(-22f, -22f);
            pRt.sizeDelta = new Vector2(86f, 86f);
            StyleButtonKenney(hud, "PauseBtn", sprSquareBlue ?? sprBlue, Color.white, 34);
        }

        // 5. PROMINENT BOTTOM DAM TOGGLE BUTTON (~420x126px, Preserve Aspect ON) & 3 CARVED WOODEN WHEEL BOXES
        Sprite sprDamOpen = GetCustomBtn(customBtns, "CanalKeeper_Buttons_29");
        Sprite sprDamClosed = GetCustomBtn(customBtns, "CanalKeeper_Buttons_36");
        SetChildRect(hud, "DamToggleButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 82f), new Vector2(420f, 126f));
        Transform damTr = hud.Find("DamToggleButton");
        if (damTr != null && sprDamOpen != null)
        {
            ApplyCustomButtonSprite(damTr, sprDamOpen, true);
            ui.hudDamButtonImage = damTr.GetComponent<Image>();
            ui.damOpenSprite = sprDamOpen;
            ui.damClosedSprite = sprDamClosed ?? sprDamOpen;
        }
        else
        {
            StyleButtonKenney(hud, "DamToggleButton", sprBlue, Color.white, 32);
        }

        BuildWheelSlotsHudRow(hud, ui, customBtns, font);
    }

    private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        StretchFull(img.rectTransform);
        return go;
    }

    private static Text CreateText(Transform parent, string name, string content, Font font, int size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text t = go.AddComponent<Text>();
        t.text = content;
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        return t;
    }

    private static Button CreateButton(Transform parent, string name, string label, Font font, int fontSize, Color bgColor, Color txtColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = bgColor;
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        Text t = CreateText(go.transform, "Label", label, font, fontSize, txtColor);
        t.fontStyle = FontStyle.Bold;
        StretchFull(t.rectTransform);
        return btn;
    }

    private static Slider CreateInteractiveSlider(Transform parent, string name, Vector2 anchorPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        SetRect(rt, anchorPos, anchorPos, Vector2.zero, new Vector2(640, 50));

        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.25f, 0.25f, 0.30f);

        GameObject fillArea = new GameObject("FillArea");
        fillArea.transform.SetParent(go.transform, false);
        StretchFull(fillArea.AddComponent<RectTransform>());

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.2f, 0.75f, 0.95f);
        StretchFull(fillImg.rectTransform);

        GameObject handleArea = new GameObject("HandleArea");
        handleArea.transform.SetParent(go.transform, false);
        StretchFull(handleArea.AddComponent<RectTransform>());

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        Image hImg = handle.AddComponent<Image>();
        hImg.color = Color.white;
        hImg.rectTransform.sizeDelta = new Vector2(44, 64);

        Slider sl = go.AddComponent<Slider>();
        sl.fillRect = fillImg.rectTransform;
        sl.handleRect = hImg.rectTransform;
        sl.targetGraphic = hImg;
        sl.minValue = 0f;
        sl.maxValue = 1f;
        return sl;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
    }
}
