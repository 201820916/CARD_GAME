using NUnit.Framework;

public class StatusContainerTests
{
    [Test]
    public void ModifyOutgoingAttackDamage_AppliesOverclockAndWeak()
    {
        StatusContainer status = new StatusContainer();
        status.AddStatus(StatusType.Overclock, 3);

        // 기본 10 + Overclock 3 = 13
        Assert.AreEqual(13, status.ModifyOutgoingAttackDamage(10));

        // Weak 적용: floor(13 * 0.75) = 9
        status.AddStatus(StatusType.Weak, 2);
        Assert.AreEqual(9, status.ModifyOutgoingAttackDamage(10));
    }

    [Test]
    public void ModifyIncomingAttackDamage_AppliesExposed()
    {
        StatusContainer status = new StatusContainer();
        status.AddStatus(StatusType.Exposed, 1);

        // Exposed 적용: floor(10 * 1.5) = 15
        Assert.AreEqual(15, status.ModifyIncomingAttackDamage(10));
    }

    [Test]
    public void ProcessTurnEnd_ReturnsVirusDamageAndDecrementsDebuffsOnly()
    {
        StatusContainer status = new StatusContainer();
        status.AddStatus(StatusType.Overclock, 2);
        status.AddStatus(StatusType.Virus, 3);
        status.AddStatus(StatusType.Exposed, 1);
        status.AddStatus(StatusType.Weak, 2);

        int virusDamage = status.ProcessTurnEnd();

        Assert.AreEqual(3, virusDamage);
        Assert.AreEqual(2, status.GetStacks(StatusType.Overclock)); // 유지
        Assert.AreEqual(2, status.GetStacks(StatusType.Virus));     // 3 -> 2
        Assert.AreEqual(0, status.GetStacks(StatusType.Exposed));   // 1 -> 0 (제거)
        Assert.AreEqual(1, status.GetStacks(StatusType.Weak));      // 2 -> 1
    }
}
