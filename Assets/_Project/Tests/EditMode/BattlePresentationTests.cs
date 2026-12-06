using NUnit.Framework;

public class BattlePresentationTests
{
    [Test]
    public void BattleJuiceHelper_FormatsDamageAndBlockedPopupsCorrectly()
    {
        Assert.AreEqual("BLOCKED", BattleJuiceHelper.FormatDamagePopup(0, false));
        Assert.AreEqual("-12", BattleJuiceHelper.FormatDamagePopup(12, false));
        Assert.AreEqual("-4 (관통)", BattleJuiceHelper.FormatDamagePopup(4, true));
    }

    [Test]
    public void BattleJuiceHelper_FormatsShieldAndHealPopupsCorrectly()
    {
        Assert.AreEqual("", BattleJuiceHelper.FormatShieldGainPopup(0));
        Assert.AreEqual("+9 실드", BattleJuiceHelper.FormatShieldGainPopup(9));
        Assert.AreEqual("", BattleJuiceHelper.FormatHealPopup(0));
        Assert.AreEqual("+8 HP", BattleJuiceHelper.FormatHealPopup(8));
    }
}
