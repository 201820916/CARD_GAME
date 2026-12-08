using NUnit.Framework;
using UnityEngine;

public class FieldEncounterDetectorTests
{
    [Test]
    public void CheckEncounter_TriggersContactWhenWithinContactRadius()
    {
        EncounterTriggerType result = FieldEncounterDetector.CheckEncounter(
            new Vector2(30f, 0f),
            new Vector2(0f, 0f),
            Vector2.left, // 적이 반대쪽을 보고 있어도 접촉하면 발동
            68f,
            230f,
            32f);

        Assert.AreEqual(EncounterTriggerType.Contact, result);
    }

    [Test]
    public void CheckEncounter_TriggersSpottedWhenInsideFrontVisionCone()
    {
        EncounterTriggerType result = FieldEncounterDetector.CheckEncounter(
            new Vector2(150f, 20f),
            new Vector2(0f, 0f),
            Vector2.right,
            68f,
            230f,
            32f);

        Assert.AreEqual(EncounterTriggerType.Spotted, result);
    }

    [Test]
    public void CheckEncounter_ReturnsNoneWhenBehindEnemyOrOutOfRange()
    {
        // 적 등 뒤(시야각 밖, 접촉 거리 밖)
        EncounterTriggerType behind = FieldEncounterDetector.CheckEncounter(
            new Vector2(-150f, 0f),
            new Vector2(0f, 0f),
            Vector2.right,
            68f,
            230f,
            32f);
        Assert.AreEqual(EncounterTriggerType.None, behind);

        // 정면이지만 시야 거리 초과
        EncounterTriggerType tooFar = FieldEncounterDetector.CheckEncounter(
            new Vector2(350f, 0f),
            new Vector2(0f, 0f),
            Vector2.right,
            68f,
            230f,
            32f);
        Assert.AreEqual(EncounterTriggerType.None, tooFar);
    }
}
