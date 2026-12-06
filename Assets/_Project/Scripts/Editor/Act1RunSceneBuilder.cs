using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 메뉴 한 번 클릭으로 Step 4 콘텐츠(카드 15장, 적 5종)와 1막 미니 런 6스테이지 씬(Act1Run.unity)을 자동 구성
public static class Act1RunSceneBuilder
{
    private const string CardDataDir = "Assets/_Project/Data/Cards";
    private const string EnemyDataDir = "Assets/_Project/Data/Enemies";
    private const string ScenePath = "Assets/Scenes/Act1Run.unity";
    private const string FontTtfPath = "Assets/FONT/GmarketSansTTF/GmarketSansTTFMedium.ttf";
    private const string FontSdfPath = "Assets/FONT/GmarketSansTTF/GmarketSansTTFMedium_SDF.asset";
    private const string SkillIconsDir = "Assets/500FreeSkillIcons/Icons/";
    private const string FantasyUiDir = "Assets/kudriavtseva003/GUI Fantasy Kit/Assets/GUI_Fantasy_Kit/";
    private const string ScifiSfxDir = "Assets/Free UI Click Sound Effects Pack/AUDIO/Sci-Fi/";

    [MenuItem("ProjectCard/Setup Step 4 Act 1 Mini Run Scene")]
    public static void BuildAct1RunScene()
    {
        EnsureFolder("Assets/_Project/Data");
        EnsureFolder(CardDataDir);
        EnsureFolder(EnemyDataDir);
        EnsureFolder("Assets/Scenes");

        TMP_FontAsset fontAsset = LoadOrCreateKoreanFontAsset();

        List<CardData> starterDeck;
        List<CardData> rewardPool;
        CreateAll15Cards(out starterDeck, out rewardPool);

        List<RunStageData> stages = CreateAll5EnemiesAndStages();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildAct1Hierarchy(fontAsset, starterDeck, rewardPool, stages);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[ProjectCard] Step 4 1막 미니 런 씬 및 카드 15장·적 5종 생성 완료: " + ScenePath);
    }

