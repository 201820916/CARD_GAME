using System;
using UnityEngine;

// 플레이어와 적이 공통으로 사용하는 전투 단위 (HP, 실드, 상태이상, 피해/회복/사망 처리)
public class Combatant
{
    public string Name { get; private set; }
    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public int Shield { get; private set; }
    public StatusContainer Status { get; private set; }

    public bool IsDead
    {
        get { return CurrentHp <= 0; }
    }

    // UI 및 연출 바인딩용 이벤트
    public event Action<int, int> OnHpChanged;      // (currentHp, maxHp)
    public event Action<int> OnShieldChanged;       // (shield)
    public event Action<int, bool> OnDamaged;       // (actualHpDamage, ignoredShield)
    public event Action<int> OnHealed;              // (actualHealed)
    public event Action<Combatant> OnDied;          // (this)

    public Combatant(string name, int maxHp, int currentHp = -1)
    {
        Name = string.IsNullOrEmpty(name) ? "Unknown" : name;
        MaxHp = Mathf.Max(1, maxHp);
        CurrentHp = currentHp < 0 ? MaxHp : Mathf.Clamp(currentHp, 0, MaxHp);
        Shield = 0;
        Status = new StatusContainer();
    }

    // 피해 적용 (ignoreShield가 false면 실드 먼저 차감 후 남은 피해를 HP에 적용)
    // 반환값: 실제 HP가 깎인 수치
    public int TakeDamage(int amount, bool ignoreShield = false)
    {
        if (IsDead || amount <= 0)
        {
            return 0;
        }

        int remaining = amount;

        if (!ignoreShield && Shield > 0)
        {
            int absorbed = Mathf.Min(Shield, remaining);
            Shield -= absorbed;
            remaining -= absorbed;
            OnShieldChanged?.Invoke(Shield);
        }

        int actualHpDamage = 0;
        if (remaining > 0)
        {
            int prevHp = CurrentHp;
            CurrentHp = Mathf.Max(0, CurrentHp - remaining);
            actualHpDamage = prevHp - CurrentHp;
            OnHpChanged?.Invoke(CurrentHp, MaxHp);
        }

        OnDamaged?.Invoke(actualHpDamage, ignoreShield);

        if (IsDead)
        {
            OnDied?.Invoke(this);
        }

        return actualHpDamage;
    }

    // 실드 획득
    public void GainShield(int amount)
    {
        if (IsDead || amount <= 0)
        {
            return;
        }

        Shield += amount;
        OnShieldChanged?.Invoke(Shield);
    }

    // 턴 시작 시 실드 초기화
    public void ResetShield()
    {
        if (Shield == 0)
        {
            return;
        }

        Shield = 0;
        OnShieldChanged?.Invoke(Shield);
    }

    // HP 회복 (사망 상태에서는 회복 불가, MaxHp 초과 불가)
    // 반환값: 실제 회복된 수치
    public int Heal(int amount)
    {
        if (IsDead || amount <= 0)
        {
            return 0;
        }

        int prevHp = CurrentHp;
        CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
        int actualHealed = CurrentHp - prevHp;

        if (actualHealed > 0)
        {
            OnHpChanged?.Invoke(CurrentHp, MaxHp);
            OnHealed?.Invoke(actualHealed);
        }

        return actualHealed;
    }

    // 턴 종료 시 상태이상 처리 (Virus 실드 무시 피해 적용 + 디버프 스택 -1)
    public int ApplyTurnEndStatuses()
    {
        if (IsDead)
        {
            return 0;
        }

        int virusDamage = Status.ProcessTurnEnd();
        if (virusDamage > 0)
        {
            return TakeDamage(virusDamage, true);
        }

        return 0;
    }

    // 전투 시작/종료 시 실드와 상태이상 초기화
    public void ClearBattleState()
    {
        ResetShield();
        Status.ClearAll();
    }
}
