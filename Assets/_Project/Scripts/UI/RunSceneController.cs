using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 1막 미니 런(6스테이지) 전체의 UI 흐름(전투, 보상, 정비, 블랙마켓, 덱 보기, 결과)을 총괄하는 컨트롤러
public class RunSceneController : MonoBehaviour
{
    private enum DeckModalMode
    {
        ViewOnly,
        UpgradeCard,
        RemoveCard
    }

    [Header("런 기본 설정")]
    public string PlayerName = "오퍼레이터";
    public int PlayerMaxHp = 70;
    public int MaxEnergy = 3;
    public int BaseDrawCount = 5;
    public int StartingCredits = 40;

    [Header("런 데이터 (Act1RunSceneBuilder로 자동 연결됨)")]
    public List<CardData> StarterDeckCards = new List<CardData>();
    public List<CardData> RewardCardPool = new List<CardData>();
    public List<RunStageData> Act1Stages = new List<RunStageData>();

    [Header("상단 영구 HUD")]
    public TMP_Text StageHudText;
    public TMP_Text RunHpHudText;
    public TMP_Text CreditsHudText;
    public Button ViewDeckButton;
    public TMP_Text ViewDeckButtonText;

    [Header("전투 영역")]
    public GameObject BattleRoot;
    public CombatantView PlayerView;
    public List<CombatantView> EnemyViews = new List<CombatantView>();
    public HandView HandView;
    public TMP_Text TurnText;
    public TMP_Text EnergyText;
    public TMP_Text DrawPileText;
    public TMP_Text DiscardPileText;
    public Button EndTurnButton;

    [Header("전투 보상 패널")]
    public GameObject RewardPanel;
    public TMP_Text RewardCreditsText;
    public List<Button> RewardCardButtons = new List<Button>();
    public List<TMP_Text> RewardCardTexts = new List<TMP_Text>();
    public Button SkipRewardButton;

    [Header("정비(휴식) 패널")]
    public GameObject RestPanel;
    public Button RestHealButton;
    public TMP_Text RestHealButtonText;
    public Button RestUpgradeButton;

    [Header("블랙마켓(상점) 패널")]
    public GameObject ShopPanel;
    public List<Button> ShopOfferButtons = new List<Button>();
    public List<TMP_Text> ShopOfferTexts = new List<TMP_Text>();
    public Button ShopRemoveCardButton;
    public TMP_Text ShopRemoveCardText;
    public Button LeaveShopButton;

    [Header("덱 보기 / 카드 선택 모달")]
    public GameObject DeckModalPanel;
    public TMP_Text DeckModalTitleText;
    public RectTransform DeckModalContent;
    public Button DeckModalItemTemplate;
    public Button CloseDeckModalButton;

    [Header("런 종료(승리/패배) 패널")]
    public GameObject RunEndPanel;
    public TMP_Text RunEndTitleText;
    public TMP_Text RunEndSummaryText;
    public Button RestartRunButton;

    [Header("Step 5 오디오 매니저")]
    public BattleAudioManager AudioManager;

    [Header("Step 6 타이틀 & 이어하기 & 음소거")]
    public GameObject TitlePanel;
    public Button NewRunButton;
    public Button ContinueRunButton;
    public Button MuteButton;
    public TMP_Text MuteButtonText;
    public bool StartOnTitleScreen = true;

    private RunManager runManager;
    private BattleTargetSelector targetSelector;
    private List<Button> spawnedDeckModalItems = new List<Button>();

    private void Start()
    {
        BindStaticButtons();
        RefreshMuteButtonLabel();

        if (StartOnTitleScreen && TitlePanel != null)
        {
            ShowTitleScreen();
        }
        else
        {
            StartNewRun();
        }
    }

    private void OnDestroy()
    {
        UnbindRunEvents();
        UnbindStaticButtons();
    }

    // 타이틀 화면 표시 (저장 파일이 있으면 '이어하기' 버튼 활성화)
    public void ShowTitleScreen()
    {
        SetActiveSafe(TitlePanel, true);
        SetActiveSafe(BattleRoot, false);
        SetActiveSafe(RewardPanel, false);
        SetActiveSafe(RestPanel, false);
        SetActiveSafe(ShopPanel, false);
        SetActiveSafe(RunEndPanel, false);
        CloseDeckModal();

        if (ContinueRunButton != null)
        {
            ContinueRunButton.interactable = RunSaveService.HasValidSave(RunSaveService.GetDefaultSavePath());
        }
    }

