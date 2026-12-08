using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 메뉴 한 번 클릭으로 5x5 SRPG(아군 4명 vs 적 4명, SPD 개별 턴제) 테스트 데이터와 씬을 자동 구성
public static class SrpgTestSceneBuilder
{
    private const string UnitDir = "Assets/_Project/Data/SRPG/Units";
    private const string SkillDir = "Assets/_Project/Data/SRPG/Skills";
    private const string ScenePath = "Assets/Scenes/SrpgBattleTest.unity";
    private const string FontTtfPath = "Assets/FONT/GmarketSansTTF/GmarketSansTTFMedium.ttf";
    private const string FontSdfPath = "Assets/FONT/GmarketSansTTF/GmarketSansTTFMedium_SDF.asset";

    [MenuItem("ProjectCard/Setup SRPG 5x5 Battle Test Scene")]
    public static void BuildSrpgScene()
    {
        EnsureFolder("Assets/_Project/Data");
        EnsureFolder("Assets/_Project/Data/SRPG");
        EnsureFolder(UnitDir);
        EnsureFolder(SkillDir);
        EnsureFolder("Assets/Scenes");

        TMP_FontAsset font = LoadOrCreateKoreanFontAsset();

        List<UnitData> allies;
        List<UnitData> enemies;
        CreateDefaultUnitsAndSkills(out allies, out enemies);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildSrpgHierarchy(font, allies, enemies);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[ProjectSRPG] 5x5 SRPG 전투 테스트 씬 및 4인 파티/적 데이터 생성 완료: " + ScenePath);
    }

    private static void CreateDefaultUnitsAndSkills(out List<UnitData> allies, out List<UnitData> enemies)
    {
        SkillData barrier = CreateOrUpdateSkill("Skill_Barrier", "barrier", "방벽 전개", "자신에게 실드 12 획득",
            SkillEffectType.GainShield, SkillTargetType.Self, StatusType.Overclock, 12, 0, 0, 0, 2);
        SkillData heavyStrike = CreateOrUpdateSkill("Skill_HeavyStrike", "heavy_strike", "강타", "인접 적에게 강력한 피해 20",
            SkillEffectType.Damage, SkillTargetType.Enemy, StatusType.Exposed, 20, 1, 1, 0, 2);
        SkillData crossBomb = CreateOrUpdateSkill("Skill_CrossBomb", "cross_bomb", "십자 포격", "사거리 1~3 십자 범위 피해 12",
            SkillEffectType.Damage, SkillTargetType.Enemy, StatusType.Exposed, 12, 1, 3, 1, 3);
        SkillData heal = CreateOrUpdateSkill("Skill_Heal", "heal", "응급 치유", "사거리 0~2 아군 HP 18 회복",
            SkillEffectType.Heal, SkillTargetType.Ally, StatusType.Overclock, 18, 0, 2, 0, 2);
        SkillData exposeShot = CreateOrUpdateSkill("Skill_Expose", "expose_shot", "취약 분석", "사거리 1~3 적에게 취약 2 부여",
            SkillEffectType.Debuff, SkillTargetType.Enemy, StatusType.Exposed, 2, 1, 3, 0, 2);

        UnitData vanguard = CreateOrUpdateUnit("Ally_Vanguard", "ally_vanguard", "뱅가드", "탱커", TeamSide.Ally, 55, 10, 4, 9, 2, 1, barrier);
        UnitData striker = CreateOrUpdateUnit("Ally_Striker", "ally_striker", "스트라이커", "근딜", TeamSide.Ally, 42, 14, 2, 12, 3, 1, heavyStrike);
        UnitData sniper = CreateOrUpdateUnit("Ally_Sniper", "ally_sniper", "스나이퍼", "원딜", TeamSide.Ally, 34, 13, 1, 14, 2, 3, crossBomb, exposeShot);
        UnitData medic = CreateOrUpdateUnit("Ally_Medic", "ally_medic", "메딕", "힐러", TeamSide.Ally, 36, 8, 2, 11, 2, 2, heal);

        UnitData drone = CreateOrUpdateUnit("Enemy_Drone", "enemy_drone", "경비 드론", "정찰", TeamSide.Enemy, 28, 10, 1, 13, 2, 2);
        UnitData bot = CreateOrUpdateUnit("Enemy_Bot", "enemy_bot", "강습 봇", "근접", TeamSide.Enemy, 38, 13, 2, 10, 2, 1);
        UnitData turret = CreateOrUpdateUnit("Enemy_Turret", "enemy_turret", "해킹 터렛", "원거리", TeamSide.Enemy, 26, 11, 1, 8, 1, 3);
        UnitData sentinel = CreateOrUpdateUnit("Enemy_Sentinel", "enemy_sentinel", "센티넬", "중장갑", TeamSide.Enemy, 52, 14, 3, 7, 2, 1);

        allies = new List<UnitData> { vanguard, striker, sniper, medic };
        enemies = new List<UnitData> { drone, bot, turret, sentinel };
    }

