using System.Collections.Generic;

// 속도(SPD)가 높은 유닛부터 1명씩 차례대로 행동하는 개별 턴 순서 큐
public class TurnOrderQueue
{
    public int RoundNumber;

    private List<TacticalUnit> allUnits = new List<TacticalUnit>();
    private List<TacticalUnit> currentRoundQueue = new List<TacticalUnit>();
    private TacticalUnit currentUnit;

    public void Initialize(List<TacticalUnit> units)
    {
        allUnits = units != null ? new List<TacticalUnit>(units) : new List<TacticalUnit>();
        RoundNumber = 0;
        currentRoundQueue.Clear();
        currentUnit = null;
        BuildNextRound();
    }

    public TacticalUnit GetCurrentUnit()
    {
        return currentUnit;
    }

    // 다음 살아있는 유닛으로 턴을 넘김 (라운드가 끝나면 다음 라운드를 SPD 순으로 재정렬)
    public TacticalUnit AdvanceToNextAliveUnit()
    {
        while (true)
        {
            if (currentRoundQueue.Count == 0)
            {
                BuildNextRound();
                if (currentRoundQueue.Count == 0)
                {
                    currentUnit = null;
                    return null;
                }
            }

            TacticalUnit next = currentRoundQueue[0];
            currentRoundQueue.RemoveAt(0);
            if (next != null && !next.IsDead())
            {
                currentUnit = next;
                return currentUnit;
            }
        }
    }

    // 상단 턴 순서 바(UI)에 표시할 다가오는 행동 순서(현재 유닛 포함 최대 count명) 반환
    public List<TacticalUnit> GetUpcomingOrder(int count)
    {
        List<TacticalUnit> result = new List<TacticalUnit>();
        if (count <= 0) return result;

        if (currentUnit != null && !currentUnit.IsDead())
        {
            result.Add(currentUnit);
        }

        for (int i = 0; i < currentRoundQueue.Count && result.Count < count; i++)
        {
            if (currentRoundQueue[i] != null && !currentRoundQueue[i].IsDead())
            {
                result.Add(currentRoundQueue[i]);
            }
        }

        if (result.Count < count)
        {
            List<TacticalUnit> nextRound = BuildSortedAliveList();
            for (int i = 0; i < nextRound.Count && result.Count < count; i++)
            {
                result.Add(nextRound[i]);
            }
        }

        return result;
    }

    private void BuildNextRound()
    {
        RoundNumber++;
        currentRoundQueue = BuildSortedAliveList();
    }

    private List<TacticalUnit> BuildSortedAliveList()
    {
        List<TacticalUnit> alive = new List<TacticalUnit>();
        for (int i = 0; i < allUnits.Count; i++)
        {
            if (allUnits[i] != null && !allUnits[i].IsDead())
            {
                alive.Add(allUnits[i]);
            }
        }

        // 정렬 우선순위: 1) SPD 내림차순, 2) 동속 시 아군 우선, 3) 스폰 순서 오름차순
        alive.Sort((a, b) =>
        {
            int spdCmp = b.Speed.CompareTo(a.Speed);
            if (spdCmp != 0) return spdCmp;

            int teamCmp = a.Team.CompareTo(b.Team);
            if (teamCmp != 0) return teamCmp;

            return a.SpawnOrder.CompareTo(b.SpawnOrder);
        });

        return alive;
    }
}
