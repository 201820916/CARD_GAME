// 1막 미니 런의 노드 종류
public enum RunNodeType
{
    NormalBattle,
    EliteBattle,
    BossBattle,
    Rest,
    Shop
}

// 런 전체의 현재 화면/진행 상태
public enum RunState
{
    NotStarted,
    InBattle,
    BattleReward,
    RestNode,
    ShopNode,
    RunVictory,
    RunDefeat
}
