using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 메뉴 한 번 클릭으로 Step 3 테스트 카드 5종, 테스트 적 2종, 한글 TMP 폰트, 1920x1080 전투 씬을 자동 구성하는 에디터 툴
public static class BattleTestSceneBuilder
{
    private const string CardDataDir = "Assets/_Project/Data/Cards";
    private const string EnemyDataDir = "Assets/_Project/Data/Enemies";
    private const string ScenePath = "Assets/Scenes/BattleTest.unity";
    private const string FontTtfPath = "Assets/FONT/GmarketSansTTF/GmarketSansTTFMedium.ttf";
    private const string FontSdfPath = "Assets/FONT/GmarketSansTTF/GmarketSansTTFMedium_SDF.asset";

    [MenuItem("ProjectCard/Setup Step 3 Battle Test Scene")]
    public static void BuildAll()
    {
        EnsureFolder("Assets/_Project/Data");
        EnsureFolder(CardDataDir);
        EnsureFolder(EnemyDataDir);
        EnsureFolder("Assets/Scenes");

        TMP_FontAsset fontAsset = LoadOrCreateKoreanFontAsset();
        List<CardData> starterDeck = CreateTestCardAssets();
        List<EnemyData> enemies = CreateTestEnemyAssets();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildBattleSceneHierarchy(fontAsset, starterDeck, enemies);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[ProjectCard] Step 3 전투 테스트 씬 및 테스트 에셋 생성 완료: " + ScenePath);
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
            if (created.atlasTexture != null)
            {
                AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
            }
            if (created.material != null)
            {
                AssetDatabase.AddObjectToAsset(created.material, created);
            }
            EditorUtility.SetDirty(created);
            return created;
        }

