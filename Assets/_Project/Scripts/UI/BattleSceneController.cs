using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Step 3 전투 테스트 씬 전체를 총괄하며 순수 C# 엔진(BattleManager, DeckManager)과 UI 뷰들을 단방향으로 연결
public class BattleSceneController : MonoBehaviour
{
    [Header("전투 설정")]
    public string PlayerName = "오퍼레이터";
    public int PlayerMaxHp = 70;
    public int MaxEnergy = 3;
    public int BaseDrawCount = 5;

    [Header("테스트 데이터 (비어있으면 기본 테스트 덱/적 자동 생성)")]
    public List<CardData> StarterDeckCards = new List<CardData>();
    public List<EnemyData> EncounterEnemies = new List<EnemyData>();

    [Header("UI 뷰 참조")]
    public CombatantView PlayerView;
    public List<CombatantView> EnemyViews = new List<CombatantView>();
    public HandView HandView;

    [Header("HUD 참조")]
    public TMP_Text TurnText;
    public TMP_Text EnergyText;
    public TMP_Text DrawPileText;
    public TMP_Text DiscardPileText;
    public Button EndTurnButton;

    [Header("결과 팝업 참조")]
    public GameObject ResultPanel;
    public TMP_Text ResultTitleText;
    public Button RestartButton;

    private BattleManager battleManager;
    private DeckManager deckManager;
    private BattleTargetSelector targetSelector;
    private List<ScriptableObject> runtimeFallbackAssets = new List<ScriptableObject>();

    private void Start()
    {
        if (EndTurnButton != null)
        {
            EndTurnButton.onClick.AddListener(HandleEndTurnClicked);
        }
        if (RestartButton != null)
        {
            RestartButton.onClick.AddListener(StartNewBattle);
        }

        StartNewBattle();
    }

    private void OnDestroy()
    {
        UnbindBattleEvents();

        if (EndTurnButton != null)
        {
            EndTurnButton.onClick.RemoveListener(HandleEndTurnClicked);
        }
        if (RestartButton != null)
        {
            RestartButton.onClick.RemoveListener(StartNewBattle);
        }

        CleanupFallbackAssets();
    }

    // 새 전투 시작 및 모든 UI 뷰 바인딩
    public void StartNewBattle()
    {
        UnbindBattleEvents();

        List<CardData> cardsToUse = StarterDeckCards != null && StarterDeckCards.Count > 0
            ? StarterDeckCards
            : CreateRuntimeFallbackDeck();

        List<EnemyData> enemiesToUse = EncounterEnemies != null && EncounterEnemies.Count > 0
            ? EncounterEnemies
            : CreateRuntimeFallbackEnemies();

        Combatant player = new Combatant(PlayerName, PlayerMaxHp);
        deckManager = new DeckManager(10);
        deckManager.InitializeMasterDeck(cardsToUse);

        battleManager = new BattleManager(MaxEnergy, BaseDrawCount, new System.Random());
        targetSelector = new BattleTargetSelector();

        battleManager.OnBattleStateChanged += HandleBattleStateChanged;
        battleManager.OnEnergyChanged += HandleEnergyChanged;
        battleManager.OnTurnStarted += HandleTurnStarted;
        deckManager.OnPilesChanged += RefreshPileCounters;
        targetSelector.OnTargetChanged += HandleTargetChanged;

        if (ResultPanel != null)
        {
            ResultPanel.SetActive(false);
        }

        battleManager.StartBattle(player, deckManager, enemiesToUse);
        targetSelector.Bind(battleManager);

        if (PlayerView != null)
        {
            PlayerView.Bind(battleManager.Player);
        }

        for (int i = 0; i < EnemyViews.Count; i++)
        {
            CombatantView view = EnemyViews[i];
            if (view == null) continue;

            if (i < battleManager.Enemies.Count)
            {
                view.gameObject.SetActive(true);
                view.Bind(battleManager.Enemies[i], battleManager.Player, HandleEnemyClicked);
            }
            else
            {
                view.gameObject.SetActive(false);
            }
        }

        if (HandView != null)
        {
            HandView.Bind(battleManager, deckManager, HandleCardDropped, HandleCardDragHoverEnemy);
        }

        HandleTargetChanged(targetSelector.GetSelectedTarget());
        HandleEnergyChanged(battleManager.CurrentEnergy, battleManager.MaxEnergy);
        HandleTurnStarted(battleManager.TurnNumber);
        RefreshPileCounters();
        HandleBattleStateChanged(battleManager.State);
    }

    private void HandleCardDropped(CardInstance card, EnemyUnit droppedEnemy)
    {
        if (targetSelector == null) return;

        // 단일 적 카드를 특정 적 위에 직접 드롭했다면 그 적을 타겟으로 지정 후 사용
        if (droppedEnemy != null)
        {
            targetSelector.SelectTarget(droppedEnemy);
        }

        targetSelector.TryPlayCardWithCurrentTarget(card);
    }

    private void HandleCardDragHoverEnemy(EnemyUnit hoveredEnemy)
    {
        if (targetSelector == null) return;

        // 드래그 중 적 위에 올리면 그 적을 미리 강조하고, 벗어나면 현재 선택된 타겟 강조로 복원
        EnemyUnit highlightTarget = hoveredEnemy != null ? hoveredEnemy : targetSelector.GetSelectedTarget();
        HandleTargetChanged(highlightTarget);
    }

