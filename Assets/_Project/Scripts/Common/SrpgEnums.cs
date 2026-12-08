// 상태이상 4종 (기존 StatusContainer와 그대로 호환)
public enum StatusType
{
    Overclock,  // 공격 피해 +N
    Exposed,    // 받는 피해 +50% (턴 종료 시 -1)
    Weak,       // 가하는 피해 -25% (턴 종료 시 -1)
    Virus       // 턴 종료 시 실드 무시 피해 N 후 -1
}

// 유닛 소속 진영
public enum TeamSide
{
    Ally,
    Enemy
}

// 5x5 전장 타일 지형 종류
public enum TileType
{
    Normal,     // 일반 이동 가능 타일
    Obstacle,   // 이동 불가 장애물
    Cover       // 엄폐 타일 (방어력 +3 보너스)
}

// 스킬 대상 지정 방식
public enum SkillTargetType
{
    Enemy,      // 적 타겟
    Ally,       // 아군 타겟 (본인 포함 가능)
    Self        // 본인 전용
}

// 스킬 효과 종류
public enum SkillEffectType
{
    Damage,
    Heal,
    GainShield,
    Buff,
    Debuff
}

// SRPG 전투 전체 상태
public enum SrpgBattleState
{
    NotStarted,
    WaitingForAllyInput,
    EnemyTurn,
    Victory,
    Defeat
}
