using System;
using System.Collections.Generic;
using UnityEngine;

public class StatusContainer
{
    // 상태이상 종류별로 현재 스택 수를 저장하는 딕셔너리
    private Dictionary<StatusType, int> stacks = new Dictionary<StatusType, int>();


    // 상태이상이 바뀔 때 UI를 갱신하기 위한 이벤트
    public event Action OnChanged;



    // 특정 상태이상의 현재 스택 수 조회 (없으면 0 반환)
    public int GetStacks(StatusType type)
    {
        int value;

        if (stacks.TryGetValue(type, out value))
        {
            return value;
        }

        return 0;
    }




    // 현재 걸려있는 모든 상태이상 딕셔너리 반환 (UI 아이콘 표시용)
    public Dictionary<StatusType, int> GetAllStacks()
    {
        return stacks;
    }



    // 상태이상 스택 추가 또는 감소 (0 이하가 되면 목록에서 제거)
    public void AddStatus(StatusType type, int amount)
    {
        if (amount == 0)
        {
            return;
        }

        int next = Mathf.Max(0, GetStacks(type) + amount);


        if (next == 0)
        {
            stacks.Remove(type);
        }
        else
        {
            stacks[type] = next;
        }

        NotifyChanged();
    }




    // 상태이상 스택을 특정 값으로 직접 설정
    public void SetStatus(StatusType type, int value)
    {
        int clamped = Mathf.Max(0, value);
        if (clamped == 0)
        {
            stacks.Remove(type);
        }
        else
        {
            stacks[type] = clamped;
        }

        NotifyChanged();
    }




    // 전투 종료/초기화 시 모든 상태이상 제거
    public void ClearAll()
    {
        if (stacks.Count == 0)
        {
            return;
        }

        stacks.Clear();
        NotifyChanged();
    }

    // 공격자가 보유 중인 상태이상(Overclock이 있으면 +N, Weak가 있으면 -25%)을 반영해 공격 피해 계산
    public int ModifyOutgoingAttackDamage(int baseDamage)
    {
        int result = baseDamage + GetStacks(StatusType.Overclock);
        if (result < 0)
        {
            result = 0;
        }

        if (GetStacks(StatusType.Weak) > 0)
        {
            result = Mathf.FloorToInt(result * 0.75f);
        }

        return result;
    }




    // 맞는 쪽(피격자)에게 Exposed(취약)가 걸려 있을 때만 +50%가 적용
    public int ModifyIncomingAttackDamage(int incomingDamage)
    {
        if (incomingDamage <= 0)
        {
            return 0;
        }

        if (GetStacks(StatusType.Exposed) > 0)
        {
            return Mathf.FloorToInt(incomingDamage * 1.5f);
        }

        return incomingDamage;
    }

    // 턴 종료 시 호출: Virus 스택만큼 실드 무시 피해를 반환하고,
    // 턴제 디버프(Virus, Exposed, Weak)의 스택을 각각 1씩 감소 (Overclock은 전투 동안 유지)
    public int ProcessTurnEnd()
    {
        bool changed = false;
        int virusDamage = GetStacks(StatusType.Virus);

        if (virusDamage > 0)
        {
            DecrementStack(StatusType.Virus);
            changed = true;
        }

        if (GetStacks(StatusType.Exposed) > 0)
        {
            DecrementStack(StatusType.Exposed);
            changed = true;
        }

        if (GetStacks(StatusType.Weak) > 0)
        {
            DecrementStack(StatusType.Weak);
            changed = true;
        }

        if (changed)
        {
            NotifyChanged();
        }

        return virusDamage;
    }

    private void DecrementStack(StatusType type)
    {
        int next = GetStacks(type) - 1;
        if (next <= 0)
        {
            stacks.Remove(type);
        }
        else
        {
            stacks[type] = next;
        }
    }

    // 구독 중인 UI 등에 변경 알림 발송
    private void NotifyChanged()
    {
        if (OnChanged != null)
        {
            OnChanged.Invoke();
        }
    }
}