    // 저장된 런 이어하기
    public void ContinueSavedRun()
    {
        RunSaveData save = RunSaveService.LoadFromFile(RunSaveService.GetDefaultSavePath());
        if (save == null)
        {
            StartNewRun();
            return;
        }

        if (AudioManager != null) AudioManager.PlayClick();
        SetActiveSafe(TitlePanel, false);

        UnbindRunEvents();
        CloseDeckModal();

        runManager = new RunManager(MaxEnergy, BaseDrawCount, new System.Random());
        targetSelector = new BattleTargetSelector();
        BindRunEvents();

        List<CardData> catalog = BuildAllCardCatalog();
        if (!runManager.ResumeSavedRun(save, catalog, RewardCardPool, Act1Stages))
        {
            StartNewRun();
            return;
        }

        SyncInitialHudAfterRunStart();
    }

    // 새 1막 미니 런 시작
    public void StartNewRun()
    {
        if (AudioManager != null) AudioManager.PlayClick();
        SetActiveSafe(TitlePanel, false);
        RunSaveService.DeleteSaveFile(RunSaveService.GetDefaultSavePath());

        UnbindRunEvents();
        CloseDeckModal();

        runManager = new RunManager(MaxEnergy, BaseDrawCount, new System.Random());
        targetSelector = new BattleTargetSelector();
        BindRunEvents();

        runManager.StartNewRun(PlayerName, PlayerMaxHp, StarterDeckCards, RewardCardPool, Act1Stages, StartingCredits);
        SyncInitialHudAfterRunStart();
    }

    private void BindRunEvents()
    {
        runManager.OnRunStateChanged += HandleRunStateChanged;
        runManager.OnCreditsChanged += HandleCreditsChanged;
        runManager.OnStageChanged += HandleStageChanged;
        runManager.OnShopUpdated += RefreshShopPanel;

        runManager.Battle.OnBattleStateChanged += HandleBattleStateChanged;
        runManager.Battle.OnEnergyChanged += HandleEnergyChanged;
        runManager.Battle.OnTurnStarted += HandleTurnStarted;
        targetSelector.OnTargetChanged += HandleTargetChanged;
    }

    private void SyncInitialHudAfterRunStart()
    {
        if (runManager.Player != null)
        {
            runManager.Player.OnHpChanged += HandlePlayerHpChanged;
            HandlePlayerHpChanged(runManager.Player.CurrentHp, runManager.Player.MaxHp);
        }

        if (runManager.Deck != null)
        {
            runManager.Deck.OnPilesChanged += RefreshDeckCounters;
            RefreshDeckCounters();
        }

        HandleCreditsChanged(runManager.Credits);
        HandleStageChanged(runManager.GetCurrentStage());
        HandleRunStateChanged(runManager.State);
    }

    private List<CardData> BuildAllCardCatalog()
    {
        List<CardData> catalog = new List<CardData>();
        if (StarterDeckCards != null)
        {
            for (int i = 0; i < StarterDeckCards.Count; i++)
            {
                if (StarterDeckCards[i] != null && !catalog.Contains(StarterDeckCards[i]))
                    catalog.Add(StarterDeckCards[i]);
            }
        }
        if (RewardCardPool != null)
        {
            for (int i = 0; i < RewardCardPool.Count; i++)
            {
                if (RewardCardPool[i] != null && !catalog.Contains(RewardCardPool[i]))
                    catalog.Add(RewardCardPool[i]);
            }
        }
        return catalog;
    }

