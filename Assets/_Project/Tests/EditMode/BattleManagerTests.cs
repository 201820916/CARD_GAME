using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class BattleManagerTests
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

    private CardData CreateCard(string id, int cost, CardTargetType targetType, params CardEffects[] effects)
    {
        CardData card = ScriptableObject.CreateInstance<CardData>();
        card.CardID = id;
        card.CardName = id;
        card.Cost = cost;
        card.TargetType = targetType;
        card.Effects = new List<CardEffects>(effects);
        createdAssets.Add(card);
        return card;
    }

    private EnemyData CreateEnemy(string id, int maxHp, int attackDamage)
    {
        EnemyData enemy = ScriptableObject.CreateInstance<EnemyData>();
        enemy.EnemyId = id;
        enemy.EnemyName = id;
        enemy.MaxHp = maxHp;
        enemy.CyclePatternsSequentially = true;
        enemy.Actions = new List<EnemyActionData>
        {
            new EnemyActionData
            {
                ActionName = "Strike",
                IntentType = EnemyIntentType.Attack,
                Effects = new List<CardEffects>
                {
                    new CardEffects
                    {
                        EffectType = CardEffectType.Damage,
                        Amount = attackDamage,
                        RepeatCount = 1
                    }
                }
            }
        };
        createdAssets.Add(enemy);
        return enemy;
    }

    [Test]
    public void TryPlayCard_DamagesEnemyAndTransitionsToVictory()
    {
        CardData strike = CreateCard("strike", 1, CardTargetType.SingleEnemy, new CardEffects
        {
            EffectType = CardEffectType.Damage,
            Amount = 10,
            RepeatCount = 1
        });
        EnemyData slime = CreateEnemy("slime", maxHp: 10, attackDamage: 5);

        Combatant player = new Combatant("Player", 50);
        DeckManager deck = new DeckManager();
        deck.InitializeMasterDeck(new List<CardData> { strike });

        BattleManager battle = new BattleManager(maxEnergy: 3, baseDrawCount: 1, rng: new System.Random(42));
        battle.StartBattle(player, deck, new List<EnemyData> { slime });

        Assert.AreEqual(BattleState.PlayerTurn, battle.State);
        Assert.AreEqual(3, battle.CurrentEnergy);
        Assert.AreEqual(1, deck.GetHand().Count);

        bool played = battle.TryPlayCard(deck.GetHand()[0], battle.Enemies[0]);

        Assert.IsTrue(played);
        Assert.AreEqual(2, battle.CurrentEnergy);
        Assert.IsTrue(battle.Enemies[0].IsDead);
        Assert.AreEqual(BattleState.Victory, battle.State);
    }

    [Test]
    public void EndPlayerTurn_ExecutesEnemyAttackAndStartsNextPlayerTurn()
    {
        CardData shield = CreateCard("defend", 1, CardTargetType.Self, new CardEffects
        {
            EffectType = CardEffectType.GetShield,
            Amount = 4,
            RepeatCount = 1
        });
        EnemyData drone = CreateEnemy("drone", maxHp: 30, attackDamage: 7);

        Combatant player = new Combatant("Player", 50);
        DeckManager deck = new DeckManager();
        deck.InitializeMasterDeck(new List<CardData> { shield });

        BattleManager battle = new BattleManager(maxEnergy: 3, baseDrawCount: 1, rng: new System.Random(42));
        battle.StartBattle(player, deck, new List<EnemyData> { drone });

        battle.TryPlayCard(deck.GetHand()[0]);
        Assert.AreEqual(4, player.Shield);

        battle.EndPlayerTurn();

        // 적 공격 7 중 실드 4 흡수 → HP 3 감소 (50 -> 47), 다음 턴 시작 시 실드 0 초기화
        Assert.AreEqual(47, player.CurrentHp);
        Assert.AreEqual(0, player.Shield);
        Assert.AreEqual(2, battle.TurnNumber);
        Assert.AreEqual(BattleState.PlayerTurn, battle.State);
        Assert.AreEqual(3, battle.CurrentEnergy);
    }

    [Test]
    public void SelfDamage_IgnoresShieldAndTriggersDefeat()
    {
        CardData bloodPact = CreateCard("blood_pact", 0, CardTargetType.Self, new CardEffects
        {
            EffectType = CardEffectType.SelfDamage,
            Amount = 10,
            RepeatCount = 1
        });
        EnemyData drone = CreateEnemy("drone", maxHp: 30, attackDamage: 5);

        Combatant player = new Combatant("Player", 50, currentHp: 10);
        DeckManager deck = new DeckManager();
        deck.InitializeMasterDeck(new List<CardData> { bloodPact });

        BattleManager battle = new BattleManager(maxEnergy: 3, baseDrawCount: 1, rng: new System.Random(42));
        battle.StartBattle(player, deck, new List<EnemyData> { drone });

        player.GainShield(20);
        battle.TryPlayCard(deck.GetHand()[0]);

        Assert.IsTrue(player.IsDead);
        Assert.AreEqual(20, player.Shield); // 실드 무시 피해
        Assert.AreEqual(BattleState.Defeat, battle.State);
    }

    [Test]
    public void MultiEnemy_OverclockAndExposed_CalculatesModifiedDamageCorrectly()
    {
        CardData overclockCard = CreateCard("overclock", 1, CardTargetType.Self, new CardEffects
        {
            EffectType = CardEffectType.Buff,
            StatusType = StatusType.Overclock,
            Amount = 2,
            RepeatCount = 1
        });
        CardData exposeCard = CreateCard("expose", 1, CardTargetType.SingleEnemy, new CardEffects
        {
            EffectType = CardEffectType.DeBuff,
            StatusType = StatusType.Exposed,
            Amount = 2,
            RepeatCount = 1
        });
        CardData aoeCard = CreateCard("emp", 1, CardTargetType.MultiEnemy, new CardEffects
        {
            EffectType = CardEffectType.Damage,
            Amount = 4,
            RepeatCount = 2
        });

        EnemyData droneA = CreateEnemy("drone_a", maxHp: 30, attackDamage: 5);
        EnemyData droneB = CreateEnemy("drone_b", maxHp: 30, attackDamage: 5);

        Combatant player = new Combatant("Player", 70);
        DeckManager deck = new DeckManager();
        deck.InitializeMasterDeck(new List<CardData> { overclockCard, exposeCard, aoeCard });

        BattleManager battle = new BattleManager(maxEnergy: 3, baseDrawCount: 3, rng: new System.Random(1));
        battle.StartBattle(player, deck, new List<EnemyData> { droneA, droneB });

        CardInstance ocInst = deck.GetHand().Find(c => c.Data == overclockCard);
        CardInstance exInst = deck.GetHand().Find(c => c.Data == exposeCard);
        CardInstance aoeInst = deck.GetHand().Find(c => c.Data == aoeCard);

        Assert.IsTrue(battle.TryPlayCard(ocInst));
        Assert.IsTrue(battle.TryPlayCard(exInst, battle.Enemies[0]));
        Assert.IsTrue(battle.TryPlayCard(aoeInst));

        // droneA: (4 + 2) * 1.5 = 9 x 2회 = 18 피해 → 30 - 18 = 12
        // droneB: (4 + 2) = 6 x 2회 = 12 피해 → 30 - 12 = 18
        Assert.AreEqual(12, battle.Enemies[0].CurrentHp);
        Assert.AreEqual(18, battle.Enemies[1].CurrentHp);
    }

    [Test]
    public void VirusAndNextTurnBonuses_ApplyProperlyAcrossTurns()
    {
        CardData virusCard = CreateCard("trojan", 1, CardTargetType.SingleEnemy, new CardEffects
        {
            EffectType = CardEffectType.DeBuff,
            StatusType = StatusType.Virus,
            Amount = 4,
            RepeatCount = 1
        });
        CardData boostCard = CreateCard("boost", 0, CardTargetType.Self,
            new CardEffects { EffectType = CardEffectType.NextTurnEnergy, Amount = 1, RepeatCount = 1 },
            new CardEffects { EffectType = CardEffectType.NextTurnDraw, Amount = 2, RepeatCount = 1 });
        CardData filler1 = CreateCard("f1", 1, CardTargetType.Self, new CardEffects { EffectType = CardEffectType.GetShield, Amount = 1, RepeatCount = 1 });
        CardData filler2 = CreateCard("f2", 1, CardTargetType.Self, new CardEffects { EffectType = CardEffectType.GetShield, Amount = 1, RepeatCount = 1 });
        CardData filler3 = CreateCard("f3", 1, CardTargetType.Self, new CardEffects { EffectType = CardEffectType.GetShield, Amount = 1, RepeatCount = 1 });

        EnemyData drone = CreateEnemy("drone", maxHp: 20, attackDamage: 3);

        Combatant player = new Combatant("Player", 70);
        DeckManager deck = new DeckManager();
        deck.InitializeMasterDeck(new List<CardData> { virusCard, boostCard, filler1, filler2, filler3 });

        BattleManager battle = new BattleManager(maxEnergy: 3, baseDrawCount: 2, rng: new System.Random(7));
        battle.StartBattle(player, deck, new List<EnemyData> { drone });

        // 테스트 안정성을 위해 모든 카드를 손패로 뽑은 뒤 virus/boost 사용
        deck.Draw(3);
        CardInstance virusInst = deck.GetHand().Find(c => c.Data == virusCard);
        CardInstance boostInst = deck.GetHand().Find(c => c.Data == boostCard);

        Assert.IsTrue(battle.TryPlayCard(virusInst, battle.Enemies[0]));
        Assert.IsTrue(battle.TryPlayCard(boostInst));

        battle.EndPlayerTurn();

        // 적 턴 종료 시 Virus 4 피해 적용(20 -> 16), 스택 3으로 감소
        Assert.AreEqual(16, battle.Enemies[0].CurrentHp);
        Assert.AreEqual(3, battle.Enemies[0].Status.GetStacks(StatusType.Virus));
        // 다음 턴 에너지 = 3 + 1 = 4, 드로우 = 2 + 2 = 4장
        Assert.AreEqual(4, battle.CurrentEnergy);
        Assert.AreEqual(4, deck.GetHand().Count);
    }

    [Test]
    public void ImmediateDrawAndGainEnergy_AndEnemyIntentPreview_WorkCorrectly()
    {
        CardData drawEnergy = CreateCard("surge", 1, CardTargetType.Self,
            new CardEffects { EffectType = CardEffectType.Draw, Amount = 1, RepeatCount = 1 },
            new CardEffects { EffectType = CardEffectType.GainEnergy, Amount = 2, RepeatCount = 1 });
        CardData healCard = CreateCard("repair", 1, CardTargetType.Self,
            new CardEffects { EffectType = CardEffectType.Heal, Amount = 10, RepeatCount = 1 });
        EnemyData drone = CreateEnemy("drone", maxHp: 30, attackDamage: 8);

        Combatant player = new Combatant("Player", 70, currentHp: 55);
        DeckManager deck = new DeckManager();
        deck.InitializeMasterDeck(new List<CardData> { drawEnergy, healCard });

        BattleManager battle = new BattleManager(maxEnergy: 3, baseDrawCount: 1, rng: new System.Random(3));
        battle.StartBattle(player, deck, new List<EnemyData> { drone });

        // 적 약화 부여 시 의도 예상 피해 8 * 0.75 = 6
        battle.Enemies[0].Status.AddStatus(StatusType.Weak, 1);
        Assert.AreEqual(6, battle.Enemies[0].GetPreviewDamage(player));
        Assert.AreEqual(1, battle.Enemies[0].GetPreviewHits());

        // 카드 2장 모두 사용 가능 검증
        CardInstance first = deck.GetHand()[0];
        if (first.Data == drawEnergy)
        {
            Assert.IsTrue(battle.TryPlayCard(first));
            Assert.AreEqual(4, battle.CurrentEnergy); // 3 - 1 + 2 = 4
            Assert.AreEqual(1, deck.GetHand().Count); // healCard 드로우됨
            Assert.IsTrue(battle.TryPlayCard(deck.GetHand()[0]));
            Assert.AreEqual(65, player.CurrentHp);    // 55 + 10 = 65
        }
        else
        {
            Assert.IsTrue(battle.TryPlayCard(first));
            Assert.AreEqual(65, player.CurrentHp);
        }
    }
}