    private static void BuildSrpgHierarchy(TMP_FontAsset font, List<UnitData> allies, List<UnitData> enemies)
    {
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.06f, 0.11f, 1f);
        cam.orthographic = true;

        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<InputSystemUIInputModule>();

        GameObject canvasObj = new GameObject("SrpgCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform root = canvasObj.GetComponent<RectTransform>();
        CreatePanel("Background", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.11f, 1f));

        RectTransform safeRoot = CreatePanel("SafeAreaRoot", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
        safeRoot.gameObject.AddComponent<SafeAreaFitter>();

        // --- 전투 화면 전체 컨테이너 (BattleRoot) ---
        RectTransform battleRoot = CreatePanel("BattleRoot", safeRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));

        // --- 상단 SPD 턴 순서 바 ---
        RectTransform topBar = CreatePanel("TopTurnBar", battleRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -84f), Vector2.zero, new Color(0.07f, 0.10f, 0.17f, 0.96f));
        TMP_Text roundText = CreateText("RoundText", topBar, font, "ROUND 1", 24, TextAlignmentOptions.Left, new Color(1f, 0.82f, 0.2f, 1f));
        roundText.rectTransform.anchoredPosition = new Vector2(-810f, 0f);
        roundText.rectTransform.sizeDelta = new Vector2(220f, 50f);

        TMP_Text turnOrderText = CreateText("TurnOrderText", topBar, font, "턴 순서", 20, TextAlignmentOptions.Left, new Color(0f, 0.9f, 1f, 1f));
        turnOrderText.rectTransform.anchoredPosition = new Vector2(20f, 0f);
        turnOrderText.rectTransform.sizeDelta = new Vector2(1380f, 50f);

        Button muteBtn = CreateButton("MuteButton", topBar, font, "SFX ON", new Vector2(840f, 0f), new Vector2(140f, 52f), new Color(0.16f, 0.20f, 0.30f, 1f));
        TMP_Text muteText = muteBtn.GetComponentInChildren<TMP_Text>();
        muteText.fontSize = 18;

        // --- 좌측 정보 패널 ---
        RectTransform leftPanel = CreateAnchoredPanel("LeftInfoPanel", battleRoot, new Vector2(-660f, 20f), new Vector2(520f, 760f), new Color(0.06f, 0.09f, 0.15f, 0.95f));
        TMP_Text activeUnitInfo = CreateText("ActiveUnitInfoText", leftPanel, font, "유닛 정보", 22, TextAlignmentOptions.TopLeft, Color.white);
        activeUnitInfo.rectTransform.anchoredPosition = new Vector2(0f, 240f);
        activeUnitInfo.rectTransform.sizeDelta = new Vector2(460f, 220f);

        TMP_Text partyStatus = CreateText("PartyStatusText", leftPanel, font, "아군 4인 파티", 20, TextAlignmentOptions.TopLeft, new Color(0.75f, 0.90f, 1f, 1f));
        partyStatus.rectTransform.anchoredPosition = new Vector2(0f, -20f);
        partyStatus.rectTransform.sizeDelta = new Vector2(460f, 220f);

        TMP_Text battleLog = CreateText("BattleLogText", leftPanel, font, "", 17, TextAlignmentOptions.TopLeft, new Color(0.78f, 0.82f, 0.88f, 1f));
        battleLog.rectTransform.anchoredPosition = new Vector2(0f, -250f);
        battleLog.rectTransform.sizeDelta = new Vector2(460f, 180f);

        // --- 중앙/우측 5x5 전술 타일 보드 ---
        RectTransform boardPanel = CreateAnchoredPanel("GridBoard5x5", battleRoot, new Vector2(260f, 35f), new Vector2(740f, 740f), new Color(0.05f, 0.07f, 0.12f, 1f));
        GridLayoutGroup grid = boardPanel.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(136f, 136f);
        grid.spacing = new Vector2(10f, 10f);
        grid.padding = new RectOffset(10, 10, 10, 10);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;

        List<GridTileView> tileViews = new List<GridTileView>();
        for (int i = 0; i < 25; i++)
        {
            tileViews.Add(CreateGridTile("Tile_" + i, boardPanel, font));
        }

        // --- 하단 커맨드 바 ---
        RectTransform bottomBar = CreatePanel("BottomCommandBar", battleRoot, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 115f), new Color(0.06f, 0.09f, 0.15f, 0.96f));
        Button moveBtn = CreateButton("MoveButton", bottomBar, font, "이동", new Vector2(-570f, 0f), new Vector2(180f, 72f), new Color(0.05f, 0.52f, 0.78f, 1f));
        Button undoMoveBtn = CreateButton("UndoMoveButton", bottomBar, font, "이동 취소", new Vector2(-370f, 0f), new Vector2(180f, 72f), new Color(0.76f, 0.50f, 0.12f, 1f));
        Button attackBtn = CreateButton("AttackButton", bottomBar, font, "기본 공격", new Vector2(-165f, 0f), new Vector2(190f, 72f), new Color(0.84f, 0.22f, 0.34f, 1f));
        Button skill1Btn = CreateButton("Skill1Button", bottomBar, font, "스킬 1", new Vector2(50f, 0f), new Vector2(195f, 72f), new Color(0.42f, 0.24f, 0.72f, 1f));
        Button skill2Btn = CreateButton("Skill2Button", bottomBar, font, "스킬 2", new Vector2(265f, 0f), new Vector2(195f, 72f), new Color(0.42f, 0.24f, 0.72f, 1f));
        Button waitBtn = CreateButton("WaitButton", bottomBar, font, "대기 (턴 종료)", new Vector2(505f, 0f), new Vector2(235f, 72f), new Color(0.28f, 0.32f, 0.40f, 1f));

        // --- 결과 팝업 ---
        RectTransform resultPanel = CreatePanel("ResultPanel", battleRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.82f));
        RectTransform resultBox = CreateAnchoredPanel("ResultBox", resultPanel, Vector2.zero, new Vector2(560f, 320f), new Color(0.08f, 0.12f, 0.20f, 1f));
        TMP_Text resultTitle = CreateText("ResultTitleText", resultBox, font, "전투 승리!", 46, TextAlignmentOptions.Center, new Color(0f, 0.95f, 1f, 1f));
        resultTitle.rectTransform.anchoredPosition = new Vector2(0f, 60f);
        resultTitle.rectTransform.sizeDelta = new Vector2(500f, 80f);
        Button restartBtn = CreateButton("RestartButton", resultBox, font, "필드로 복귀", new Vector2(0f, -65f), new Vector2(240f, 74f), new Color(0f, 0.68f, 0.86f, 1f));
        resultPanel.gameObject.SetActive(false);

        // --- 필드 탐색 화면 (FieldRoot: 이동 → 접촉/발각 시 5x5 전투 진입) ---
        RectTransform fieldRoot = CreatePanel("FieldRoot", safeRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.09f, 1f));

        RectTransform fieldTop = CreatePanel("FieldTopHint", fieldRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -74f), Vector2.zero, new Color(0.07f, 0.10f, 0.17f, 0.96f));
        TMP_Text fieldHint = CreateText("FieldHintText", fieldTop, font, "WASD / 화살표 / 화면 클릭으로 이동", 22, TextAlignmentOptions.Center, new Color(0f, 0.92f, 1f, 1f));
        StretchFull(fieldHint.rectTransform);

        RectTransform fieldArea = CreateAnchoredPanel("FieldArea", fieldRoot, new Vector2(0f, -35f), new Vector2(1680f, 820f), new Color(0.05f, 0.08f, 0.14f, 1f));

        // 플레이어 캐릭터 마커
        RectTransform playerMarker = CreateAnchoredPanel("PlayerFieldUnit", fieldArea, new Vector2(-620f, 0f), new Vector2(72f, 72f), new Color(0f, 0.82f, 1f, 1f));
        TMP_Text playerLbl = CreateText("Label", playerMarker, font, "아군", 18, TextAlignmentOptions.Center, Color.white);
        StretchFull(playerLbl.rectTransform);

        // 순찰 적 분대 1 (경비 드론 + 강습 봇)
        RectTransform patrol1Rect;
        RectTransform patrol1Cone;
        CreateFieldPatrolVisual("FieldPatrol_1", fieldArea, font, "정찰 분대 A", new Vector2(-80f, 180f), out patrol1Rect, out patrol1Cone);

        // 순찰 적 분대 2 (해킹 터렛 + 센티넬 + 드론 + 봇)
        RectTransform patrol2Rect;
        RectTransform patrol2Cone;
        CreateFieldPatrolVisual("FieldPatrol_2", fieldArea, font, "정예 분대 B", new Vector2(460f, -160f), out patrol2Rect, out patrol2Cone);

        // 발각 경고 배너
        RectTransform alertBanner = CreateAnchoredPanel("AlertBanner", fieldRoot, Vector2.zero, new Vector2(680f, 180f), new Color(0.75f, 0.12f, 0.22f, 0.96f));
        TMP_Text alertText = CreateText("AlertBannerText", alertBanner, font, "적에게 발각됨!", 34, TextAlignmentOptions.Center, Color.white);
        StretchFull(alertText.rectTransform);
        alertBanner.gameObject.SetActive(false);

        // --- 오디오 & 컨트롤러 연결 ---
        GameObject audioObj = new GameObject("BattleAudioManager");
        BattleAudioManager audioMgr = audioObj.AddComponent<BattleAudioManager>();

        GameObject ctrlObj = new GameObject("SrpgBattleSceneController");
        SrpgBattleSceneController ctrl = ctrlObj.AddComponent<SrpgBattleSceneController>();
        ctrl.AllyPartyData = allies;
        ctrl.EnemyEncounterData = enemies;
        ctrl.StartBattleAutomatically = false;
        ctrl.RoundText = roundText;
        ctrl.TurnOrderText = turnOrderText;
        ctrl.MuteButton = muteBtn;
        ctrl.MuteButtonText = muteText;
        ctrl.TileViews = tileViews;
        ctrl.UiFont = font;
        ctrl.ActiveUnitInfoText = activeUnitInfo;
        ctrl.PartyStatusText = partyStatus;
        ctrl.BattleLogText = battleLog;
        ctrl.MoveButton = moveBtn;
        ctrl.UndoMoveButton = undoMoveBtn;
        ctrl.AttackButton = attackBtn;
        ctrl.Skill1Button = skill1Btn;
        ctrl.Skill1ButtonText = skill1Btn.GetComponentInChildren<TMP_Text>();
        ctrl.Skill2Button = skill2Btn;
        ctrl.Skill2ButtonText = skill2Btn.GetComponentInChildren<TMP_Text>();
        ctrl.WaitButton = waitBtn;
        ctrl.ResultPanel = resultPanel.gameObject;
        ctrl.ResultTitleText = resultTitle;
        ctrl.RestartButton = restartBtn;
        ctrl.AudioManager = audioMgr;

        // 필드 탐색 컨트롤러 연결
        GameObject fieldCtrlObj = new GameObject("FieldExplorationController");
        FieldExplorationController fieldCtrl = fieldCtrlObj.AddComponent<FieldExplorationController>();
        fieldCtrl.FieldRoot = fieldRoot.gameObject;
        fieldCtrl.BattleRoot = battleRoot.gameObject;
        fieldCtrl.BattleController = ctrl;
        fieldCtrl.AudioManager = audioMgr;
        fieldCtrl.FieldAreaRect = fieldArea;
        fieldCtrl.PlayerRect = playerMarker;
        fieldCtrl.FieldHintText = fieldHint;
        fieldCtrl.AlertBanner = alertBanner.gameObject;
        fieldCtrl.AlertBannerText = alertText;
        fieldCtrl.Patrols = new List<FieldEnemyPatrol>
        {
            new FieldEnemyPatrol
            {
                PatrolName = "정찰 분대 A",
                EnemyRect = patrol1Rect,
                VisionConeRect = patrol1Cone,
                PointA = new Vector2(-80f, 220f),
                PointB = new Vector2(-80f, -220f),
                PatrolSpeed = 120f,
                EncounterEnemies = new List<UnitData> { enemies[0], enemies[1] }
            },
            new FieldEnemyPatrol
            {
                PatrolName = "정예 분대 B",
                EnemyRect = patrol2Rect,
                VisionConeRect = patrol2Cone,
                PointA = new Vector2(460f, -200f),
                PointB = new Vector2(200f, 180f),
                PatrolSpeed = 140f,
                EncounterEnemies = new List<UnitData>(enemies)
            }
        };

        battleRoot.gameObject.SetActive(false);
    }

    private static void CreateFieldPatrolVisual(string name, RectTransform parent, TMP_FontAsset font, string label, Vector2 startPos, out RectTransform enemyRect, out RectTransform coneRect)
    {
        enemyRect = CreateAnchoredPanel(name, parent, startPos, new Vector2(76f, 76f), new Color(0.90f, 0.22f, 0.34f, 1f));

        // 전방 시야 표시 바 (이동 방향으로 회전)
        GameObject coneObj = new GameObject("VisionCone");
        coneObj.transform.SetParent(enemyRect, false);
        coneRect = coneObj.AddComponent<RectTransform>();
        coneRect.anchorMin = new Vector2(0.5f, 0.5f);
        coneRect.anchorMax = new Vector2(0.5f, 0.5f);
        coneRect.pivot = new Vector2(0f, 0.5f);
        coneRect.anchoredPosition = Vector2.zero;
        coneRect.sizeDelta = new Vector2(220f, 110f);
        coneRect.SetAsFirstSibling();
        Image coneImg = coneObj.AddComponent<Image>();
        coneImg.color = new Color(1f, 0.35f, 0.25f, 0.24f);
        coneImg.raycastTarget = false;

        TMP_Text txt = CreateText("Label", enemyRect, font, label, 15, TextAlignmentOptions.Center, Color.white);
        txt.rectTransform.anchoredPosition = new Vector2(0f, 52f);
        txt.rectTransform.sizeDelta = new Vector2(180f, 30f);
    }

    private static GridTileView CreateGridTile(string name, RectTransform parent, TMP_FontAsset font)
    {
        RectTransform tileRect = CreateAnchoredPanel(name, parent, Vector2.zero, new Vector2(136f, 136f), new Color(0.08f, 0.11f, 0.18f, 1f));
        GridTileView view = tileRect.gameObject.AddComponent<GridTileView>();
        view.TileBgImage = tileRect.GetComponent<Image>();

        RectTransform hl = CreatePanel("HighlightOverlay", tileRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0.7f, 1f, 0.3f));
        Image hlImg = hl.GetComponent<Image>();
        hlImg.raycastTarget = false;
        hlImg.enabled = false;
        view.HighlightOverlayImage = hlImg;

        RectTransform border = CreatePanel("ActiveBorder", tileRect, Vector2.zero, Vector2.one, new Vector2(-3f, -3f), new Vector2(3f, 3f), new Color(1f, 0.85f, 0.15f, 0.9f));
        border.SetAsFirstSibling();
        Image borderImg = border.GetComponent<Image>();
        borderImg.raycastTarget = false;
        borderImg.enabled = false;
        view.ActiveBorderImage = borderImg;

        TMP_Text terrainLbl = CreateText("TerrainLabel", tileRect, font, "", 16, TextAlignmentOptions.Center, new Color(0.65f, 0.85f, 0.88f, 0.9f));
        StretchFull(terrainLbl.rectTransform);
        view.TerrainLabel = terrainLbl;

        // 유닛 표시 영역
        RectTransform unitRoot = CreatePanel("UnitRoot", tileRect, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f), new Color(0f, 0f, 0f, 0f));
        unitRoot.GetComponent<Image>().raycastTarget = false;
        view.UnitRoot = unitRoot.gameObject;

        RectTransform badge = CreateAnchoredPanel("UnitBadge", unitRoot, new Vector2(0f, 16f), new Vector2(104f, 66f), new Color(0.05f, 0.65f, 0.92f, 0.95f));
        badge.GetComponent<Image>().raycastTarget = false;
        view.UnitBadgeImage = badge.GetComponent<Image>();

        TMP_Text nameTxt = CreateText("UnitNameText", badge, font, "유닛", 18, TextAlignmentOptions.Center, Color.white);
        StretchFull(nameTxt.rectTransform);
        view.UnitNameText = nameTxt;

        RectTransform hpBg = CreateAnchoredPanel("HpBarBg", unitRoot, new Vector2(0f, -36f), new Vector2(108f, 22f), new Color(0.14f, 0.16f, 0.22f, 1f));
        hpBg.GetComponent<Image>().raycastTarget = false;
        RectTransform hpFillRect = CreatePanel("HpFill", hpBg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.18f, 0.88f, 0.48f, 1f));
        hpFillRect.GetComponent<Image>().raycastTarget = false;
        view.HpFillImage = hpFillRect.GetComponent<Image>();

        TMP_Text hpTxt = CreateText("HpText", hpBg, font, "40/40", 14, TextAlignmentOptions.Center, Color.white);
        StretchFull(hpTxt.rectTransform);
        view.HpText = hpTxt;

        return view;
    }

    private static SkillData CreateOrUpdateSkill(string fileName, string id, string name, string desc, SkillEffectType effect, SkillTargetType target, StatusType status, int power, int minR, int maxR, int radius, int cd)
    {
        string path = SkillDir + "/" + fileName + ".asset";
        SkillData asset = AssetDatabase.LoadAssetAtPath<SkillData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<SkillData>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.SkillId = id;
        asset.SkillName = name;
        asset.Description = desc;
        asset.EffectType = effect;
        asset.TargetType = target;
        asset.StatusType = status;
        asset.Power = power;
        asset.MinRange = minR;
        asset.MaxRange = maxR;
        asset.AreaRadius = radius;
        asset.CooldownTurns = cd;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static UnitData CreateOrUpdateUnit(string fileName, string id, string name, string cls, TeamSide team, int hp, int atk, int def, int spd, int mov, int rng, params SkillData[] skills)
    {
        string path = UnitDir + "/" + fileName + ".asset";
        UnitData asset = AssetDatabase.LoadAssetAtPath<UnitData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<UnitData>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.UnitId = id;
        asset.UnitName = name;
        asset.ClassName = cls;
        asset.Team = team;
        asset.MaxHp = hp;
        asset.Attack = atk;
        asset.Defense = def;
        asset.Speed = spd;
        asset.MoveRange = mov;
        asset.AttackRange = rng;
        asset.Skills = new List<SkillData>(skills);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static TMP_FontAsset LoadOrCreateKoreanFontAsset()
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontSdfPath);
        if (existing != null) return existing;
        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(FontTtfPath);
        if (sourceFont == null) return TMP_Settings.defaultFontAsset;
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
        Button btn = rect.gameObject.AddComponent<Button>();
        TMP_Text text = CreateText("Label", rect, font, label, 22, TextAlignmentOptions.Center, Color.white);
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
