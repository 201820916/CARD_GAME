using System;
using System.Collections.Generic;
using UnityEngine;

// 1막 미니 런(6스테이지) 전체의 플레이어 HP, 크레딧, 마스터 덱, 보상·정비·상점 흐름을 관리하는 순수 C# 엔진
public class RunManager
{
    public const int DefaultRewardChoiceCount = 3;
    public const int DefaultShopOfferCount = 4;
    public const int DefaultCardRemovalCost = 50;
    public const float RestHealRatio = 0.30f;

    public RunState State;
    public Combatant Player;
    public DeckManager Deck;
    public BattleManager Battle;

    public int Credits;
    public int CurrentStageIndex;
    public int CardRemovalCost;
    public bool HasRemovedCardInCurrentShop;

    private List<RunStageData> stages = new List<RunStageData>();
    private List<CardData> rewardPool = new List<CardData>();
    private List<CardData> currentRewardChoices = new List<CardData>();
    private int lastEarnedCredits;
    private List<ShopOffer> currentShopOffers = new List<ShopOffer>();
    private System.Random rng;

    // UI 바인딩용 단방향 이벤트
    public event Action<RunState> OnRunStateChanged;
    public event Action<int> OnCreditsChanged;
    public event Action<RunStageData> OnStageChanged;
    public event Action OnShopUpdated;

    public RunManager(int maxEnergy = 3, int baseDrawCount = 5, System.Random random = null)
    {
        State = RunState.NotStarted;
        CardRemovalCost = DefaultCardRemovalCost;
        rng = random != null ? random : new System.Random();

        Battle = new BattleManager(maxEnergy, baseDrawCount, rng);
        Battle.OnBattleStateChanged += HandleBattleStateChanged;
    }

    // 새 1막 런 시작 (마스터 덱, 플레이어, 크레딧 초기화 후 1스테이지 진입)
    public void StartNewRun(string playerName, int maxHp, List<CardData> starterCards, List<CardData> cardRewardPool, List<RunStageData> runStages, int startingCredits = 40)
    {
        Player = new Combatant(playerName, maxHp);
        Deck = new DeckManager(10);
        Deck.InitializeMasterDeck(starterCards);

        rewardPool = cardRewardPool != null ? new List<CardData>(cardRewardPool) : new List<CardData>();
        stages = runStages != null ? new List<RunStageData>(runStages) : new List<RunStageData>();

        Credits = Mathf.Max(0, startingCredits);
        CurrentStageIndex = 0;
        lastEarnedCredits = 0;
        currentRewardChoices.Clear();
        currentShopOffers.Clear();
        HasRemovedCardInCurrentShop = false;

        NotifyCreditsChanged();

        if (stages.Count == 0)
        {
            SetState(RunState.RunVictory);
            return;
        }

        EnterStage(0);
    }

    // 저장된 RunSaveData로부터 이전 런 상태(HP, 크레딧, 강화 포함 마스터 덱, 스테이지)를 복원해 이어하기
    public bool ResumeSavedRun(RunSaveData saveData, List<CardData> allCardCatalog, List<CardData> cardRewardPool, List<RunStageData> runStages)
    {
        if (saveData == null || !saveData.HasActiveRun)
        {
            return false;
        }

        Player = new Combatant(saveData.PlayerName, saveData.PlayerMaxHp, saveData.PlayerCurrentHp);
        Deck = new DeckManager(10);
        Deck.InitializeMasterDeck(null);

        if (saveData.MasterDeck != null && allCardCatalog != null)
        {
            for (int i = 0; i < saveData.MasterDeck.Count; i++)
            {
                SavedCardEntry entry = saveData.MasterDeck[i];
                CardData found = FindCardById(allCardCatalog, entry.CardId);
                if (found != null)
                {
                    Deck.AddCardToMasterDeck(found, entry.IsUpgraded);
                }
            }
        }

        rewardPool = cardRewardPool != null ? new List<CardData>(cardRewardPool) : new List<CardData>();
        stages = runStages != null ? new List<RunStageData>(runStages) : new List<RunStageData>();
        Credits = Mathf.Max(0, saveData.Credits);
        lastEarnedCredits = 0;
        currentRewardChoices.Clear();
        currentShopOffers.Clear();
        HasRemovedCardInCurrentShop = false;

        NotifyCreditsChanged();

        int targetStage = Mathf.Clamp(saveData.CurrentStageIndex, 0, Mathf.Max(0, stages.Count));
        EnterStage(targetStage);
        return true;
    }

    private CardData FindCardById(List<CardData> catalog, string cardId)
    {
        if (catalog == null || string.IsNullOrEmpty(cardId)) return null;
        for (int i = 0; i < catalog.Count; i++)
        {
            if (catalog[i] != null && catalog[i].CardID == cardId)
            {
                return catalog[i];
            }
        }
        return null;
    }

    // 현재 스테이지 정보 반환
    public RunStageData GetCurrentStage()
    {
        if (CurrentStageIndex < 0 || CurrentStageIndex >= stages.Count)
        {
            return null;
        }
        return stages[CurrentStageIndex];
    }