    private void BindStaticButtons()
    {
        if (NewRunButton != null) NewRunButton.onClick.AddListener(StartNewRun);
        if (ContinueRunButton != null) ContinueRunButton.onClick.AddListener(ContinueSavedRun);
        if (MuteButton != null) MuteButton.onClick.AddListener(HandleMuteClicked);
        if (ViewDeckButton != null) ViewDeckButton.onClick.AddListener(OpenViewDeckModal);
        if (EndTurnButton != null) EndTurnButton.onClick.AddListener(HandleEndTurnClicked);
        if (SkipRewardButton != null) SkipRewardButton.onClick.AddListener(HandleSkipRewardClicked);
        if (RestHealButton != null) RestHealButton.onClick.AddListener(HandleRestHealClicked);
        if (RestUpgradeButton != null) RestUpgradeButton.onClick.AddListener(OpenUpgradeCardModal);
        if (ShopRemoveCardButton != null) ShopRemoveCardButton.onClick.AddListener(OpenRemoveCardModal);
        if (LeaveShopButton != null) LeaveShopButton.onClick.AddListener(HandleLeaveShopClicked);
        if (CloseDeckModalButton != null) CloseDeckModalButton.onClick.AddListener(CloseDeckModal);
        if (RestartRunButton != null) RestartRunButton.onClick.AddListener(StartNewRun);

        for (int i = 0; i < RewardCardButtons.Count; i++)
        {
            int capturedIndex = i;
            if (RewardCardButtons[i] != null)
            {
                RewardCardButtons[i].onClick.AddListener(() => HandleRewardCardClicked(capturedIndex));
            }
        }

        for (int i = 0; i < ShopOfferButtons.Count; i++)
        {
            int capturedIndex = i;
            if (ShopOfferButtons[i] != null)
            {
                ShopOfferButtons[i].onClick.AddListener(() => HandleShopOfferClicked(capturedIndex));
            }
        }
    }

    private void UnbindStaticButtons()
    {
        if (NewRunButton != null) NewRunButton.onClick.RemoveAllListeners();
        if (ContinueRunButton != null) ContinueRunButton.onClick.RemoveAllListeners();
        if (MuteButton != null) MuteButton.onClick.RemoveAllListeners();
        if (ViewDeckButton != null) ViewDeckButton.onClick.RemoveAllListeners();
        if (EndTurnButton != null) EndTurnButton.onClick.RemoveAllListeners();
        if (SkipRewardButton != null) SkipRewardButton.onClick.RemoveAllListeners();
        if (RestHealButton != null) RestHealButton.onClick.RemoveAllListeners();
        if (RestUpgradeButton != null) RestUpgradeButton.onClick.RemoveAllListeners();
        if (ShopRemoveCardButton != null) ShopRemoveCardButton.onClick.RemoveAllListeners();
        if (LeaveShopButton != null) LeaveShopButton.onClick.RemoveAllListeners();
        if (CloseDeckModalButton != null) CloseDeckModalButton.onClick.RemoveAllListeners();
        if (RestartRunButton != null) RestartRunButton.onClick.RemoveAllListeners();

        for (int i = 0; i < RewardCardButtons.Count; i++)
        {
            if (RewardCardButtons[i] != null) RewardCardButtons[i].onClick.RemoveAllListeners();
        }
        for (int i = 0; i < ShopOfferButtons.Count; i++)
        {
            if (ShopOfferButtons[i] != null) ShopOfferButtons[i].onClick.RemoveAllListeners();
        }
    }

    private void UnbindRunEvents()
    {
        if (runManager != null)
        {
            runManager.OnRunStateChanged -= HandleRunStateChanged;
            runManager.OnCreditsChanged -= HandleCreditsChanged;
            runManager.OnStageChanged -= HandleStageChanged;
            runManager.OnShopUpdated -= RefreshShopPanel;

            if (runManager.Battle != null)
            {
                runManager.Battle.OnBattleStateChanged -= HandleBattleStateChanged;
                runManager.Battle.OnEnergyChanged -= HandleEnergyChanged;
                runManager.Battle.OnTurnStarted -= HandleTurnStarted;
            }
            if (runManager.Player != null)
            {
                runManager.Player.OnHpChanged -= HandlePlayerHpChanged;
            }
            if (runManager.Deck != null)
            {
                runManager.Deck.OnPilesChanged -= RefreshDeckCounters;
            }
        }

        if (targetSelector != null)
        {
            targetSelector.OnTargetChanged -= HandleTargetChanged;
        }
    }

