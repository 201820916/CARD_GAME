// 전투 중 떠오르는 플로팅 텍스트의 종류
public enum FloatingTextKind
{
    Damage,
    ShieldBlocked,
    ShieldGain,
    Heal,
    VirusDamage
}

// 플로팅 텍스트 문구 포맷을 담당하는 순수 C# 헬퍼 (단위 테스트 대상)
public static class BattleJuiceHelper
{
    // 피해 발생 시 표시할 문구 결정 (실드에 완전 막히면 "BLOCKED", 아니면 "-N")
    public static string FormatDamagePopup(int actualHpDamage, bool ignoredShield)
    {
        if (actualHpDamage <= 0)
        {
            return "BLOCKED";
        }

        if (ignoredShield)
        {
            return "-" + actualHpDamage + " (관통)";
        }

        return "-" + actualHpDamage;
    }

    // 실드 획득 팝업 문구
    public static string FormatShieldGainPopup(int gainedShield)
    {
        if (gainedShield <= 0) return "";
        return "+" + gainedShield + " 실드";
    }

    // HP 회복 팝업 문구
    public static string FormatHealPopup(int healedAmount)
    {
        if (healedAmount <= 0) return "";
        return "+" + healedAmount + " HP";
    }
}
