using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class RunManagerTests
{
    private readonly List<Object> createdAssets = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < createdAssets.Count; i++)
        {
            if (createdAssets[i] != null)
            {
                Object.DestroyImmediate(createdAssets[i]);
            }
        }
        createdAssets.Clear();
    }

    private CardData CreateCard(string id, CardRarity rarity, int cost, int damage)
    {
        CardData card = ScriptableObject.CreateInstance<CardData>();
        card.CardID = id;
        card.CardName = id;
        card.Rarity = rarity;
        card.Cost = cost;
        card.TargetType = CardTargetType.SingleEnemy;
        card.Effects = new List<CardEffects>
        {
            new CardEffects { EffectType = CardEffectType.Damage, Amount = damage, RepeatCount = 1 }
        };
        card.HasUpgradeOverride = true;
        card.UpgradedCost = cost;
        card.UpgradedEffects = new List<CardEffects>
        {
            new CardEffects { EffectType = CardEffectType.Damage, Amount = damage + 5, RepeatCount = 1 }
        };
        createdAssets.Add(card);
        return card;
    }

    private EnemyData CreateEnemy(string id, int maxHp, int damage, int credits)
    {
        EnemyData enemy = ScriptableObject.CreateInstance<EnemyData>();
        enemy.EnemyId = id;
        enemy.EnemyName = id;
        enemy.MaxHp = maxHp;
        enemy.CreditReward = credits;
        enemy.CyclePatternsSequentially = true;
        enemy.Actions = new List<EnemyActionData>
        {
            new EnemyActionData
            {
                ActionName = "Hit",
                IntentType = EnemyIntentType.Attack,
                Effects = new List<CardEffects>
                {
                    new CardEffects { EffectType = CardEffectType.Damage, Amount = damage, RepeatCount = 1 }
                }
            }
        };
        createdAssets.Add(enemy);
        return enemy;
    }

    [Test]
    public void FullMiniRun_TransitionsBattleRewardRestShopBossToVictory()
    {
        CardData starter = CreateCard("starter_strike", CardRarity.Starter, 1, 20);
        CardData r1 = CreateCard("reward_1", CardRarity.Normal, 1, 10);
        CardData r2 = CreateCard("reward_2", CardRarity.Normal, 1, 12);
        CardData r3 = CreateCard("reward_3", CardRarity.Rare, 2, 18);
        CardData r4 = CreateCard("reward_4", CardRarity.Rare, 2, 22);

        EnemyData e1 = CreateEnemy("drone", 15, 5, 20);
        EnemyData boss = CreateEnemy("boss", 20, 8, 100);

        List<RunStageData> stages = new List<RunStageData>
        {
            new RunStageData(1, "전투 1", RunNodeType.NormalBattle, new List<EnemyData> { e1 }, 10),
            new RunStageData(2, "정비", RunNodeType.Rest),
            new RunStageData(3, "상점", RunNodeType.Shop),
            new RunStageData(4, "보스", RunNodeType.BossBattle, new List<EnemyData> { boss }, 50)
        };

        RunManager run = new RunManager(3, 5, new System.Random(42));
        run.StartNewRun("Runner", 70, new List<CardData> { starter, starter }, new List<CardData> { r1, r2, r3, r4 }, stages, 40);

        // 1) 스테이지 1 전투 승리 → 보상 화면 전환, 크레딧 40 + 20 + 10 = 70
        Assert.AreEqual(RunState.InBattle, run.State);
        run.Player.TakeDamage(20, true); // HP 50 유지 테스트용
        Assert.IsTrue(run.Battle.TryPlayCard(run.Deck.GetHand()[0], run.Battle.Enemies[0]));
        Assert.AreEqual(RunState.BattleReward, run.State);
        Assert.AreEqual(70, run.Credits);
        Assert.AreEqual(3, run.GetCurrentRewardChoices().Count);

        // 2) 보상 카드 1장 선택 → 덱 2장 -> 3장, 정비 노드로 이동, HP 50 유지
        CardData picked = run.GetCurrentRewardChoices()[0];
        Assert.IsTrue(run.PickRewardCard(picked));
        Assert.AreEqual(3, run.Deck.GetMasterDeck().Count);
        Assert.AreEqual(50, run.Player.CurrentHp);
        Assert.AreEqual(RunState.RestNode, run.State);

        // 3) 정비 노드에서 회복 선택 → 70 * 0.3 = 21 회복 → 50 + 21 -> MaxHp 70 클램프, 상점 이동
        Assert.IsTrue(run.ChooseRestHeal());
        Assert.AreEqual(70, run.Player.CurrentHp);
        Assert.AreEqual(RunState.ShopNode, run.State);
        Assert.AreEqual(4, run.GetCurrentShopOffers().Count);

        // 4) 상점에서 카드 제거(50 CR) → 덱 3장 -> 2장, 크레딧 70 -> 20, 중복 제거 불가
        CardInstance toRemove = run.Deck.GetMasterDeck()[0];
        Assert.IsTrue(run.RemoveCardAtShop(toRemove));
        Assert.AreEqual(2, run.Deck.GetMasterDeck().Count);
        Assert.AreEqual(20, run.Credits);
        Assert.IsFalse(run.RemoveCardAtShop(run.Deck.GetMasterDeck()[0]));

        // 5) 상점 퇴장 → 보스전 진입 → 보스 격파 → RunVictory
        Assert.IsTrue(run.LeaveShop());
        Assert.AreEqual(RunState.InBattle, run.State);
        CardInstance strikeInHand = run.Deck.GetHand().Find(c => c.Data == starter);
        Assert.IsNotNull(strikeInHand);
        Assert.IsTrue(run.Battle.TryPlayCard(strikeInHand, run.Battle.Enemies[0]));
        Assert.AreEqual(RunState.RunVictory, run.State);
    }

    [Test]
    public void RestUpgrade_UpgradesSelectedCardAndAdvancesStage()
    {
        CardData starter = CreateCard("starter_strike", CardRarity.Starter, 1, 6);
        List<RunStageData> stages = new List<RunStageData>
        {
            new RunStageData(1, "정비", RunNodeType.Rest),
            new RunStageData(2, "상점", RunNodeType.Shop)
        };

        RunManager run = new RunManager(3, 5, new System.Random(1));
        run.StartNewRun("Runner", 70, new List<CardData> { starter }, new List<CardData>(), stages, 50);

        Assert.AreEqual(RunState.RestNode, run.State);
        CardInstance card = run.Deck.GetMasterDeck()[0];
        Assert.IsFalse(card.IsUpgraded);

        Assert.IsTrue(run.ChooseRestUpgrade(card));
        Assert.IsTrue(card.IsUpgraded);
        Assert.AreEqual(11, card.GetEffects()[0].Amount);
        Assert.AreEqual(RunState.ShopNode, run.State);
    }

    [Test]
    public void ShopBuyOffer_DeductsCreditsAddsCardAndPreventsDoublePurchase()
    {
        CardData starter = CreateCard("starter", CardRarity.Starter, 1, 6);
        CardData normal = CreateCard("normal_1", CardRarity.Normal, 1, 10);
        List<RunStageData> stages = new List<RunStageData>
        {
            new RunStageData(1, "상점", RunNodeType.Shop)
        };

        RunManager run = new RunManager(3, 5, new System.Random(1));
        run.StartNewRun("Runner", 70, new List<CardData> { starter }, new List<CardData> { normal }, stages, 100);

        Assert.AreEqual(RunState.ShopNode, run.State);
        Assert.AreEqual(1, run.GetCurrentShopOffers().Count);

        int price = run.GetCurrentShopOffers()[0].Price;
        Assert.IsTrue(run.BuyShopOffer(0));
        Assert.AreEqual(100 - price, run.Credits);
        Assert.AreEqual(2, run.Deck.GetMasterDeck().Count);
        Assert.IsFalse(run.BuyShopOffer(0)); // 중복 구매 방지
    }

    [Test]
    public void PlayerDefeatInBattle_TransitionsRunToDefeat()
    {
        CardData starter = CreateCard("starter", CardRarity.Starter, 1, 1);
        EnemyData lethal = CreateEnemy("lethal_bot", 50, 99, 10);
        List<RunStageData> stages = new List<RunStageData>
        {
            new RunStageData(1, "전투", RunNodeType.NormalBattle, new List<EnemyData> { lethal })
        };

        RunManager run = new RunManager(3, 5, new System.Random(1));
        run.StartNewRun("Runner", 30, new List<CardData> { starter }, new List<CardData>(), stages, 0);

        run.Battle.EndPlayerTurn();
        Assert.AreEqual(RunState.RunDefeat, run.State);
    }

    [Test]
    public void Stage2Battle_OnRunStateChangedFiresAfterNewEnemiesAreSpawned()
    {
        CardData nuke = CreateCard("nuke", CardRarity.Starter, 1, 50);
        CardData reward = CreateCard("reward", CardRarity.Normal, 1, 10);
        EnemyData stage1Enemy = CreateEnemy("drone_1", 10, 5, 20);
        EnemyData stage2EnemyA = CreateEnemy("bot_2a", 34, 9, 25);
        EnemyData stage2EnemyB = CreateEnemy("turret_2b", 24, 8, 22);

        List<RunStageData> stages = new List<RunStageData>
        {
            new RunStageData(1, "스테이지 1", RunNodeType.NormalBattle, new List<EnemyData> { stage1Enemy }, 10),
            new RunStageData(2, "스테이지 2", RunNodeType.NormalBattle, new List<EnemyData> { stage2EnemyA, stage2EnemyB }, 15)
        };

        RunManager run = new RunManager(3, 5, new System.Random(1));
        int observedAliveEnemiesOnStage2 = -1;
        string observedFirstEnemyNameOnStage2 = null;

        run.OnRunStateChanged += state =>
        {
            if (state == RunState.InBattle && run.CurrentStageIndex == 1)
            {
                observedAliveEnemiesOnStage2 = run.Battle.GetAliveEnemies().Count;
                observedFirstEnemyNameOnStage2 = run.Battle.Enemies.Count > 0 ? run.Battle.Enemies[0].Name : null;
            }
        };

        run.StartNewRun("Runner", 70, new List<CardData> { nuke }, new List<CardData> { reward }, stages, 40);

        // 스테이지 1 클리어 후 보상 스킵 → 스테이지 2 진입
        Assert.IsTrue(run.Battle.TryPlayCard(run.Deck.GetHand()[0], run.Battle.Enemies[0]));
        Assert.AreEqual(RunState.BattleReward, run.State);
        Assert.IsTrue(run.SkipReward());

        // 스테이지 2 InBattle 이벤트 시점에 이미 새 적 2체가 살아있어야 함
        Assert.AreEqual(2, observedAliveEnemiesOnStage2);
        Assert.AreEqual("bot_2a", observedFirstEnemyNameOnStage2);
    }
}