    public int GetTotalStages()
    {
        return stages.Count;
    }

    public List<CardData> GetCurrentRewardChoices()
    {
        return currentRewardChoices;
    }

    public int GetLastEarnedCredits()
    {
        return lastEarnedCredits;
    }

    public List<ShopOffer> GetCurrentShopOffers()
    {
        return currentShopOffers;
    }

    // 정비 노드 예상 회복량 계산 (최대 체력의 30%)
    public int GetRestHealAmount()
    {
        if (Player == null) return 0;
        return Mathf.Max(1, Mathf.RoundToInt(Player.MaxHp * RestHealRatio));
    }

    // 전투 보상: 카드 1장 선택 후 다음 스테이지로 이동
    public bool PickRewardCard(CardData chosenCard)
    {
        if (State != RunState.BattleReward) return false;
        if (chosenCard == null || !currentRewardChoices.Contains(chosenCard)) return false;

        Deck.AddCardToMasterDeck(chosenCard, false);
        currentRewardChoices.Clear();
        AdvanceToNextStage();
        return true;
    }

    // 전투 보상: 카드 선택 건너뛰기 후 다음 스테이지로 이동
    public bool SkipReward()
    {
        if (State != RunState.BattleReward) return false;

        currentRewardChoices.Clear();
        AdvanceToNextStage();
        return true;
    }

    // 정비 노드: 체력 30% 회복 후 다음 스테이지로 이동
    public bool ChooseRestHeal()
    {
        if (State != RunState.RestNode || Player == null) return false;

        Player.Heal(GetRestHealAmount());
        AdvanceToNextStage();
        return true;
    }

    // 정비 노드: 마스터 덱의 카드 1장 강화(+) 후 다음 스테이지로 이동
    public bool ChooseRestUpgrade(CardInstance card)
    {
        if (State != RunState.RestNode || Deck == null || card == null) return false;
        if (!Deck.GetMasterDeck().Contains(card)) return false;
        if (!card.Upgrade()) return false;

        AdvanceToNextStage();
        return true;
    }

    // 정비 노드: 강화 가능한 카드 목록 조회
    public List<CardInstance> GetUpgradeableCards()
    {
        List<CardInstance> result = new List<CardInstance>();
        if (Deck == null) return result;

        List<CardInstance> master = Deck.GetMasterDeck();
        for (int i = 0; i < master.Count; i++)
        {
            if (!master[i].IsUpgraded)
            {
                result.Add(master[i]);
            }
        }
        return result;
    }

    // 블랙마켓: 상품 구매 (크레딧 차감 → 마스터 덱에 추가)
    public bool BuyShopOffer(int offerIndex)
    {
        if (State != RunState.ShopNode) return false;
        if (offerIndex < 0 || offerIndex >= currentShopOffers.Count) return false;

        ShopOffer offer = currentShopOffers[offerIndex];
        if (offer == null || offer.IsPurchased || offer.Card == null) return false;
        if (Credits < offer.Price) return false;

        Credits -= offer.Price;
        offer.IsPurchased = true;
        Deck.AddCardToMasterDeck(offer.Card, false);

        NotifyCreditsChanged();
        NotifyShopUpdated();
        return true;
    }

    // 블랙마켓: 카드 제거 (상점당 1회, 크레딧 차감 → 마스터 덱에서 제거)
    public bool RemoveCardAtShop(CardInstance card)
    {
        if (State != RunState.ShopNode || Deck == null || card == null) return false;
        if (HasRemovedCardInCurrentShop) return false;
        if (Credits < CardRemovalCost) return false;
        if (Deck.GetMasterDeck().Count <= 1) return false; // 최소 1장은 유지

        if (!Deck.RemoveCardFromMasterDeck(card))
        {
            return false;
        }

        Credits -= CardRemovalCost;
        HasRemovedCardInCurrentShop = true;

        NotifyCreditsChanged();
        NotifyShopUpdated();
        return true;
    }

    // 블랙마켓 퇴장 → 다음 스테이지로 이동
    public bool LeaveShop()
    {
        if (State != RunState.ShopNode) return false;

        currentShopOffers.Clear();
        AdvanceToNextStage();
        return true;
    }

    // 내부용: 특정 인덱스의 스테이지 진입
    private void EnterStage(int index)
    {
        if (index >= stages.Count)
        {
            SetState(RunState.RunVictory);
            return;
        }

        CurrentStageIndex = index;
        RunStageData stage = stages[CurrentStageIndex];

        if (OnStageChanged != null)
        {
            OnStageChanged.Invoke(stage);
        }

        switch (stage.NodeType)
        {
            case RunNodeType.NormalBattle:
            case RunNodeType.EliteBattle:
            case RunNodeType.BossBattle:
                // Battle.StartBattle이 새 적과 덱을 먼저 구성한 뒤 UI에 InBattle 이벤트를 통지
                State = RunState.InBattle;
                Battle.StartBattle(Player, Deck, stage.Enemies);
                if (State == RunState.InBattle && OnRunStateChanged != null)
                {
                    OnRunStateChanged.Invoke(State);
                }
                break;

            case RunNodeType.Rest:
                SetState(RunState.RestNode);
                break;

            case RunNodeType.Shop:
                HasRemovedCardInCurrentShop = false;
                GenerateShopOffers();
                SetState(RunState.ShopNode);
                NotifyShopUpdated();
                break;
        }
    }

