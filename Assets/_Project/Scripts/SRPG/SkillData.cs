using UnityEngine;

// SRPG 유닛이 사용하는 액티브 스킬 1개의 원본 설계도 (ScriptableObject)
[CreateAssetMenu(fileName = "NewSkillData", menuName = "ProjectSRPG/Skill Data")]
public class SkillData : ScriptableObject
{
    [Header("기본 정보")]
    public string SkillId;
    public string SkillName;
    [TextArea(2, 3)] public string Description;

    [Header("효과 설정")]
    public SkillEffectType EffectType = SkillEffectType.Damage;
    public SkillTargetType TargetType = SkillTargetType.Enemy;
    public StatusType StatusType = StatusType.Exposed;
    public int Power = 10;          // 피해량, 회복량, 실드량 또는 상태이상 스택

    [Header("사거리 & 범위 & 쿨타임")]
    [Min(0)] public int MinRange = 1;
    [Min(0)] public int MaxRange = 2;
    [Min(0)] public int AreaRadius = 0;     // 0이면 단일 타일, 1이면 대상 중심 십자(맨해튼 1) 광역
    [Min(0)] public int CooldownTurns = 2;  // 사용 후 재사용 대기 턴 수
}
