using System;
using System.Collections.Generic;
using UnityEngine;

// 게임 실행 중 덱-손패-폐기 더미를 실제로 돌아다니는 카드 1장
public class CardInstance
{
    // 생성되는 모든 카드 인스턴스에 고유 번호를 붙이기 위한 카운터
    private static int nextInstanceId = 1;

    public int InstanceId; // 이 카드의 고유 ID
    public CardData Data; // 참조하는 원본 카드 데이터(scriptableObject)

    public bool IsUpgraded; // 업그레이드 여부



    // 전투 중 임시 코스트 변경용
    public bool HasTemporaryCost;
    public int TemporaryCost;


    // 생성자: 원본 CardData를 받아 새 런타임 카드를 만듦
    public CardInstance(CardData data, bool isUpgraded = false)
    {
        if (data == null)
        {
            throw new ArgumentNullException("data");
        }

        InstanceId = nextInstanceId;
        nextInstanceId++;

        Data = data;
        IsUpgraded = isUpgraded;
        HasTemporaryCost = false;
        TemporaryCost = 0;
    }


    // 화면에 표시할 카드 이름 반환 (강화면 뒤에 '+' 자동 포함)
    public string GetDisplayName()
    {
        if (Data == null) return "Unknown";
        return Data.GetDisplayName(IsUpgraded);
    }




    // 화면에 표시할 카드 설명 반환
    public string GetDescription()
    {
        if (Data == null) return "";
        return Data.GetDescription(IsUpgraded);
    }





    // 현재 실제 사용할 코스트 반환 (임시 코스트가 설정되어 있으면 그 값을 우선 사용)
    public int GetCost()
    {
        if (HasTemporaryCost)
        {
            return TemporaryCost;
        }
        if (Data == null) return 0;
        return Data.GetCost(IsUpgraded);
    }






    // 카드 분류(Attack, Skill, Power) 반환
    public CardType GetCardType()
    {
        if (Data == null) return CardType.Attack;
        return Data.CardType;
    }




    // 카드 대상(SingleEnemy, MultiEnemy, Self) 반환
    public CardTargetType GetTargetType()
    {
        if (Data == null) return CardTargetType.SingleEnemy;
        return Data.TargetType;
    }






    // 사용 후 소멸 여부 반환
    public bool GetIsExhaust()
    {
        if (Data == null) return false;
        return Data.IsExhaust;
    }




    // 현재 적용할 효과 리스트 반환 (강화 여부에 따라 기본/강화 효과 선택)
    public List<CardEffects> GetEffects()
    {
        if (Data == null) return new List<CardEffects>();
        return Data.GetEffects(IsUpgraded);
    }




    // 카드를 강화(+) 상태로 변경 (이미 강화되어 있으면 false 반환)
    public bool Upgrade()
    {
        if (IsUpgraded)
        {
            return false;
        }
        IsUpgraded = true;
        return true;
    }



    // 전투 중 임시로 코스트를 변경할 때 사용 (0 미만 방지)
    public void SetTemporaryCost(int cost)
    {
        HasTemporaryCost = true;
        TemporaryCost = Mathf.Max(0, cost);
    }



    // 전투가 끝나거나 턴이 초기화될 때 임시 코스트 변경 해제
    public void ClearTemporaryModifiers()
    {
        HasTemporaryCost = false;
        TemporaryCost = 0;
    }
}