    // 런 상태 변경에 따라 알맞은 화면 패널 활성화
    private void HandleRunStateChanged(RunState state)
    {
        SetActiveSafe(BattleRoot, state == RunState.InBattle);
        SetActiveSafe(RewardPanel, state == RunState.BattleReward);
        SetActiveSafe(RestPanel, state == RunState.RestNode);
        SetActiveSafe(ShopPanel, state == RunState.ShopNode);
        SetActiveSafe(RunEndPanel, state == RunState.RunVictory || state == RunState.RunDefeat);

        if (state == RunState.InBattle)
        {
            BindCurrentBattleViews();
        }
        else if (state == RunState.BattleReward)
        {
            RefreshRewardPanel();
        }
        else if (state == RunState.RestNode)
        {
            RefreshRestPanel();
        }
        else if (state == RunState.ShopNode)
        {
            RefreshShopPanel();
        }
        else if (state == RunState.RunVictory || state == RunState.RunDefeat)
        {
            RunSaveService.DeleteSaveFile(RunSaveService.GetDefaultSavePath());
            RefreshRunEndPanel(state == RunState.RunVictory);
            if (AudioManager != null)
            {
                if (state == RunState.RunVictory) AudioManager.PlayVictory();
                else AudioManager.PlayDefeat();
            }
        }

        if (state == RunState.InBattle || state == RunState.RestNode || state == RunState.ShopNode || state == RunState.BattleReward)
        {
            RunSaveData snapshot = RunSaveService.BuildSaveData(runManager);
            RunSaveService.SaveToFile(RunSaveService.GetDefaultSavePath(), snapshot);
        }

        RefreshDeckCounters();
    }

    private void HandleMuteClicked()
    {
        if (AudioManager != null)
        {
            AudioManager.ToggleMute();
        }
        RefreshMuteButtonLabel();
    }

    private void RefreshMuteButtonLabel()
    {
        if (MuteButtonText == null) return;
        bool muted = AudioManager != null && AudioManager.GetIsMuted();
        MuteButtonText.text = muted ? "SFX OFF" : "SFX ON";
    }

    private void BindCurrentBattleViews()
    {
        if (runManager == null || runManager.Battle == null) return;

        BattleManager battle = runManager.Battle;
        targetSelector.Bind(battle);

        if (PlayerView != null)
        {
            PlayerView.Bind(battle.Player);
        }

        for (int i = 0; i < EnemyViews.Count; i++)
        {
            CombatantView view = EnemyViews[i];
            if (view == null) continue;

            if (i < battle.Enemies.Count)
            {
                view.gameObject.SetActive(true);
                view.Bind(battle.Enemies[i], battle.Player, HandleEnemyClicked);
            }
            else
            {
                view.gameObject.SetActive(false);
            }
        }

        if (HandView != null)
        {
            HandView.Bind(battle, runManager.Deck, HandleCardDropped, HandleCardDragHoverEnemy);
        }

        HandleTargetChanged(targetSelector.GetSelectedTarget());
        HandleEnergyChanged(battle.CurrentEnergy, battle.MaxEnergy);
        HandleTurnStarted(battle.TurnNumber);
        HandleBattleStateChanged(battle.State);
    }

    private void HandleCardDropped(CardInstance card, EnemyUnit droppedEnemy)
    {
        if (targetSelector == null) return;

        if (droppedEnemy != null)
        {
            targetSelector.SelectTarget(droppedEnemy);
        }

        if (targetSelector.TryPlayCardWithCurrentTarget(card))
        {
            if (AudioManager != null) AudioManager.PlayCardPlay();
        }
    }