        return TMP_Settings.defaultFontAsset;
    }

    private static List<CardData> CreateTestCardAssets()
    {
        CardData pulse = CreateOrUpdateCard("PulseShot", "pulse_shot", "펄스 사격", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Starter, 1, false,
            "대상에게 피해 6",
            new CardEffects { EffectType = CardEffectType.Damage, Amount = 6, RepeatCount = 1 });

        CardData firewall = CreateOrUpdateCard("Firewall", "firewall", "방화벽", CardType.Skill, CardTargetType.Self, CardRarity.Starter, 1, false,
            "실드 5 획득",
            new CardEffects { EffectType = CardEffectType.GetShield, Amount = 5, RepeatCount = 1 });

        CardData breach = CreateOrUpdateCard("SystemBreach", "system_breach", "시스템 침투", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Starter, 1, false,
            "대상에게 피해 4, 취약 2 부여",
            new CardEffects { EffectType = CardEffectType.Damage, Amount = 4, RepeatCount = 1 },
            new CardEffects { EffectType = CardEffectType.DeBuff, StatusType = StatusType.Exposed, Amount = 2, RepeatCount = 1 });

        CardData rapid = CreateOrUpdateCard("RapidFire", "rapid_fire", "연속 사격", CardType.Attack, CardTargetType.SingleEnemy, CardRarity.Normal, 1, false,
            "대상에게 피해 4 x 2회",
            new CardEffects { EffectType = CardEffectType.Damage, Amount = 4, RepeatCount = 2 });

        CardData trojan = CreateOrUpdateCard("TrojanHorse", "trojan_horse", "트로이 목마", CardType.Skill, CardTargetType.SingleEnemy, CardRarity.Normal, 1, false,
            "대상에게 바이러스 4 부여",
            new CardEffects { EffectType = CardEffectType.DeBuff, StatusType = StatusType.Virus, Amount = 4, RepeatCount = 1 });

        List<CardData> starterDeck = new List<CardData>();
        for (int i = 0; i < 4; i++) starterDeck.Add(pulse);
        for (int i = 0; i < 3; i++) starterDeck.Add(firewall);
        starterDeck.Add(breach);
        starterDeck.Add(rapid);
        starterDeck.Add(trojan);
        return starterDeck;
    }

    private static List<EnemyData> CreateTestEnemyAssets()
    {
        EnemyData drone = CreateOrUpdateEnemy("GuardDrone", "guard_drone", "경비 드론", EnemyTier.Normal, 26, 20, new List<EnemyActionData>
        {
            new EnemyActionData
            {
                ActionName = "레이저 사격",
                IntentType = EnemyIntentType.Attack,
                Effects = new List<CardEffects>
                {
                    new CardEffects { EffectType = CardEffectType.Damage, Amount = 7, RepeatCount = 1 }
                }
            },
            new EnemyActionData
            {
                ActionName = "방어 전개",
                IntentType = EnemyIntentType.Defend,
                Effects = new List<CardEffects>
                {
                    new CardEffects { EffectType = CardEffectType.GetShield, Amount = 6, RepeatCount = 1 }
                }
            }
        });

        EnemyData bot = CreateOrUpdateEnemy("AssaultBot", "assault_bot", "강습 봇", EnemyTier.Normal, 34, 25, new List<EnemyActionData>
        {
            new EnemyActionData
            {
                ActionName = "강습 타격",
                IntentType = EnemyIntentType.Attack,
                Effects = new List<CardEffects>
                {
                    new CardEffects { EffectType = CardEffectType.Damage, Amount = 9, RepeatCount = 1 }
                }
            },
            new EnemyActionData
            {
                ActionName = "연속 포격",
                IntentType = EnemyIntentType.Attack,
                Effects = new List<CardEffects>
                {
                    new CardEffects { EffectType = CardEffectType.Damage, Amount = 5, RepeatCount = 2 }
                }
            },
            new EnemyActionData
            {
                ActionName = "출력 증폭",
                IntentType = EnemyIntentType.Buff,
                Effects = new List<CardEffects>
                {
                    new CardEffects { EffectType = CardEffectType.Buff, StatusType = StatusType.Overclock, Amount = 1, RepeatCount = 1 }
                }
            }
        });

        return new List<EnemyData> { drone, bot };
    }

    private static void BuildBattleSceneHierarchy(TMP_FontAsset font, List<CardData> starterDeck, List<EnemyData> enemies)
    {
        // 메인 카메라
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.06f, 0.11f, 1f);
        cam.orthographic = true;

        // EventSystem (New Input System 대응)
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<InputSystemUIInputModule>();

        // 1920x1080 가로 캔버스
        GameObject canvasObj = new GameObject("BattleCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();

        // 배경 패널
        CreatePanel("Background", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.11f, 1f));

        // 상단 HUD 바
        RectTransform topBar = CreatePanel("TopHUD", canvasRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -90f), Vector2.zero, new Color(0.07f, 0.10f, 0.17f, 0.95f));
        TMP_Text turnText = CreateText("TurnText", topBar, font, "TURN 1", 34, TextAlignmentOptions.Center, new Color(0f, 0.9f, 1f, 1f));
        StretchFull(turnText.rectTransform);

        // 중앙 전장: 플레이어(좌) & 적 2체(우)
        CombatantView playerView = CreateCombatantPanel("PlayerView", canvasRect, font, new Vector2(-560f, 120f), false);
        CombatantView enemyView1 = CreateCombatantPanel("EnemyView_1", canvasRect, font, new Vector2(320f, 120f), true);
        CombatantView enemyView2 = CreateCombatantPanel("EnemyView_2", canvasRect, font, new Vector2(660f, 120f), true);

        // 하단 조작 영역
        RectTransform bottomBar = CreatePanel("BottomControlBar", canvasRect, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 360f), new Color(0.05f, 0.08f, 0.14f, 0.92f));

        // 좌측 하단: 에너지 & 드로우 카운트
        RectTransform energyPanel = CreateAnchoredPanel("EnergyPanel", bottomBar, new Vector2(-810f, 30f), new Vector2(180f, 120f), new Color(0.08f, 0.16f, 0.28f, 1f));
        TMP_Text energyText = CreateText("EnergyText", energyPanel, font, "3 / 3", 40, TextAlignmentOptions.Center, new Color(0f, 0.92f, 1f, 1f));
        StretchFull(energyText.rectTransform);

        TMP_Text drawText = CreateText("DrawPileText", bottomBar, font, "DRAW 0", 24, TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 0.95f, 1f));
        drawText.rectTransform.anchoredPosition = new Vector2(-810f, -80f);
        drawText.rectTransform.sizeDelta = new Vector2(200f, 45f);

        // 우측 하단: 턴 종료 버튼 & 폐기 카운트
        Button endTurnBtn = CreateButton("EndTurnButton", bottomBar, font, "턴 종료", new Vector2(810f, 30f), new Vector2(200f, 90f), new Color(0.95f, 0.25f, 0.45f, 1f));
        TMP_Text discardText = CreateText("DiscardPileText", bottomBar, font, "DISCARD 0", 24, TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 0.95f, 1f));
        discardText.rectTransform.anchoredPosition = new Vector2(810f, -80f);
        discardText.rectTransform.sizeDelta = new Vector2(200f, 45f);

        // 중앙 하단: 손패 컨테이너 + 카드 템플릿(비활성)
        RectTransform handContainer = CreateAnchoredPanel("HandContainer", bottomBar, new Vector2(0f, 0f), new Vector2(1280f, 300f), new Color(0f, 0f, 0f, 0f));
        HandView handView = handContainer.gameObject.AddComponent<HandView>();
        handView.CardContainer = handContainer;
        handView.CardPrefab = CreateCardTemplate("CardTemplate", handContainer, font);
        handView.CardPrefab.gameObject.SetActive(false);

        // 결과 팝업 (초기 비활성)
        RectTransform resultPanel = CreatePanel("ResultPanel", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.8f));
        RectTransform resultBox = CreateAnchoredPanel("ResultBox", resultPanel, Vector2.zero, new Vector2(560f, 320f), new Color(0.08f, 0.12f, 0.20f, 1f));
        TMP_Text resultTitle = CreateText("ResultTitleText", resultBox, font, "전투 승리!", 46, TextAlignmentOptions.Center, new Color(0f, 0.95f, 1f, 1f));
        resultTitle.rectTransform.anchoredPosition = new Vector2(0f, 60f);
        resultTitle.rectTransform.sizeDelta = new Vector2(500f, 80f);
        Button restartBtn = CreateButton("RestartButton", resultBox, font, "다시 도전", new Vector2(0f, -65f), new Vector2(240f, 75f), new Color(0f, 0.72f, 0.88f, 1f));
        resultPanel.gameObject.SetActive(false);

        // BattleSceneController 연결
        GameObject controllerObj = new GameObject("BattleSceneController");
        BattleSceneController controller = controllerObj.AddComponent<BattleSceneController>();
        controller.StarterDeckCards = starterDeck;
        controller.EncounterEnemies = enemies;
        controller.PlayerView = playerView;
        controller.EnemyViews = new List<CombatantView> { enemyView1, enemyView2 };
        controller.HandView = handView;
        controller.TurnText = turnText;
        controller.EnergyText = energyText;
        controller.DrawPileText = drawText;
        controller.DiscardPileText = discardText;
        controller.EndTurnButton = endTurnBtn;
        controller.ResultPanel = resultPanel.gameObject;
        controller.ResultTitleText = resultTitle;
        controller.RestartButton = restartBtn;
    }

    private static CombatantView CreateCombatantPanel(string name, RectTransform parent, TMP_FontAsset font, Vector2 position, bool isEnemy)
    {
        RectTransform root = CreateAnchoredPanel(name, parent, position, new Vector2(280f, 340f), new Color(0.07f, 0.10f, 0.17f, 0.92f));
        CombatantView view = root.gameObject.AddComponent<CombatantView>();

        // 타겟 조준 테두리
        RectTransform outlineRect = CreatePanel("TargetOutline", root, Vector2.zero, Vector2.one, new Vector2(-6f, -6f), new Vector2(6f, 6f), new Color(1f, 0.82f, 0.15f, 0.85f));
        outlineRect.SetAsFirstSibling();
        Image outlineImg = outlineRect.GetComponent<Image>();
        outlineImg.raycastTarget = false;
        outlineImg.enabled = false;
        view.TargetOutlineImage = outlineImg;

        // 적 의도 텍스트 (상단)
        TMP_Text intentText = CreateText("IntentText", root, font, isEnemy ? "공격 7" : "", 24, TextAlignmentOptions.Center, new Color(1f, 0.75f, 0.2f, 1f));
        intentText.rectTransform.anchoredPosition = new Vector2(0f, 195f);
        intentText.rectTransform.sizeDelta = new Vector2(280f, 40f);
        view.IntentText = intentText;

        // 캐릭터 바디 도형
        RectTransform bodyRect = CreateAnchoredPanel("Body", root, new Vector2(0f, 55f), new Vector2(150f, 150f), isEnemy ? new Color(0.85f, 0.2f, 0.35f, 1f) : new Color(0f, 0.78f, 0.95f, 1f));
        view.BodyImage = bodyRect.GetComponent<Image>();

        // 이름
        TMP_Text nameText = CreateText("NameText", root, font, name, 24, TextAlignmentOptions.Center, Color.white);
        nameText.rectTransform.anchoredPosition = new Vector2(0f, -45f);
        nameText.rectTransform.sizeDelta = new Vector2(260f, 36f);
        view.NameText = nameText;

        // HP 바 배경 & Fill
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

        // 실드 텍스트
        TMP_Text shieldText = CreateText("ShieldText", root, font, "", 20, TextAlignmentOptions.Center, new Color(0.25f, 0.88f, 1f, 1f));
        shieldText.rectTransform.anchoredPosition = new Vector2(0f, -122f);
        shieldText.rectTransform.sizeDelta = new Vector2(240f, 30f);
        view.ShieldText = shieldText;

        // 상태이상 텍스트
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

        // 코스트 배지
        RectTransform costBg = CreateAnchoredPanel("CostBadge", bgRect, new Vector2(-65f, 96f), new Vector2(44f, 44f), new Color(0.12f, 0.22f, 0.36f, 1f));
        TMP_Text costText = CreateText("CostText", costBg, font, "1", 26, TextAlignmentOptions.Center, new Color(0f, 0.95f, 1f, 1f));
        StretchFull(costText.rectTransform);
        cardView.CostText = costText;

        // 카드 이름
        TMP_Text nameText = CreateText("NameText", bgRect, font, "카드 이름", 20, TextAlignmentOptions.Center, Color.white);
        nameText.rectTransform.anchoredPosition = new Vector2(12f, 96f);
        nameText.rectTransform.sizeDelta = new Vector2(130f, 40f);
        cardView.NameText = nameText;

        // 카드 분류
        TMP_Text typeText = CreateText("TypeText", bgRect, font, "공격", 16, TextAlignmentOptions.Center, new Color(0.65f, 0.78f, 0.90f, 1f));
        typeText.rectTransform.anchoredPosition = new Vector2(0f, 52f);
        typeText.rectTransform.sizeDelta = new Vector2(160f, 26f);
        cardView.TypeText = typeText;

        // 설명 텍스트
        TMP_Text descText = CreateText("DescriptionText", bgRect, font, "카드 설명", 18, TextAlignmentOptions.Center, new Color(0.92f, 0.95f, 1f, 1f));
        descText.rectTransform.anchoredPosition = new Vector2(0f, -35f);
        descText.rectTransform.sizeDelta = new Vector2(164f, 130f);
        descText.textWrappingMode = TextWrappingModes.Normal;
        cardView.DescriptionText = descText;

        return cardView;
    }

    private static CardData CreateOrUpdateCard(string fileName, string id, string cardName, CardType type, CardTargetType target, CardRarity rarity, int cost, bool exhaust, string desc, params CardEffects[] effects)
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
        asset.Effects = new List<CardEffects>(effects);

        EditorUtility.SetDirty(asset);
        return asset;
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

        EditorUtility.SetDirty(asset);
        return asset;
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
        if (font != null)
        {
            text.font = font;
        }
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
        TMP_Text text = CreateText("Label", rect, font, label, 28, TextAlignmentOptions.Center, Color.white);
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
        string parent = path.Substring(0, slash);
        string folder = path.Substring(slash + 1);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
