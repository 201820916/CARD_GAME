using System.Collections.Generic;
using UnityEngine;

// SRPG 아군(최대 4명) 및 적 유닛의 원본 스탯 설계도 (ScriptableObject)
[CreateAssetMenu(fileName = "NewUnitData", menuName = "ProjectSRPG/Unit Data")]
public class UnitData : ScriptableObject
{
    [Header("기본 정보")]
    public string UnitId;
    public string UnitName;
    public string ClassName;
    public TeamSide Team = TeamSide.Ally;
    public Sprite Artwork;

    [Header("전투 스탯")]
    [Min(1)] public int MaxHp = 40;
    [Min(1)] public int Attack = 10;
    [Min(0)] public int Defense = 2;
    [Min(1)] public int Speed = 10;         // SPD가 높을수록 먼저 턴을 잡음
    [Min(1)] public int MoveRange = 2;      // 한 턴에 이동 가능한 타일 수
    [Min(1)] public int AttackRange = 1;    // 기본 공격 사거리 (맨해튼 거리)

    [Header("보유 스킬 목록")]
    public List<SkillData> Skills = new List<SkillData>();
}
