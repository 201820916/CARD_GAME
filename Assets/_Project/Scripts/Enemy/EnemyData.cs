using System;
using System.Collections.Generic;
using UnityEngine;

// 적이 한 턴에 수행할 행동 1개를 정의하는 데이터 묶음
[Serializable]
public class EnemyActionData
{
    public string ActionName;                                      // 행동 이름 (공격, 스킬 사용 etc...)
    public EnemyIntentType IntentType = EnemyIntentType.Attack;    // 적 머리 위 의도(Intent) 아이콘 종류
    public List<CardEffects> Effects = new List<CardEffects>();    // 이 행동에서 실행할 효과 목록 (CardEffects 재사용)

    // 의도(Intent) UI에 표시할 기본 공격력 조회 (공격 효과가 없으면 0 반환)
    public int GetPreviewAttackDamage()
    {
        if (Effects == null) return 0;

        for (int i = 0; i < Effects.Count; i++)
        {
            if (Effects[i].EffectType == CardEffectType.Damage)
            {
                return Effects[i].Amount;
            }
        }
        return 0;
    }

    // 의도(Intent) UI에 표시할 연타 횟수 조회 (예: "7 x 2" 표시용)
    public int GetPreviewAttackHits()
    {
        if (Effects == null) return 0;

        for (int i = 0; i < Effects.Count; i++)
        {
            if (Effects[i].EffectType == CardEffectType.Damage)
            {
                return Effects[i].EffectiveRepeatCount;
            }
        }
        return 0;
    }
}

// 유니티 Project 창 우클릭 메뉴에 'ProjectCard > Enemy Data' 생성 항목 추가
[CreateAssetMenu(fileName = "NewEnemyData", menuName = "ProjectCard/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("기본 정보")]
    public string EnemyId;                              // 내부 식별용 고유 ID (예: "guard_drone")
    public string EnemyName;                            // 화면에 표시할 적 이름 (예: "경비 드론")
    public EnemyTier Tier = EnemyTier.Normal;           // 적 등급 (Normal, Elite, Boss)
    public Sprite Artwork;                              // 적 일러스트 (나중에 추가 가능)

    [Header("스탯 & 보상")]
    [Min(1)] public int MaxHp = 30;                     // 최대 체력
    [Min(0)] public int CreditReward = 25;              // 처치 시 획득할 크레딧(골드)

    [Header("행동 패턴")]
    public bool CyclePatternsSequentially = true;       // true면 패턴 순서대로 반복, false면 랜덤 선택
    public List<EnemyActionData> Actions = new List<EnemyActionData>(); // 턴별 행동 목록

    // 현재 턴 번호(turnIndex)에 맞는 이번 턴 행동을 반환
    public EnemyActionData GetActionForTurn(int turnIndex, System.Random rng = null)
    {
        if (Actions == null || Actions.Count == 0)
        {
            return null;
        }

        // 순서 반복 모드이거나 rng가 없으면 0 → 1 → 2 → 0 순환
        if (CyclePatternsSequentially || rng == null)
        {
            int index = Mathf.Abs(turnIndex) % Actions.Count;
            return Actions[index];
        }

        // 랜덤 패턴 모드
        return Actions[rng.Next(Actions.Count)];
    }
}