    private static TMP_FontAsset LoadOrCreateKoreanFontAsset()
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontSdfPath);
        if (existing != null)
        {
            return existing;
        }

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(FontTtfPath);
        if (sourceFont == null)
        {
            return TMP_Settings.defaultFontAsset;
        }

        TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(sourceFont);
        if (created != null)
        {
            created.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            AssetDatabase.CreateAsset(created, FontSdfPath);
            if (created.atlasTexture != null) AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
            if (created.material != null) AssetDatabase.AddObjectToAsset(created.material, created);
            EditorUtility.SetDirty(created);
            return created;
        }

        return TMP_Settings.defaultFontAsset;
    }

    private static void CreateAll15Cards(out List<CardData> starterDeck, out List<CardData> rewardPool)
    {
        // --- 시작 카드 3종 ---
        CardData pulse = CreateOrUpdateCard("PulseShot", "pulse_shot", "펄스 사격", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Starter,
            1, false, "대상에게 피해 6",
            new List<CardEffects> { Effect(CardEffectType.Damage, 6) },
            1, "대상에게 피해 9",
            new List<CardEffects> { Effect(CardEffectType.Damage, 9) });

        CardData firewall = CreateOrUpdateCard("Firewall", "firewall", "방화벽", CardType.Skill, CardTargetType.Self, CardRarity.Starter,
            1, false, "실드 5 획득",
            new List<CardEffects> { Effect(CardEffectType.GetShield, 5) },
            1, "실드 8 획득",
            new List<CardEffects> { Effect(CardEffectType.GetShield, 8) });

        CardData breach = CreateOrUpdateCard("SystemBreach", "system_breach", "시스템 침투", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Starter,
            1, false, "피해 4, 취약 2 부여",
            new List<CardEffects> { Effect(CardEffectType.Damage, 4), StatusEffect(CardEffectType.DeBuff, StatusType.Exposed, 2) },
            1, "피해 6, 취약 3 부여",
            new List<CardEffects> { Effect(CardEffectType.Damage, 6), StatusEffect(CardEffectType.DeBuff, StatusType.Exposed, 3) });

        // --- 일반 보상 카드 7종 ---
        CardData microShot = CreateOrUpdateCard("MicroShot", "micro_shot", "마이크로 샷", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Normal,
            0, false, "대상에게 피해 4",
            new List<CardEffects> { Effect(CardEffectType.Damage, 4) },
            0, "대상에게 피해 6",
            new List<CardEffects> { Effect(CardEffectType.Damage, 6) });

        CardData rapidFire = CreateOrUpdateCard("RapidFire", "rapid_fire", "연속 사격", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Normal,
            1, false, "대상에게 피해 4 x 2회",
            new List<CardEffects> { Effect(CardEffectType.Damage, 4, 2) },
            1, "대상에게 피해 5 x 2회",
            new List<CardEffects> { Effect(CardEffectType.Damage, 5, 2) });

        CardData dataScan = CreateOrUpdateCard("DataScan", "data_scan", "데이터 스캔", CardType.Skill, CardTargetType.Self, CardRarity.Normal,
            1, false, "실드 4 획득, 카드 2장 드로우",
            new List<CardEffects> { Effect(CardEffectType.GetShield, 4), Effect(CardEffectType.Draw, 2) },
            1, "실드 6 획득, 카드 2장 드로우",
            new List<CardEffects> { Effect(CardEffectType.GetShield, 6), Effect(CardEffectType.Draw, 2) });

        CardData trojan = CreateOrUpdateCard("TrojanHorse", "trojan_horse", "트로이 목마", CardType.Skill, CardTargetType.SingleEnemy, CardRarity.Normal,
            1, false, "대상에게 바이러스 4 부여",
            new List<CardEffects> { StatusEffect(CardEffectType.DeBuff, StatusType.Virus, 4) },
            1, "대상에게 바이러스 6 부여",
            new List<CardEffects> { StatusEffect(CardEffectType.DeBuff, StatusType.Virus, 6) });

        CardData emp = CreateOrUpdateCard("EmpPulse", "emp_pulse", "EMP 펄스", CardType.Attack, CardTargetType.MultiEnemy, CardRarity.Normal,
            1, false, "모든 적에게 피해 5, 취약 1",
            new List<CardEffects> { Effect(CardEffectType.Damage, 5), StatusEffect(CardEffectType.DeBuff, StatusType.Exposed, 1) },
            1, "모든 적에게 피해 8, 취약 2",
            new List<CardEffects> { Effect(CardEffectType.Damage, 8), StatusEffect(CardEffectType.DeBuff, StatusType.Exposed, 2) });

        CardData surge = CreateOrUpdateCard("PowerSurge", "power_surge", "전력 증폭", CardType.Skill, CardTargetType.Self, CardRarity.Normal,
            0, true, "에너지 +1, 카드 1장 드로우 (소멸)",
            new List<CardEffects> { Effect(CardEffectType.GainEnergy, 1), Effect(CardEffectType.Draw, 1) },
            0, "에너지 +2, 카드 1장 드로우 (소멸)",
            new List<CardEffects> { Effect(CardEffectType.GainEnergy, 2), Effect(CardEffectType.Draw, 1) });

        CardData repair = CreateOrUpdateCard("RepairPatch", "repair_patch", "긴급 패치", CardType.Skill, CardTargetType.Self, CardRarity.Normal,
            1, true, "체력 8 회복 (소멸)",
            new List<CardEffects> { Effect(CardEffectType.Heal, 8) },
            1, "체력 12 회복 (소멸)",
            new List<CardEffects> { Effect(CardEffectType.Heal, 12) });

        // --- 희귀 보상 카드 5종 ---
        CardData railgun = CreateOrUpdateCard("Railgun", "railgun", "레일건", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Rare,
            2, false, "대상에게 피해 16",
            new List<CardEffects> { Effect(CardEffectType.Damage, 16) },
            2, "대상에게 피해 22",
            new List<CardEffects> { Effect(CardEffectType.Damage, 22) });

        CardData overclock = CreateOrUpdateCard("OverclockCore", "overclock_core", "오버클럭 가동", CardType.Power, CardTargetType.Self, CardRarity.Rare,
            1, true, "오버클럭 +2 획득 (소멸)",
            new List<CardEffects> { StatusEffect(CardEffectType.Buff, StatusType.Overclock, 2, true) },
            1, "오버클럭 +3 획득 (소멸)",
            new List<CardEffects> { StatusEffect(CardEffectType.Buff, StatusType.Overclock, 3, true) });

        CardData heavyBarrier = CreateOrUpdateCard("HeavyBarrier", "heavy_barrier", "강화 배리어", CardType.Skill, CardTargetType.Self, CardRarity.Rare,
            2, false, "실드 14, 다음 턴 드로우 +1",
            new List<CardEffects> { Effect(CardEffectType.GetShield, 14), Effect(CardEffectType.NextTurnDraw, 1) },
            2, "실드 18, 다음 턴 드로우 +1",
            new List<CardEffects> { Effect(CardEffectType.GetShield, 18), Effect(CardEffectType.NextTurnDraw, 1) });

        CardData netSpread = CreateOrUpdateCard("NetworkSpread", "network_spread", "네트워크 확산", CardType.Attack, CardTargetType.MultiEnemy, CardRarity.Rare,
            2, false, "모든 적에게 피해 6, 바이러스 3",
            new List<CardEffects> { Effect(CardEffectType.Damage, 6), StatusEffect(CardEffectType.DeBuff, StatusType.Virus, 3) },
            2, "모든 적에게 피해 9, 바이러스 4",
            new List<CardEffects> { Effect(CardEffectType.Damage, 9), StatusEffect(CardEffectType.DeBuff, StatusType.Virus, 4) });

        CardData droneDeploy = CreateOrUpdateCard("DroneDeploy", "drone_deploy", "드론 전개", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Rare,
            2, false, "실드 9 획득, 대상에게 피해 9",
            new List<CardEffects> { Effect(CardEffectType.GetShield, 9), Effect(CardEffectType.Damage, 9) },
            2, "실드 12 획득, 대상에게 피해 12",
            new List<CardEffects> { Effect(CardEffectType.GetShield, 12), Effect(CardEffectType.Damage, 12) });

        // 시작 덱 10장 구성 (펄스 5 + 방화벽 4 + 시스템 침투 1)
        starterDeck = new List<CardData>();
        for (int i = 0; i < 5; i++) starterDeck.Add(pulse);
        for (int i = 0; i < 4; i++) starterDeck.Add(firewall);
        starterDeck.Add(breach);

        // 보상/상점 풀 12장
        rewardPool = new List<CardData>
        {
            microShot, rapidFire, dataScan, trojan, emp, surge, repair,
            railgun, overclock, heavyBarrier, netSpread, droneDeploy
        };
    }

    private static List<RunStageData> CreateAll5EnemiesAndStages()
    {
        EnemyData drone = CreateOrUpdateEnemy("GuardDrone", "guard_drone", "경비 드론", EnemyTier.Normal, 26, 20, new List<EnemyActionData>
        {
            Action("레이저 사격", EnemyIntentType.Attack, Effect(CardEffectType.Damage, 7)),
            Action("방어 전개", EnemyIntentType.Defend, Effect(CardEffectType.GetShield, 6))
        });

        EnemyData bot = CreateOrUpdateEnemy("AssaultBot", "assault_bot", "강습 봇", EnemyTier.Normal, 34, 25, new List<EnemyActionData>
        {
            Action("강습 타격", EnemyIntentType.Attack, Effect(CardEffectType.Damage, 9)),
            Action("연속 포격", EnemyIntentType.Attack, Effect(CardEffectType.Damage, 5, 2)),
            Action("출력 증폭", EnemyIntentType.Buff, StatusEffect(CardEffectType.Buff, StatusType.Overclock, 1, true))
        });

        EnemyData turret = CreateOrUpdateEnemy("HackTurret", "hack_turret", "해킹 터렛", EnemyTier.Normal, 24, 22, new List<EnemyActionData>
        {
            Action("방화벽 해킹", EnemyIntentType.Debuff, StatusEffect(CardEffectType.DeBuff, StatusType.Exposed, 2)),
            Action("정밀 사격", EnemyIntentType.Attack, Effect(CardEffectType.Damage, 8))
        });

        EnemyData sentinel = CreateOrUpdateEnemy("HeavySentinel", "heavy_sentinel", "중장갑 센티넬", EnemyTier.Elite, 65, 55, new List<EnemyActionData>
        {
            Action("장갑 돌격", EnemyIntentType.AttackAndDefend, Effect(CardEffectType.GetShield, 10), Effect(CardEffectType.Damage, 8)),
            Action("중화기 포격", EnemyIntentType.Attack, Effect(CardEffectType.Damage, 16)),
            Action("전투 오버클럭", EnemyIntentType.Buff, StatusEffect(CardEffectType.Buff, StatusType.Overclock, 2, true))
        });

        EnemyData boss = CreateOrUpdateEnemy("CoreAegis", "core_aegis", "코어 AI: A.E.G.I.S", EnemyTier.Boss, 110, 100, new List<EnemyActionData>
        {
            Action("시스템 장악", EnemyIntentType.AttackAndDebuff, StatusEffect(CardEffectType.DeBuff, StatusType.Exposed, 2), Effect(CardEffectType.GetShield, 10)),
            Action("이중 프로토콜", EnemyIntentType.Attack, Effect(CardEffectType.Damage, 7, 2)),
            Action("코어 붕괴포", EnemyIntentType.Attack, Effect(CardEffectType.Damage, 18))
        });

        return new List<RunStageData>
        {
            new RunStageData(1, "외곽 경비 구역", RunNodeType.NormalBattle, new List<EnemyData> { drone }, 10),
            new RunStageData(2, "보안 통제실", RunNodeType.NormalBattle, new List<EnemyData> { bot, turret }, 15),
            new RunStageData(3, "안전 가옥 (정비)", RunNodeType.Rest),
            new RunStageData(4, "중앙 방어선 (엘리트)", RunNodeType.EliteBattle, new List<EnemyData> { sentinel }, 25),
            new RunStageData(5, "암시장 블랙마켓", RunNodeType.Shop),
            new RunStageData(6, "코어 서버실 (보스)", RunNodeType.BossBattle, new List<EnemyData> { boss }, 50)
        };
    }

    private static void BuildAct1Hierarchy(TMP_FontAsset font, List<CardData> starterDeck, List<CardData> rewardPool, List<RunStageData> stages)
    {
        // 카메라
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.06f, 0.11f, 1f);
        cam.orthographic = true;

        // EventSystem
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<InputSystemUIInputModule>();

        // 1920x1080 가로 캔버스
        GameObject canvasObj = new GameObject("Act1Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        CreatePanel("Background", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.11f, 1f));

        // 모바일 노치/라운드 코너 대응 SafeArea 컨테이너
        RectTransform safeRoot = CreatePanel("SafeAreaRoot", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
        safeRoot.gameObject.AddComponent<SafeAreaFitter>();
        canvasRect = safeRoot;

        // --- 상단 영구 HUD ---
        RectTransform topBar = CreatePanel("TopRunHUD", canvasRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -84f), Vector2.zero, new Color(0.07f, 0.10f, 0.17f, 0.96f));

        TMP_Text hpHud = CreateText("RunHpHudText", topBar, font, "HP 70 / 70", 26, TextAlignmentOptions.Left, new Color(0.25f, 0.95f, 0.55f, 1f));
        hpHud.rectTransform.anchoredPosition = new Vector2(-780f, 0f);
        hpHud.rectTransform.sizeDelta = new Vector2(260f, 50f);

        TMP_Text creditsHud = CreateText("CreditsHudText", topBar, font, "CR 40", 26, TextAlignmentOptions.Left, new Color(1f, 0.82f, 0.2f, 1f));
        creditsHud.rectTransform.anchoredPosition = new Vector2(-500f, 0f);
        creditsHud.rectTransform.sizeDelta = new Vector2(220f, 50f);

        TMP_Text stageHud = CreateText("StageHudText", topBar, font, "STAGE 1 / 6", 28, TextAlignmentOptions.Center, new Color(0f, 0.9f, 1f, 1f));
        stageHud.rectTransform.anchoredPosition = new Vector2(-20f, 0f);
        stageHud.rectTransform.sizeDelta = new Vector2(640f, 50f);

        Button muteBtn = CreateButton("MuteButton", topBar, font, "SFX ON", new Vector2(615f, 0f), new Vector2(140f, 54f), new Color(0.16f, 0.20f, 0.30f, 1f));
        TMP_Text muteText = muteBtn.GetComponentInChildren<TMP_Text>();
        muteText.fontSize = 20;

        Button viewDeckBtn = CreateButton("ViewDeckButton", topBar, font, "내 덱 (10)", new Vector2(810f, 0f), new Vector2(210f, 56f), new Color(0.14f, 0.24f, 0.38f, 1f));
        TMP_Text viewDeckText = viewDeckBtn.GetComponentInChildren<TMP_Text>();

        // --- 전투 영역 (BattleRoot) ---
        RectTransform battleRoot = CreatePanel("BattleRoot", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -84f), new Color(0f, 0f, 0f, 0f));

        TMP_Text turnText = CreateText("TurnText", battleRoot, font, "TURN 1", 26, TextAlignmentOptions.Center, new Color(0.75f, 0.88f, 1f, 1f));
        turnText.rectTransform.anchoredPosition = new Vector2(0f, 445f);
        turnText.rectTransform.sizeDelta = new Vector2(300f, 40f);

        CombatantView playerView = CreateCombatantPanel("PlayerView", battleRoot, font, new Vector2(-560f, 130f), false);
        CombatantView enemyView1 = CreateCombatantPanel("EnemyView_1", battleRoot, font, new Vector2(320f, 130f), true);
        CombatantView enemyView2 = CreateCombatantPanel("EnemyView_2", battleRoot, font, new Vector2(660f, 130f), true);

        RectTransform bottomBar = CreatePanel("BottomControlBar", battleRoot, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 350f), new Color(0.05f, 0.08f, 0.14f, 0.92f));

        RectTransform energyPanel = CreateAnchoredPanel("EnergyPanel", bottomBar, new Vector2(-810f, 30f), new Vector2(180f, 115f), new Color(0.08f, 0.16f, 0.28f, 1f));
        TMP_Text energyText = CreateText("EnergyText", energyPanel, font, "3 / 3", 38, TextAlignmentOptions.Center, new Color(0f, 0.92f, 1f, 1f));
        StretchFull(energyText.rectTransform);

        TMP_Text drawText = CreateText("DrawPileText", bottomBar, font, "DRAW 0", 22, TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 0.95f, 1f));
        drawText.rectTransform.anchoredPosition = new Vector2(-810f, -78f);
        drawText.rectTransform.sizeDelta = new Vector2(200f, 40f);

        Button endTurnBtn = CreateButton("EndTurnButton", bottomBar, font, "턴 종료", new Vector2(810f, 30f), new Vector2(200f, 88f), new Color(0.95f, 0.25f, 0.45f, 1f));
        TMP_Text discardText = CreateText("DiscardPileText", bottomBar, font, "DISCARD 0", 22, TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 0.95f, 1f));
        discardText.rectTransform.anchoredPosition = new Vector2(810f, -78f);
        discardText.rectTransform.sizeDelta = new Vector2(200f, 40f);

        RectTransform handContainer = CreateAnchoredPanel("HandContainer", bottomBar, Vector2.zero, new Vector2(1280f, 300f), new Color(0f, 0f, 0f, 0f));
        HandView handView = handContainer.gameObject.AddComponent<HandView>();
        handView.CardContainer = handContainer;
        handView.CardPrefab = CreateCardTemplate("CardTemplate", handContainer, font);
        handView.CardPrefab.gameObject.SetActive(false);

        // --- 전투 보상 패널 ---
        RectTransform rewardPanel = CreatePanel("RewardPanel", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -84f), new Color(0.03f, 0.05f, 0.10f, 0.95f));
        TMP_Text rewardTitle = CreateText("RewardCreditsText", rewardPanel, font, "전투 승리!", 34, TextAlignmentOptions.Center, new Color(0f, 0.92f, 1f, 1f));
        rewardTitle.rectTransform.anchoredPosition = new Vector2(0f, 310f);
        rewardTitle.rectTransform.sizeDelta = new Vector2(1200f, 110f);

        List<Button> rewardButtons = new List<Button>();
        List<TMP_Text> rewardTexts = new List<TMP_Text>();
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 370f;
            Button btn = CreateButton("RewardCard_" + (i + 1), rewardPanel, font, "보상 카드", new Vector2(x, 20f), new Vector2(310f, 360f), new Color(0.09f, 0.14f, 0.24f, 1f));
            TMP_Text lbl = btn.GetComponentInChildren<TMP_Text>();
            lbl.fontSize = 22;
            lbl.textWrappingMode = TextWrappingModes.Normal;
            rewardButtons.Add(btn);
            rewardTexts.Add(lbl);
        }
        Button skipRewardBtn = CreateButton("SkipRewardButton", rewardPanel, font, "건너뛰기", new Vector2(0f, -280f), new Vector2(240f, 70f), new Color(0.28f, 0.32f, 0.40f, 1f));
        rewardPanel.gameObject.SetActive(false);

        // --- 정비(휴식) 패널 ---
        RectTransform restPanel = CreatePanel("RestPanel", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -84f), new Color(0.03f, 0.05f, 0.10f, 0.95f));
        TMP_Text restTitle = CreateText("RestTitleText", restPanel, font, "안전 가옥 — 정비 선택", 40, TextAlignmentOptions.Center, new Color(0.25f, 0.95f, 0.6f, 1f));
        restTitle.rectTransform.anchoredPosition = new Vector2(0f, 260f);
        restTitle.rectTransform.sizeDelta = new Vector2(900f, 80f);

        Button restHealBtn = CreateButton("RestHealButton", restPanel, font, "긴급 수복\n(HP 회복)", new Vector2(-260f, -20f), new Vector2(380f, 220f), new Color(0.10f, 0.42f, 0.30f, 1f));
        Button restUpgradeBtn = CreateButton("RestUpgradeButton", restPanel, font, "모듈 오버클럭\n(카드 1장 강화 +)", new Vector2(260f, -20f), new Vector2(380f, 220f), new Color(0.38f, 0.24f, 0.10f, 1f));
        restPanel.gameObject.SetActive(false);

        // --- 블랙마켓(상점) 패널 ---
        RectTransform shopPanel = CreatePanel("ShopPanel", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -84f), new Color(0.03f, 0.05f, 0.10f, 0.95f));
        TMP_Text shopTitle = CreateText("ShopTitleText", shopPanel, font, "암시장 블랙마켓", 38, TextAlignmentOptions.Center, new Color(1f, 0.82f, 0.2f, 1f));
        shopTitle.rectTransform.anchoredPosition = new Vector2(0f, 340f);
        shopTitle.rectTransform.sizeDelta = new Vector2(900f, 70f);

        List<Button> shopButtons = new List<Button>();
        List<TMP_Text> shopTexts = new List<TMP_Text>();
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 340f;
            Button btn = CreateButton("ShopOffer_" + (i + 1), shopPanel, font, "상품", new Vector2(x, 60f), new Vector2(290f, 330f), new Color(0.10f, 0.14f, 0.23f, 1f));
            TMP_Text lbl = btn.GetComponentInChildren<TMP_Text>();
            lbl.fontSize = 21;
            lbl.textWrappingMode = TextWrappingModes.Normal;
            shopButtons.Add(btn);
            shopTexts.Add(lbl);
        }

        Button removeCardBtn = CreateButton("ShopRemoveCardButton", shopPanel, font, "카드 제거 (50 CR)", new Vector2(-200f, -260f), new Vector2(320f, 78f), new Color(0.55f, 0.16f, 0.24f, 1f));
        Button leaveShopBtn = CreateButton("LeaveShopButton", shopPanel, font, "다음 스테이지 →", new Vector2(200f, -260f), new Vector2(320f, 78f), new Color(0f, 0.62f, 0.78f, 1f));
        shopPanel.gameObject.SetActive(false);

        // --- 덱 보기 / 강화 / 제거 공용 모달 ---
        RectTransform deckModal = CreatePanel("DeckModalPanel", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.85f));
        RectTransform modalBox = CreateAnchoredPanel("ModalBox", deckModal, Vector2.zero, new Vector2(1500f, 820f), new Color(0.07f, 0.10f, 0.17f, 1f));
        TMP_Text modalTitle = CreateText("DeckModalTitleText", modalBox, font, "내 덱 목록", 32, TextAlignmentOptions.Center, new Color(0f, 0.92f, 1f, 1f));
        modalTitle.rectTransform.anchoredPosition = new Vector2(0f, 355f);
        modalTitle.rectTransform.sizeDelta = new Vector2(1200f, 60f);

        RectTransform modalContent = CreateAnchoredPanel("DeckModalContent", modalBox, new Vector2(0f, -10f), new Vector2(1420f, 620f), new Color(0.04f, 0.06f, 0.11f, 1f));
        GridLayoutGroup grid = modalContent.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(260f, 140f);
        grid.spacing = new Vector2(18f, 18f);
        grid.padding = new RectOffset(20, 20, 20, 20);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;

        Button modalItemTemplate = CreateButton("DeckModalItemTemplate", modalContent, font, "카드", Vector2.zero, new Vector2(260f, 140f), new Color(0.11f, 0.16f, 0.26f, 1f));
        TMP_Text itemLbl = modalItemTemplate.GetComponentInChildren<TMP_Text>();
        itemLbl.fontSize = 18;
        itemLbl.textWrappingMode = TextWrappingModes.Normal;
        modalItemTemplate.gameObject.SetActive(false);

        Button closeModalBtn = CreateButton("CloseDeckModalButton", modalBox, font, "닫기", new Vector2(0f, -360f), new Vector2(220f, 60f), new Color(0.3f, 0.34f, 0.42f, 1f));
        deckModal.gameObject.SetActive(false);

        // --- 런 종료 패널 ---
        RectTransform runEndPanel = CreatePanel("RunEndPanel", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.85f));
        RectTransform endBox = CreateAnchoredPanel("RunEndBox", runEndPanel, Vector2.zero, new Vector2(700f, 400f), new Color(0.08f, 0.12f, 0.20f, 1f));
        TMP_Text endTitle = CreateText("RunEndTitleText", endBox, font, "1막 클리어!", 48, TextAlignmentOptions.Center, new Color(0f, 0.95f, 1f, 1f));
        endTitle.rectTransform.anchoredPosition = new Vector2(0f, 105f);
        endTitle.rectTransform.sizeDelta = new Vector2(640f, 80f);

        TMP_Text endSummary = CreateText("RunEndSummaryText", endBox, font, "", 24, TextAlignmentOptions.Center, Color.white);
        endSummary.rectTransform.anchoredPosition = new Vector2(0f, 5f);
        endSummary.rectTransform.sizeDelta = new Vector2(640f, 100f);

        Button restartRunBtn = CreateButton("RestartRunButton", endBox, font, "새 런 시작", new Vector2(0f, -110f), new Vector2(260f, 76f), new Color(0f, 0.72f, 0.88f, 1f));
        runEndPanel.gameObject.SetActive(false);

        // --- Step 6 타이틀 화면 (새 런 시작 / 이어하기) ---
        RectTransform titlePanel = CreatePanel("TitlePanel", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.10f, 0.98f));
        TMP_Text titleLogo = CreateText("TitleLogoText", titlePanel, font, "PROJECT CARD", 72, TextAlignmentOptions.Center, new Color(0f, 0.92f, 1f, 1f));
        titleLogo.rectTransform.anchoredPosition = new Vector2(0f, 190f);
        titleLogo.rectTransform.sizeDelta = new Vector2(1000f, 110f);

        TMP_Text titleSub = CreateText("TitleSubText", titlePanel, font, "사이버펑크 덱빌딩 로그라이크 — 1막 미니 런", 28, TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 0.95f, 1f));
        titleSub.rectTransform.anchoredPosition = new Vector2(0f, 100f);
        titleSub.rectTransform.sizeDelta = new Vector2(900f, 50f);

        Button newRunBtn = CreateButton("NewRunButton", titlePanel, font, "새 런 시작", new Vector2(0f, -30f), new Vector2(340f, 84f), new Color(0f, 0.68f, 0.86f, 1f));
        Button continueRunBtn = CreateButton("ContinueRunButton", titlePanel, font, "이어하기", new Vector2(0f, -145f), new Vector2(340f, 84f), new Color(0.18f, 0.45f, 0.34f, 1f));

        // --- BattleAudioManager (Free UI Click Sound Pack Sci-Fi 자동 연결) ---
        GameObject audioObj = new GameObject("BattleAudioManager");
        BattleAudioManager audioMgr = audioObj.AddComponent<BattleAudioManager>();
        audioMgr.ClickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ScifiSfxDir + "SFX_UI_Click_Designed_Scifi_Thin_Select_1.wav");
        audioMgr.CardPlayClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ScifiSfxDir + "SFX_UI_Click_Designed_Scifi_Movement_Open_1.wav");
        audioMgr.AttackHitClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ScifiSfxDir + "SFX_UI_Click_Designed_Scifi_Flangy_Thick_Generic_1.wav");
        audioMgr.ShieldGainClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ScifiSfxDir + "SFX_UI_Click_Designed_Scifi_Digital_Generic_1.wav");
        audioMgr.HealClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ScifiSfxDir + "SFX_UI_Click_Designed_Scifi_Thin_Select_2.wav");
        audioMgr.VictoryClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ScifiSfxDir + "SFX_UI_Click_Designed_Scifi_Movement_Open_1.wav");
        audioMgr.DefeatClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ScifiSfxDir + "SFX_UI_Click_Designed_Scifi_Dirty_Negative_1.wav");

        playerView.AudioManager = audioMgr;
        playerView.PopupFont = font;
        enemyView1.AudioManager = audioMgr;
        enemyView1.PopupFont = font;
        enemyView2.AudioManager = audioMgr;
        enemyView2.PopupFont = font;

        // --- RunSceneController 연결 ---
        GameObject controllerObj = new GameObject("RunSceneController");
        RunSceneController controller = controllerObj.AddComponent<RunSceneController>();
        controller.AudioManager = audioMgr;
        controller.StarterDeckCards = starterDeck;
        controller.RewardCardPool = rewardPool;
        controller.Act1Stages = stages;

        controller.StageHudText = stageHud;
        controller.RunHpHudText = hpHud;
        controller.CreditsHudText = creditsHud;
        controller.ViewDeckButton = viewDeckBtn;
        controller.ViewDeckButtonText = viewDeckText;

        controller.BattleRoot = battleRoot.gameObject;
        controller.PlayerView = playerView;
        controller.EnemyViews = new List<CombatantView> { enemyView1, enemyView2 };
        controller.HandView = handView;
        controller.TurnText = turnText;
        controller.EnergyText = energyText;
        controller.DrawPileText = drawText;
        controller.DiscardPileText = discardText;
        controller.EndTurnButton = endTurnBtn;

        controller.RewardPanel = rewardPanel.gameObject;
        controller.RewardCreditsText = rewardTitle;
        controller.RewardCardButtons = rewardButtons;
        controller.RewardCardTexts = rewardTexts;
        controller.SkipRewardButton = skipRewardBtn;

        controller.RestPanel = restPanel.gameObject;
        controller.RestHealButton = restHealBtn;
        controller.RestHealButtonText = restHealBtn.GetComponentInChildren<TMP_Text>();
        controller.RestUpgradeButton = restUpgradeBtn;

        controller.ShopPanel = shopPanel.gameObject;
        controller.ShopOfferButtons = shopButtons;
        controller.ShopOfferTexts = shopTexts;
        controller.ShopRemoveCardButton = removeCardBtn;
        controller.ShopRemoveCardText = removeCardBtn.GetComponentInChildren<TMP_Text>();
        controller.LeaveShopButton = leaveShopBtn;

        controller.DeckModalPanel = deckModal.gameObject;
        controller.DeckModalTitleText = modalTitle;
        controller.DeckModalContent = modalContent;
        controller.DeckModalItemTemplate = modalItemTemplate;
        controller.CloseDeckModalButton = closeModalBtn;

        controller.RunEndPanel = runEndPanel.gameObject;
        controller.RunEndTitleText = endTitle;
        controller.RunEndSummaryText = endSummary;
        controller.RestartRunButton = restartRunBtn;

        controller.TitlePanel = titlePanel.gameObject;
        controller.NewRunButton = newRunBtn;
        controller.ContinueRunButton = continueRunBtn;
        controller.MuteButton = muteBtn;
        controller.MuteButtonText = muteText;
        controller.StartOnTitleScreen = true;
    }

    // --- 헬퍼 메서드 ---
    private static CardEffects Effect(CardEffectType type, int amount, int repeat = 1)
    {
        return new CardEffects
        {
            EffectType = type,
            Amount = amount,
            RepeatCount = repeat
        };
    }

    private static CardEffects StatusEffect(CardEffectType type, StatusType status, int amount, bool applyToSelf = false)
    {
        return new CardEffects
        {
            EffectType = type,
            StatusType = status,
            Amount = amount,
            RepeatCount = 1,
            ApplyToSelf = applyToSelf
        };
    }

    private static EnemyActionData Action(string name, EnemyIntentType intent, params CardEffects[] effects)
    {
        return new EnemyActionData
        {
            ActionName = name,
            IntentType = intent,
            Effects = new List<CardEffects>(effects)
        };
    }

    private static CardData CreateOrUpdateCard(string fileName, string id, string cardName, CardType type, CardTargetType target, CardRarity rarity,
        int cost, bool exhaust, string desc, List<CardEffects> effects,
        int upCost, string upDesc, List<CardEffects> upEffects)
    {
        string path = CardDataDir + "/" + fileName + ".asset";
        CardData asset = AssetDatabase.LoadAssetAtPath<CardData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<CardData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.CardID = id;
        asset.CardName = cardName;
        asset.CardType = type;
        asset.TargetType = target;
        asset.Rarity = rarity;
        asset.Cost = cost;
        asset.IsExhaust = exhaust;
        asset.Description = desc;
        asset.Effects = effects;

        asset.HasUpgradeOverride = true;
        asset.UpgradedCost = upCost;
        asset.UpgradedDescription = upDesc;
        asset.UpgradedEffects = upEffects;

        // 500 Free Skill Icons 자동 매핑 (ID별 고유 아이콘 배정)
        Sprite cardIcon = LoadCardIconForId(id);
        if (cardIcon != null)
        {
            asset.Artwork = cardIcon;
        }

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static Sprite LoadCardIconForId(string cardId)
    {
        int iconIndex = 1;
        switch (cardId)
        {
            case "pulse_shot": iconIndex = 1; break;
            case "firewall": iconIndex = 12; break;
            case "system_breach": iconIndex = 23; break;
            case "micro_shot": iconIndex = 34; break;
            case "rapid_fire": iconIndex = 45; break;
            case "data_scan": iconIndex = 56; break;
            case "trojan_horse": iconIndex = 67; break;
            case "emp_pulse": iconIndex = 78; break;
            case "power_surge": iconIndex = 89; break;
            case "repair_patch": iconIndex = 100; break;
            case "railgun": iconIndex = 111; break;
            case "overclock_core": iconIndex = 122; break;
            case "heavy_barrier": iconIndex = 133; break;
            case "network_spread": iconIndex = 144; break;
            case "drone_deploy": iconIndex = 155; break;
        }
        return LoadSpriteSafe(SkillIconsDir + "skill_" + iconIndex.ToString("D3") + ".png");
    }

    private static Sprite LoadEnemyIconForId(string enemyId)
    {
        int iconIndex = 201;
        switch (enemyId)
        {
            case "guard_drone": iconIndex = 201; break;
            case "assault_bot": iconIndex = 215; break;
            case "hack_turret": iconIndex = 230; break;
            case "heavy_sentinel": iconIndex = 250; break;
            case "core_aegis": iconIndex = 280; break;
        }
        return LoadSpriteSafe(SkillIconsDir + "skill_" + iconIndex.ToString("D3") + ".png");
    }

    private static Sprite LoadSpriteSafe(string assetPath)
    {
        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sp != null) return sp;

        // 텍스처 임포트 타입이 Sprite가 아니면 Sprite로 변환 시도
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
            sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
        return sp;
    }

    private static EnemyData CreateOrUpdateEnemy(string fileName, string id, string enemyName, EnemyTier tier, int maxHp, int credits, List<EnemyActionData> actions)
    {
        string path = EnemyDataDir + "/" + fileName + ".asset";
        EnemyData asset = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<EnemyData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.EnemyId = id;
        asset.EnemyName = enemyName;
        asset.Tier = tier;
        asset.MaxHp = maxHp;
        asset.CreditReward = credits;
        asset.CyclePatternsSequentially = true;
        asset.Actions = actions;

        Sprite enemyIcon = LoadEnemyIconForId(id);
        if (enemyIcon != null)
        {
            asset.Artwork = enemyIcon;
        }

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static CombatantView CreateCombatantPanel(string name, RectTransform parent, TMP_FontAsset font, Vector2 position, bool isEnemy)
    {
        RectTransform root = CreateAnchoredPanel(name, parent, position, new Vector2(280f, 340f), new Color(0.07f, 0.10f, 0.17f, 0.92f));
        CombatantView view = root.gameObject.AddComponent<CombatantView>();

        RectTransform outlineRect = CreatePanel("TargetOutline", root, Vector2.zero, Vector2.one, new Vector2(-6f, -6f), new Vector2(6f, 6f), new Color(1f, 0.82f, 0.15f, 0.85f));
        outlineRect.SetAsFirstSibling();
        Image outlineImg = outlineRect.GetComponent<Image>();
        outlineImg.raycastTarget = false;
        outlineImg.enabled = false;
        view.TargetOutlineImage = outlineImg;

        TMP_Text intentText = CreateText("IntentText", root, font, isEnemy ? "공격 7" : "", 24, TextAlignmentOptions.Center, new Color(1f, 0.75f, 0.2f, 1f));
        intentText.rectTransform.anchoredPosition = new Vector2(0f, 195f);
        intentText.rectTransform.sizeDelta = new Vector2(280f, 40f);
        view.IntentText = intentText;

        RectTransform bodyRect = CreateAnchoredPanel("Body", root, new Vector2(0f, 55f), new Vector2(150f, 150f), isEnemy ? new Color(0.85f, 0.2f, 0.35f, 1f) : new Color(0f, 0.78f, 0.95f, 1f));
        view.BodyImage = bodyRect.GetComponent<Image>();

        TMP_Text nameText = CreateText("NameText", root, font, name, 24, TextAlignmentOptions.Center, Color.white);
        nameText.rectTransform.anchoredPosition = new Vector2(0f, -45f);
        nameText.rectTransform.sizeDelta = new Vector2(260f, 36f);
        view.NameText = nameText;

        RectTransform hpBg = CreateAnchoredPanel("HpBarBg", root, new Vector2(0f, -88f), new Vector2(240f, 28f), new Color(0.15f, 0.17f, 0.22f, 1f));
        RectTransform hpFillRect = CreatePanel("HpFill", hpBg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.18f, 0.85f, 0.45f, 1f));
        Image hpFill = hpFillRect.GetComponent<Image>();
        hpFill.type = Image.Type.Filled;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        hpFill.fillAmount = 1f;
        view.HpFillImage = hpFill;

        TMP_Text hpText = CreateText("HpText", hpBg, font, "70 / 70", 20, TextAlignmentOptions.Center, Color.white);
        StretchFull(hpText.rectTransform);
        view.HpText = hpText;

        TMP_Text shieldText = CreateText("ShieldText", root, font, "", 20, TextAlignmentOptions.Center, new Color(0.25f, 0.88f, 1f, 1f));
        shieldText.rectTransform.anchoredPosition = new Vector2(0f, -122f);
        shieldText.rectTransform.sizeDelta = new Vector2(240f, 30f);
        view.ShieldText = shieldText;

        TMP_Text statusText = CreateText("StatusText", root, font, "", 18, TextAlignmentOptions.Center, new Color(1f, 0.78f, 0.35f, 1f));
        statusText.rectTransform.anchoredPosition = new Vector2(0f, -152f);
        statusText.rectTransform.sizeDelta = new Vector2(260f, 32f);
        view.StatusText = statusText;

        return view;
    }

    private static CardView CreateCardTemplate(string name, RectTransform parent, TMP_FontAsset font)
    {
        RectTransform borderRect = CreateAnchoredPanel(name, parent, Vector2.zero, new Vector2(190f, 260f), new Color(0f, 0.88f, 1f, 1f));
        CardView cardView = borderRect.gameObject.AddComponent<CardView>();
        cardView.BorderImage = borderRect.GetComponent<Image>();

        RectTransform bgRect = CreatePanel("Bg", borderRect, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), new Color(0.08f, 0.11f, 0.18f, 1f));
        cardView.BackgroundImage = bgRect.GetComponent<Image>();

        RectTransform costBg = CreateAnchoredPanel("CostBadge", bgRect, new Vector2(-65f, 96f), new Vector2(44f, 44f), new Color(0.12f, 0.22f, 0.36f, 1f));
        TMP_Text costText = CreateText("CostText", costBg, font, "1", 26, TextAlignmentOptions.Center, new Color(0f, 0.95f, 1f, 1f));
        StretchFull(costText.rectTransform);
        cardView.CostText = costText;

        TMP_Text nameText = CreateText("NameText", bgRect, font, "카드 이름", 20, TextAlignmentOptions.Center, Color.white);
        nameText.rectTransform.anchoredPosition = new Vector2(12f, 96f);
        nameText.rectTransform.sizeDelta = new Vector2(130f, 40f);
        cardView.NameText = nameText;

        // 카드 아이콘 (500 Free Skill Icons 표시용)
        RectTransform artRect = CreateAnchoredPanel("ArtworkImage", bgRect, new Vector2(0f, 18f), new Vector2(82f, 82f), Color.white);
        Image artImg = artRect.GetComponent<Image>();
        artImg.preserveAspect = true;
        artImg.raycastTarget = false;
        cardView.ArtworkImage = artImg;

        TMP_Text typeText = CreateText("TypeText", bgRect, font, "공격", 15, TextAlignmentOptions.Center, new Color(0.65f, 0.78f, 0.90f, 1f));
        typeText.rectTransform.anchoredPosition = new Vector2(0f, 66f);
        typeText.rectTransform.sizeDelta = new Vector2(160f, 22f);
        cardView.TypeText = typeText;

        TMP_Text descText = CreateText("DescriptionText", bgRect, font, "카드 설명", 17, TextAlignmentOptions.Center, new Color(0.92f, 0.95f, 1f, 1f));
        descText.rectTransform.anchoredPosition = new Vector2(0f, -72f);
        descText.rectTransform.sizeDelta = new Vector2(166f, 88f);
        descText.textWrappingMode = TextWrappingModes.Normal;
        cardView.DescriptionText = descText;

        return cardView;
    }

    private static RectTransform CreatePanel(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return rect;
    }

    private static RectTransform CreateAnchoredPanel(string name, RectTransform parent, Vector2 anchoredPos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return rect;
    }

    private static TMP_Text CreateText(string name, RectTransform parent, TMP_FontAsset font, string content, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(string name, RectTransform parent, TMP_FontAsset font, string label, Vector2 anchoredPos, Vector2 size, Color color)
    {
        RectTransform rect = CreateAnchoredPanel(name, parent, anchoredPos, size, color);
        Image img = rect.GetComponent<Image>();
        Sprite btnSprite = LoadSpriteSafe(FantasyUiDir + "button-1.png");
        if (btnSprite != null && img != null)
        {
            img.sprite = btnSprite;
            img.type = Image.Type.Sliced;
        }
        Button btn = rect.gameObject.AddComponent<Button>();
        TMP_Text text = CreateText("Label", rect, font, label, 26, TextAlignmentOptions.Center, Color.white);
        StretchFull(text.rectTransform);
        return btn;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
