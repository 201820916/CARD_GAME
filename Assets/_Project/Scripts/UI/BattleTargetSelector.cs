using System;
using System.Collections.Generic;

// 전장에서 현재 조준 중인 단일 타겟 적을 관리하고, 타겟 사망 시 자동으로 다음 생존 적을 선택하는 순수 C# 컨트롤러
public class BattleTargetSelector
{
    private BattleManager battle;
    private EnemyUnit selectedTarget;

    // 현재 타겟이 변경되었을 때 UI 하이라이트를 갱신하기 위한 이벤트
    public event Action<EnemyUnit> OnTargetChanged;

    // 전투 매니저를 바인딩하고 첫 생존 적을 기본 타겟으로 지정
    public void Bind(BattleManager battleManager)
    {
        battle = battleManager;
        selectedTarget = null;
        EnsureValidTarget();
    }

    // 현재 선택된 타겟 반환 (죽었거나 null이면 자동으로 생존 적 재선택)
    public EnemyUnit GetSelectedTarget()
    {
        EnsureValidTarget();
        return selectedTarget;
    }

    // 사용자가 특정 적을 클릭/탭했을 때 타겟 변경
    public bool SelectTarget(EnemyUnit target)
    {
        if (battle == null || target == null || target.IsDead)
        {
            return false;
        }

        if (!battle.Enemies.Contains(target))
        {
            return false;
        }

        if (selectedTarget == target)
        {
            return true;
        }

        selectedTarget = target;
        NotifyChanged();
        return true;
    }

    // 현재 타겟이 죽었거나 없을 경우 살아있는 첫 번째 적을 자동 선택
    public void EnsureValidTarget()
    {
        if (battle == null)
        {
            if (selectedTarget != null)
            {
                selectedTarget = null;
                NotifyChanged();
            }
            return;
        }

        if (selectedTarget != null && !selectedTarget.IsDead && battle.Enemies.Contains(selectedTarget))
        {
            return;
        }

        EnemyUnit next = null;
        List<EnemyUnit> alive = battle.GetAliveEnemies();
        if (alive.Count > 0)
        {
            next = alive[0];
        }

        if (selectedTarget != next)
        {
            selectedTarget = next;
            NotifyChanged();
        }
    }

    // 선택된 카드를 현재 타겟(또는 타겟 불필요 시 null)으로 사용 시도
    public bool TryPlayCardWithCurrentTarget(CardInstance card)
    {
        if (battle == null || card == null)
        {
            return false;
        }

        EnemyUnit target = null;
        if (card.GetTargetType() == CardTargetType.SingleEnemy)
        {
            target = GetSelectedTarget();
            if (target == null)
            {
                return false;
            }
        }

        bool played = battle.TryPlayCard(card, target);
        EnsureValidTarget();
        return played;
    }

    private void NotifyChanged()
    {
        if (OnTargetChanged != null)
        {
            OnTargetChanged.Invoke(selectedTarget);
        }
    }
}
