using UnityEngine;
using System;
using UnityEngine.UIElements;


[Serializable]
public struct CardEffects
{
    
    public CardEffectType EffectType;
    // 효과 종류
    
    public int Amount;
    // 효과의 수치(ex 피해량, 실드량, 상태 이상 스택 etc..)
    
    [Min(1)] public int RepeatCount;
    // 효과 반복 횟수(연타공격시 2이상, 일반 효과 1, 1미만 입력 방지)
    
    public StatusType StatusType;
    // EffectType이 버프 or 디버프일때 부여할 상태 이상 종류
    
    public bool ApplyToSelf;
    // 플레이어 자신에게 적용 가능함 여부


    // struct는 새로 추가될 때 RepeatCount가 기본값 0으로 초기화될 수 있음
    // 실제 전투에서 사용할 때 최소 1회 이상 실행되도록 안전하게 보정해서 반환
    public int EffectiveRepeatCount
    {
        get
        {
            if (RepeatCount < 1)
            {
                return 1;
            }
            else
            {
                return RepeatCount;
            }
        }
    }
}