    private void AdvanceToNextStage()
    {
        EnterStage(CurrentStageIndex + 1);
    }

    // 전투 종료 이벤트 수신: 승리 시 보상 또는 런 클리어, 패배 시 런 패배
    private void HandleBattleStateChanged(BattleState battleState)
    {
        if (State != RunState.InBattle)
        {
            return;
        }

        if (battleState == BattleState.Defeat)
        {
            SetState(RunState.RunDefeat);
            return;
        }

        if (battleState == BattleState.Victory)
        {
            Player.ClearBattleState();

            RunStageData stage = GetCurrentStage();
            int earned = CalculateBattleCredits(stage);
            lastEarnedCredits = earned;
            Credits += earned;
            NotifyCreditsChanged();

            bool isFinalStage = (CurrentStageIndex >= stages.Count - 1) || (stage != null && stage.NodeType == RunNodeType.BossBattle);
            if (isFinalStage)
            {
                SetState(RunState.RunVictory);
                return;
            }

            bool preferRare = stage != null && stage.NodeType == RunNodeType.EliteBattle;
            GenerateRewardChoices(preferRare);
            SetState(RunState.BattleReward);
        }
    }

    private int CalculateBattleCredits(RunStageData stage)
    {
        int total = stage != null ? stage.BonusCredits : 0;
        if (Battle != null && Battle.Enemies != null)
        {
            for (int i = 0; i < Battle.Enemies.Count; i++)
            {
                if (Battle.Enemies[i].Data != null)
                {
                    total += Battle.Enemies[i].Data.CreditReward;
                }
            }
        }
        return total;
    }

    // 보상 풀에서 중복 없는 카드 3장 추첨 (엘리트 전투는 희귀 카드 우선 포함)
    private void GenerateRewardChoices(bool preferRare)
    {
        currentRewardChoices.Clear();
        List<CardData> candidates = new List<CardData>();

        for (int i = 0; i < rewardPool.Count; i++)
        {
            CardData card = rewardPool[i];
            if (card != null && card.Rarity != CardRarity.Starter && !candidates.Contains(card))
            {
                candidates.Add(card);
            }
        }

        if (preferRare)
        {
            List<CardData> rares = new List<CardData>();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Rarity == CardRarity.Rare || candidates[i].Rarity == CardRarity.Unique)
                {
                    rares.Add(candidates[i]);
                }
            }

            if (rares.Count > 0)
            {
                CardData pickedRare = rares[rng.Next(rares.Count)];
                currentRewardChoices.Add(pickedRare);
                candidates.Remove(pickedRare);
            }
        }

        while (currentRewardChoices.Count < DefaultRewardChoiceCount && candidates.Count > 0)
        {
            int idx = rng.Next(candidates.Count);
            currentRewardChoices.Add(candidates[idx]);
            candidates.RemoveAt(idx);
        }
    }

    // 블랙마켓 판매 카드 4종 추첨 및 희귀도별 가격 책정
    private void GenerateShopOffers()
    {
        currentShopOffers.Clear();
        List<CardData> candidates = new List<CardData>();

        for (int i = 0; i < rewardPool.Count; i++)
        {
            CardData card = rewardPool[i];
            if (card != null && card.Rarity != CardRarity.Starter && !candidates.Contains(card))
            {
                candidates.Add(card);
            }
        }

        while (currentShopOffers.Count < DefaultShopOfferCount && candidates.Count > 0)
        {
            int idx = rng.Next(candidates.Count);
            CardData card = candidates[idx];
            candidates.RemoveAt(idx);

            int price = GetShopPriceForRarity(card.Rarity);
            currentShopOffers.Add(new ShopOffer(card, price));
        }
    }

    private int GetShopPriceForRarity(CardRarity rarity)
    {
        switch (rarity)
        {
            case CardRarity.Normal: return 45;
            case CardRarity.Rare: return 80;
            case CardRarity.Unique: return 110;
            default: return 40;
        }
    }

    private void SetState(RunState nextState)
    {
        if (State == nextState)
        {
            return;
        }

        State = nextState;
        if (OnRunStateChanged != null)
        {
            OnRunStateChanged.Invoke(State);
        }
    }

    private void NotifyCreditsChanged()
    {
        if (OnCreditsChanged != null)
        {
            OnCreditsChanged.Invoke(Credits);
        }
    }

    private void NotifyShopUpdated()
    {
        if (OnShopUpdated != null)
        {
            OnShopUpdated.Invoke();
        }
    }
}