    private void HandleEnemyClicked(EnemyUnit enemy)
    {
        if (targetSelector == null) return;
        targetSelector.SelectTarget(enemy);
    }

    private void HandleEndTurnClicked()
    {
        if (battleManager == null) return;
        battleManager.EndPlayerTurn();
        if (targetSelector != null)
        {
            targetSelector.EnsureValidTarget();
        }
    }

    private void HandleTargetChanged(EnemyUnit selected)
    {
        for (int i = 0; i < EnemyViews.Count; i++)
        {
            CombatantView view = EnemyViews[i];
            if (view != null && view.gameObject.activeSelf)
            {
                view.SetTargeted(selected != null && view.GetEnemyUnit() == selected);
            }
        }
    }

    private void HandleEnergyChanged(int current, int max)
    {
        if (EnergyText != null)
        {
            EnergyText.text = BattleUiFormatter.FormatEnergy(current, max);
        }
    }

    private void HandleTurnStarted(int turnNumber)
    {
        if (TurnText != null)
        {
            TurnText.text = "TURN " + turnNumber;
        }
    }

    private void RefreshPileCounters()
    {
        if (deckManager == null) return;

        if (DrawPileText != null)
        {
            DrawPileText.text = "DRAW " + deckManager.GetDrawPile().Count;
        }
        if (DiscardPileText != null)
        {
            DiscardPileText.text = "DISCARD " + deckManager.GetDiscardPile().Count;
        }
    }

    private void HandleBattleStateChanged(BattleState state)
    {
        if (EndTurnButton != null)
        {
            EndTurnButton.interactable = (state == BattleState.PlayerTurn);
        }

        if (ResultPanel != null)
        {
            bool ended = (state == BattleState.Victory || state == BattleState.Defeat);
            ResultPanel.SetActive(ended);

            if (ended && ResultTitleText != null)
            {
                ResultTitleText.text = state == BattleState.Victory ? "전투 승리!" : "전투 패배...";
            }
        }
    }

    private void UnbindBattleEvents()
    {
        if (battleManager != null)
        {
            battleManager.OnBattleStateChanged -= HandleBattleStateChanged;
            battleManager.OnEnergyChanged -= HandleEnergyChanged;
            battleManager.OnTurnStarted -= HandleTurnStarted;
        }
        if (deckManager != null)
        {
            deckManager.OnPilesChanged -= RefreshPileCounters;
        }
        if (targetSelector != null)
        {
            targetSelector.OnTargetChanged -= HandleTargetChanged;
        }
    }

    // 인스펙터에 에셋이 비어있을 때도 Play 즉시 테스트할 수 있도록 기본 카드 덱 생성
    private List<CardData> CreateRuntimeFallbackDeck()
    {
        CleanupFallbackAssets();

        CardData pulse = CreateFallbackCard("pulse_shot", "펄스 사격", CardType.Attack, CardTargetType.SingleEnemy, 1, "대상에게 피해 6",
            new CardEffects { EffectType = CardEffectType.Damage, Amount = 6, RepeatCount = 1 });
        CardData firewall = CreateFallbackCard("firewall", "방화벽", CardType.Skill, CardTargetType.Self, 1, "실드 5 획득",
            new CardEffects { EffectType = CardEffectType.GetShield, Amount = 5, RepeatCount = 1 });
        CardData breach = CreateFallbackCard("system_breach", "시스템 침투", CardType.Attack, CardTargetType.SingleEnemy, 1, "피해 4, 취약 2",
            new CardEffects { EffectType = CardEffectType.Damage, Amount = 4, RepeatCount = 1 },
            new CardEffects { EffectType = CardEffectType.DeBuff, StatusType = StatusType.Exposed, Amount = 2, RepeatCount = 1 });

        List<CardData> deck = new List<CardData>();
        for (int i = 0; i < 5; i++) deck.Add(pulse);
        for (int i = 0; i < 4; i++) deck.Add(firewall);
        deck.Add(breach);
        return deck;
    }

    private List<EnemyData> CreateRuntimeFallbackEnemies()
    {
        EnemyData drone = ScriptableObject.CreateInstance<EnemyData>();
        drone.EnemyId = "guard_drone";
        drone.EnemyName = "경비 드론";
        drone.MaxHp = 26;
        drone.CyclePatternsSequentially = true;
        drone.Actions = new List<EnemyActionData>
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
        };
        runtimeFallbackAssets.Add(drone);

        return new List<EnemyData> { drone };
    }

    private CardData CreateFallbackCard(string id, string cardName, CardType type, CardTargetType target, int cost, string desc, params CardEffects[] effects)
    {
        CardData card = ScriptableObject.CreateInstance<CardData>();
        card.CardID = id;
        card.CardName = cardName;
        card.CardType = type;
        card.TargetType = target;
        card.Cost = cost;
        card.Description = desc;
        card.Effects = new List<CardEffects>(effects);
        runtimeFallbackAssets.Add(card);
        return card;
    }

    private void CleanupFallbackAssets()
    {
        for (int i = 0; i < runtimeFallbackAssets.Count; i++)
        {
            if (runtimeFallbackAssets[i] != null)
            {
                Destroy(runtimeFallbackAssets[i]);
            }
        }
        runtimeFallbackAssets.Clear();
    }
}
