using System;

// 전투 중 적 1체의 런타임 상태(HP/실드/상태이상)와 턴별 의도(Intent) 관리
public class EnemyUnit : Combatant
{
    public EnemyData Data { get; private set; }
    public int TurnIndex { get; private set; }
    public EnemyActionData CurrentIntent { get; private set; }

    // 적의 다음 의도가 갱신될 때 UI에 알리는 이벤트
    public event Action<EnemyActionData> OnIntentChanged;

    public EnemyUnit(EnemyData data)
        : base(data != null ? data.EnemyName : "Unknown", data != null ? data.MaxHp : 1)
    {
        if (data == null)
        {
            throw new ArgumentNullException("data");
        }

        Data = data;
        TurnIndex = 0;
        CurrentIntent = null;
    }

    // 현재 턴 패턴을 결정하고 다음 턴 인덱스로 진행
    public EnemyActionData DecideNextIntent(System.Random rng = null)
    {
        if (IsDead)
        {
            CurrentIntent = null;
            OnIntentChanged?.Invoke(null);
            return null;
        }

        CurrentIntent = Data.GetActionForTurn(TurnIndex, rng);
        TurnIndex++;
        OnIntentChanged?.Invoke(CurrentIntent);
        return CurrentIntent;
    }

    // 의도(Intent) UI에 표시할 예상 공격력 (적의 Overclock/Weak + 플레이어의 Exposed 반영)
    public int GetPreviewDamage(Combatant target = null)
    {
        if (CurrentIntent == null)
        {
            return 0;
        }

        int baseDamage = CurrentIntent.GetPreviewAttackDamage();
        if (baseDamage <= 0)
        {
            return 0;
        }

        int damage = Status.ModifyOutgoingAttackDamage(baseDamage);
        if (target != null)
        {
            damage = target.Status.ModifyIncomingAttackDamage(damage);
        }

        return damage;
    }

    // 의도(Intent) UI에 표시할 연타 횟수 (공격 의도가 아니면 0)
    public int GetPreviewHits()
    {
        if (CurrentIntent == null)
        {
            return 0;
        }

        return CurrentIntent.GetPreviewAttackHits();
    }
}
