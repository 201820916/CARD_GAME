using System.Collections.Generic;
using System.Text;

// 전투 UI에 표시할 문자열(HP, 실드, 상태이상, 적 의도)을 일관되게 포맷하는 순수 C# 헬퍼
public static class BattleUiFormatter
{
    // HP 표시 문자열 생성 (예: "70 / 70")
    public static string FormatHp(int currentHp, int maxHp)
    {
        return currentHp + " / " + maxHp;
    }

    // 실드 표시 문자열 생성 (실드가 0이면 빈 문자열 반환)
    public static string FormatShield(int shield)
    {
        if (shield <= 0)
        {
            return "";
        }
        return "SHIELD " + shield;
    }

    // 에너지 표시 문자열 생성 (예: "3 / 3")
    public static string FormatEnergy(int currentEnergy, int maxEnergy)
    {
        return currentEnergy + " / " + maxEnergy;
    }

    // 상태이상 딕셔너리를 한 줄 요약 문자열로 변환 (예: "오버클럭 2  취약 1")
    public static string FormatStatuses(StatusContainer status)
    {
        if (status == null)
        {
            return "";
        }

        Dictionary<StatusType, int> all = status.GetAllStacks();
        if (all == null || all.Count == 0)
        {
            return "";
        }

        StringBuilder sb = new StringBuilder();
        AppendStatus(sb, status, StatusType.Overclock, "오버클럭");
        AppendStatus(sb, status, StatusType.Exposed, "취약");
        AppendStatus(sb, status, StatusType.Weak, "약화");
        AppendStatus(sb, status, StatusType.Virus, "바이러스");
        return sb.ToString();
    }

    // 적 머리 위 의도(Intent) 미리보기 문자열 생성
    public static string FormatEnemyIntent(EnemyUnit enemy, Combatant player)
    {
        if (enemy == null || enemy.IsDead || enemy.CurrentIntent == null)
        {
            return "";
        }

        EnemyActionData intent = enemy.CurrentIntent;
        int dmg = enemy.GetPreviewDamage(player);
        int hits = enemy.GetPreviewHits();

        string attackPart = "";
        if (dmg > 0)
        {
            attackPart = hits > 1 ? ("공격 " + dmg + " x " + hits) : ("공격 " + dmg);
        }

        switch (intent.IntentType)
        {
            case EnemyIntentType.Attack:
                return string.IsNullOrEmpty(attackPart) ? "공격" : attackPart;
            case EnemyIntentType.Defend:
                return "방어";
            case EnemyIntentType.Buff:
                return "버프";
            case EnemyIntentType.Debuff:
                return "디버프";
            case EnemyIntentType.AttackAndDefend:
                return string.IsNullOrEmpty(attackPart) ? "공격+방어" : (attackPart + " + 방어");
            case EnemyIntentType.AttackAndDebuff:
                return string.IsNullOrEmpty(attackPart) ? "공격+디버프" : (attackPart + " + 디버프");
            default:
                return intent.ActionName != null ? intent.ActionName : "";
        }
    }

    // 카드 분류 한글 라벨 반환
    public static string FormatCardType(CardType cardType)
    {
        switch (cardType)
        {
            case CardType.Attack: return "공격";
            case CardType.Skill: return "스킬";
            case CardType.Power: return "파워";
            default: return "";
        }
    }

    private static void AppendStatus(StringBuilder sb, StatusContainer status, StatusType type, string label)
    {
        int stacks = status.GetStacks(type);
        if (stacks <= 0)
        {
            return;
        }

        if (sb.Length > 0)
        {
            sb.Append("  ");
        }
        sb.Append(label);
        sb.Append(" ");
        sb.Append(stacks);
    }
}
