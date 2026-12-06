using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public class RunSaveServiceTests
{
    private readonly List<Object> createdAssets = new List<Object>();
    private string tempSavePath;

    [SetUp]
    public void SetUp()
    {
        tempSavePath = Path.Combine(Path.GetTempPath(), "project_card_test_save_" + System.Guid.NewGuid().ToString("N") + ".json");
    }

    [TearDown]
    public void TearDown()
    {
        RunSaveService.DeleteSaveFile(tempSavePath);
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
            new CardEffects { EffectType = CardEffectType.Damage, Amount = damage + 4, RepeatCount = 1 }
        };
        createdAssets.Add(card);
        return card;
    }

    private EnemyData CreateEnemy(string id, int maxHp, int damage)
    {
        EnemyData enemy = ScriptableObject.CreateInstance<EnemyData>();
        enemy.EnemyId = id;
        enemy.EnemyName = id;
        enemy.MaxHp = maxHp;
        enemy.CreditReward = 20;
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
    public void SaveAndResume_PreservesHpCreditsStageAndUpgradedDeck()
    {
        CardData strike = CreateCard("pulse_shot", CardRarity.Starter, 1, 6);
        CardData railgun = CreateCard("railgun", CardRarity.Rare, 2, 16);
        EnemyData drone = CreateEnemy("drone", 30, 5);

        List<CardData> catalog = new List<CardData> { strike, railgun };
        List<RunStageData> stages = new List<RunStageData>
        {
            new RunStageData(1, "정비", RunNodeType.Rest),
            new RunStageData(2, "전투", RunNodeType.NormalBattle, new List<EnemyData> { drone })
        };

        RunManager original = new RunManager(3, 5, new System.Random(1));
        original.StartNewRun("Operator", 70, new List<CardData> { strike, railgun }, catalog, stages, 85);
        original.Player.TakeDamage(15, true); // HP 55
        original.ChooseRestUpgrade(original.Deck.GetMasterDeck()[1]); // railgun+ 강화 → 스테이지 2 진입

        RunSaveData snapshot = RunSaveService.BuildSaveData(original);
        Assert.IsTrue(RunSaveService.SaveToFile(tempSavePath, snapshot));
        Assert.IsTrue(RunSaveService.HasValidSave(tempSavePath));

        RunSaveData loaded = RunSaveService.LoadFromFile(tempSavePath);
        Assert.IsNotNull(loaded);
        Assert.AreEqual(55, loaded.PlayerCurrentHp);
        Assert.AreEqual(85, loaded.Credits);
        Assert.AreEqual(1, loaded.CurrentStageIndex);
        Assert.AreEqual(2, loaded.MasterDeck.Count);
        Assert.IsTrue(loaded.MasterDeck[1].IsUpgraded);

        RunManager resumed = new RunManager(3, 5, new System.Random(2));
        Assert.IsTrue(resumed.ResumeSavedRun(loaded, catalog, catalog, stages));
        Assert.AreEqual(RunState.InBattle, resumed.State);
        Assert.AreEqual(55, resumed.Player.CurrentHp);
        Assert.AreEqual(85, resumed.Credits);
        Assert.AreEqual(1, resumed.CurrentStageIndex);
        Assert.AreEqual(2, resumed.Deck.GetMasterDeck().Count);
        Assert.IsFalse(resumed.Deck.GetMasterDeck()[0].IsUpgraded);
        Assert.IsTrue(resumed.Deck.GetMasterDeck()[1].IsUpgraded);
    }

    [Test]
    public void DeleteSaveFile_RemovesExistingSave()
    {
        RunSaveData data = new RunSaveData { HasActiveRun = true, PlayerName = "Test", PlayerMaxHp = 70, PlayerCurrentHp = 70 };
        Assert.IsTrue(RunSaveService.SaveToFile(tempSavePath, data));
        Assert.IsTrue(RunSaveService.HasValidSave(tempSavePath));

        RunSaveService.DeleteSaveFile(tempSavePath);
        Assert.IsFalse(RunSaveService.HasValidSave(tempSavePath));
    }
}
