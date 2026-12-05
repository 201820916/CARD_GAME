using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class BattleUiLogicTests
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

    private EnemyData CreateEnemy(string id, int maxHp, int damage, int hits = 1)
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
                ActionName = "Attack",
                IntentType = EnemyIntentType.Attack,
                Effects = new List<CardEffects>
                {
                    new CardEffects
                    {
                        EffectType = CardEffectType.Damage,
                        Amount = damage,
                        RepeatCount = hits
                    }
                }
            }
        };
        createdAssets.Add(enemy);
        return enemy;
    }

    [Test]
    public void TargetSelector_AutoRetargetsNextAliveEnemy_WhenCurrentTargetDies()
    {
        CardData nuke = CreateCard("nuke", 1, CardTargetType.SingleEnemy, new CardEffects
        {
            EffectType = CardEffectType.Damage,
            Amount = 20,
            RepeatCount = 1
        });
        EnemyData enemy1 = CreateEnemy("drone_1", 10, 5);
        EnemyData enemy2 = CreateEnemy("drone_2", 30, 5);

        Combatant player = new Combatant("Player", 70);
        DeckManager deck = new DeckManager();
        deck.InitializeMasterDeck(new List<CardData> { nuke });

        BattleManager battle = new BattleManager(3, 1, new System.Random(10));
        battle.StartBattle(player, deck, new List<EnemyData> { enemy1, enemy2 });

        BattleTargetSelector selector = new BattleTargetSelector();
        selector.Bind(battle);

        // 기본 타겟은 첫 번째 적
        Assert.AreEqual(battle.Enemies[0], selector.GetSelectedTarget());

        // 첫 번째 적 처치 시 두 번째 생존 적으로 자동 전환
        bool played = selector.TryPlayCardWithCurrentTarget(deck.GetHand()[0]);
        Assert.IsTrue(played);
        Assert.IsTrue(battle.Enemies[0].IsDead);
        Assert.AreEqual(battle.Enemies[1], selector.GetSelectedTarget());
    }

    [Test]
    public void TargetSelector_AllowsManualTargetSwitch_AndRejectsDeadTarget()
    {
        EnemyData enemy1 = CreateEnemy("drone_1", 20, 5);
        EnemyData enemy2 = CreateEnemy("drone_2", 20, 5);

        Combatant player = new Combatant("Player", 70);
        DeckManager deck = new DeckManager();
        BattleManager battle = new BattleManager(3, 1, new System.Random(10));
        battle.StartBattle(player, deck, new List<EnemyData> { enemy1, enemy2 });

        BattleTargetSelector selector = new BattleTargetSelector();
        selector.Bind(battle);

        Assert.IsTrue(selector.SelectTarget(battle.Enemies[1]));
        Assert.AreEqual(battle.Enemies[1], selector.GetSelectedTarget());

        battle.Enemies[0].TakeDamage(999, true);
        Assert.IsFalse(selector.SelectTarget(battle.Enemies[0]));
        Assert.AreEqual(battle.Enemies[1], selector.GetSelectedTarget());
    }

    [Test]
    public void Formatter_FormatsHpShieldStatusAndEnemyIntentCorrectly()
    {
        Assert.AreEqual("55 / 70", BattleUiFormatter.FormatHp(55, 70));
        Assert.AreEqual("", BattleUiFormatter.FormatShield(0));
        Assert.AreEqual("SHIELD 8", BattleUiFormatter.FormatShield(8));
        Assert.AreEqual("3 / 3", BattleUiFormatter.FormatEnergy(3, 3));

        StatusContainer status = new StatusContainer();
        status.AddStatus(StatusType.Overclock, 2);
        status.AddStatus(StatusType.Virus, 3);
        Assert.AreEqual("오버클럭 2  바이러스 3", BattleUiFormatter.FormatStatuses(status));

        EnemyData bot = CreateEnemy("bot", 34, 5, 2);
        EnemyUnit unit = new EnemyUnit(bot);
        unit.DecideNextIntent(new System.Random(1));
        Combatant player = new Combatant("Player", 70);

        Assert.AreEqual("공격 5 x 2", BattleUiFormatter.FormatEnemyIntent(unit, player));
    }
}