    private void HandleCardDragHoverEnemy(EnemyUnit hoveredEnemy)
    {
        if (targetSelector == null) return;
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
        if (runManager == null || runManager.Battle == null) return;
        if (AudioManager != null) AudioManager.PlayClick();
        runManager.Battle.EndPlayerTurn();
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

    private void HandleStageChanged(RunStageData stage)
    {
        if (StageHudText == null || runManager == null) return;

        if (stage == null)
        {
            StageHudText.text = "";
            return;
        }

        StageHudText.text = "STAGE " + stage.StageNumber + " / " + runManager.GetTotalStages() + "  —  " + stage.StageName;
    }

    private void HandlePlayerHpChanged(int currentHp, int maxHp)
    {
        if (RunHpHudText != null)
        {
            RunHpHudText.text = "HP " + BattleUiFormatter.FormatHp(currentHp, maxHp);
        }
    }

    private void HandleCreditsChanged(int credits)
    {
        if (CreditsHudText != null)
        {
            CreditsHudText.text = "CR " + credits;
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

    private void HandleBattleStateChanged(BattleState state)
    {
        if (EndTurnButton != null)
        {
            EndTurnButton.interactable = (state == BattleState.PlayerTurn);
        }
    }

    private void RefreshDeckCounters()
    {
        if (runManager == null || runManager.Deck == null) return;

        if (ViewDeckButtonText != null)
        {
            ViewDeckButtonText.text = "내 덱 (" + runManager.Deck.GetMasterDeck().Count + ")";
        }
        if (DrawPileText != null)
        {
            DrawPileText.text = "DRAW " + runManager.Deck.GetDrawPile().Count;
        }
        if (DiscardPileText != null)
        {
            DiscardPileText.text = "DISCARD " + runManager.Deck.GetDiscardPile().Count;
        }
    }

    // --- 보상 패널 ---
    private void RefreshRewardPanel()
    {
        if (runManager == null) return;

        if (RewardCreditsText != null)
        {
            RewardCreditsText.text = "전투 승리!  획득 크레딧: +" + runManager.GetLastEarnedCredits() + " CR\n덱에 추가할 카드 1장을 선택하세요";
        }

        List<CardData> choices = runManager.GetCurrentRewardChoices();
        for (int i = 0; i < RewardCardButtons.Count; i++)
        {
            Button btn = RewardCardButtons[i];
            if (btn == null) continue;

            if (i < choices.Count && choices[i] != null)
            {
                btn.gameObject.SetActive(true);
                if (i < RewardCardTexts.Count && RewardCardTexts[i] != null)
                {
                    CardData card = choices[i];
                    RewardCardTexts[i].text = "[" + card.Cost + "] " + card.CardName + "\n(" + BattleUiFormatter.FormatCardType(card.CardType) + " / " + card.Rarity + ")\n\n" + card.Description;
                }
            }
            else
            {
                btn.gameObject.SetActive(false);
            }
        }
    }

    private void HandleRewardCardClicked(int index)
    {
        if (runManager == null) return;
        List<CardData> choices = runManager.GetCurrentRewardChoices();
        if (index >= 0 && index < choices.Count)
        {
            runManager.PickRewardCard(choices[index]);
        }
    }

    private void HandleSkipRewardClicked()
    {
        if (runManager == null) return;
        runManager.SkipReward();
    }

    // --- 정비(휴식) 패널 ---
    private void RefreshRestPanel()
    {
        if (runManager == null) return;

        if (RestHealButtonText != null)
        {
            RestHealButtonText.text = "긴급 수복\n(HP +" + runManager.GetRestHealAmount() + " 회복)";
        }

        if (RestUpgradeButton != null)
        {
            RestUpgradeButton.interactable = runManager.GetUpgradeableCards().Count > 0;
        }
    }

    private void HandleRestHealClicked()
    {
        if (runManager == null) return;
        runManager.ChooseRestHeal();
    }

    // --- 블랙마켓(상점) 패널 ---
    private void RefreshShopPanel()
    {
        if (runManager == null) return;

        List<ShopOffer> offers = runManager.GetCurrentShopOffers();
        for (int i = 0; i < ShopOfferButtons.Count; i++)
        {
            Button btn = ShopOfferButtons[i];
            if (btn == null) continue;

            if (i < offers.Count && offers[i] != null && offers[i].Card != null)
            {
                ShopOffer offer = offers[i];
                btn.gameObject.SetActive(true);
                btn.interactable = !offer.IsPurchased && runManager.Credits >= offer.Price;

                if (i < ShopOfferTexts.Count && ShopOfferTexts[i] != null)
                {
                    string priceLabel = offer.IsPurchased ? "구매 완료" : (offer.Price + " CR");
                    ShopOfferTexts[i].text = "[" + offer.Card.Cost + "] " + offer.Card.CardName + "\n" + offer.Card.Description + "\n\n" + priceLabel;
                }
            }
            else
            {
                btn.gameObject.SetActive(false);
            }
        }

        if (ShopRemoveCardButton != null)
        {
            bool canRemove = !runManager.HasRemovedCardInCurrentShop
                && runManager.Credits >= runManager.CardRemovalCost
                && runManager.Deck != null
                && runManager.Deck.GetMasterDeck().Count > 1;
            ShopRemoveCardButton.interactable = canRemove;
        }

        if (ShopRemoveCardText != null)
        {
            ShopRemoveCardText.text = runManager.HasRemovedCardInCurrentShop
                ? "카드 제거 완료"
                : ("카드 제거 (" + runManager.CardRemovalCost + " CR)");
        }
    }

    private void HandleShopOfferClicked(int index)
    {
        if (runManager == null) return;
        runManager.BuyShopOffer(index);
    }

    private void HandleLeaveShopClicked()
    {
        if (runManager == null) return;
        runManager.LeaveShop();
    }

    // --- 덱 보기 / 강화 / 제거 공용 모달 ---
    private void OpenViewDeckModal()
    {
        if (runManager == null || runManager.Deck == null) return;
        OpenDeckModal(DeckModalMode.ViewOnly, "내 덱 목록 (" + runManager.Deck.GetMasterDeck().Count + "장)", runManager.Deck.GetMasterDeck());
    }

    private void OpenUpgradeCardModal()
    {
        if (runManager == null) return;
        OpenDeckModal(DeckModalMode.UpgradeCard, "강화(+)할 카드를 선택하세요", runManager.GetUpgradeableCards());
    }

    private void OpenRemoveCardModal()
    {
        if (runManager == null || runManager.Deck == null) return;
        OpenDeckModal(DeckModalMode.RemoveCard, "제거할 카드를 선택하세요 (" + runManager.CardRemovalCost + " CR)", runManager.Deck.GetMasterDeck());
    }

    private void OpenDeckModal(DeckModalMode mode, string title, List<CardInstance> cards)
    {
        if (DeckModalPanel == null || DeckModalContent == null || DeckModalItemTemplate == null) return;

        ClearDeckModalItems();

        if (DeckModalTitleText != null)
        {
            DeckModalTitleText.text = title;
        }

        for (int i = 0; i < cards.Count; i++)
        {
            CardInstance card = cards[i];
            Button itemBtn = Instantiate(DeckModalItemTemplate, DeckModalContent);
            itemBtn.gameObject.SetActive(true);

            TMP_Text label = itemBtn.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = "[" + card.GetCost() + "] " + card.GetDisplayName() + "\n" + card.GetDescription();
            }

            if (mode == DeckModalMode.ViewOnly)
            {
                itemBtn.interactable = false;
            }
            else if (mode == DeckModalMode.UpgradeCard)
            {
                itemBtn.interactable = true;
                itemBtn.onClick.AddListener(() =>
                {
                    CloseDeckModal();
                    runManager.ChooseRestUpgrade(card);
                });
            }
            else if (mode == DeckModalMode.RemoveCard)
            {
                itemBtn.interactable = true;
                itemBtn.onClick.AddListener(() =>
                {
                    CloseDeckModal();
                    runManager.RemoveCardAtShop(card);
                });
            }

            spawnedDeckModalItems.Add(itemBtn);
        }

        DeckModalPanel.SetActive(true);
    }

    private void CloseDeckModal()
    {
        ClearDeckModalItems();
        SetActiveSafe(DeckModalPanel, false);
    }

    private void ClearDeckModalItems()
    {
        for (int i = 0; i < spawnedDeckModalItems.Count; i++)
        {
            if (spawnedDeckModalItems[i] != null)
            {
                Destroy(spawnedDeckModalItems[i].gameObject);
            }
        }
        spawnedDeckModalItems.Clear();
    }

    // --- 런 종료 패널 ---
    private void RefreshRunEndPanel(bool isVictory)
    {
        if (RunEndTitleText != null)
        {
            RunEndTitleText.text = isVictory ? "1막 클리어!" : "런 실패...";
        }

        if (RunEndSummaryText != null && runManager != null)
        {
            RunStageData stage = runManager.GetCurrentStage();
            string stageText = stage != null ? ("도달 스테이지: " + stage.StageNumber + " / " + runManager.GetTotalStages() + " (" + stage.StageName + ")") : "";
            string deckText = runManager.Deck != null ? ("최종 덱: " + runManager.Deck.GetMasterDeck().Count + "장") : "";
            RunEndSummaryText.text = stageText + "\n" + deckText + "  |  보유 크레딧: " + runManager.Credits + " CR";
        }
    }

    private void SetActiveSafe(GameObject target, bool active)
    {
        if (target != null)
        {
            target.SetActive(active);
        }
    }
}
