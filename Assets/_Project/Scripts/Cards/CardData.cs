using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewCardData", menuName = "ProjectCard/Card Data")]
public class CardData : ScriptableObject
{
    [Header("기본 정보")]
    public string CardID; // 내부 식별용 고유 I
    public string CardName; // 화면에 표시할 카드 이름
    public CardType CardType = CardType.Attack; // 카드 분류 (Attack, Skill, Power)
    public CardTargetType TargetType = CardTargetType.SingleEnemy;  // 카드의 사용 대상
    public CardRarity Rarity = CardRarity.Normal; // 카드 등급
    public Sprite Artwork; // 카드 일러스트(나중에)


    [Header("코스트 & 테트리스 블록 모양")]
    [Min(0)] public int Cost = 1;                           // 에너지 소비량
    public BlockShapeType ShapeType = BlockShapeType.Domino1x2; // 그리드 블록 모양 프리셋
    public Vector2Int[] CustomShapeCells;                   // ShapeType이 Custom일 때 직접 입력할 좌표
    public bool IsExhaust;                                  // 사용 후 이번 전투에서 소멸할지 여부



    [Header("기본 설명 & 효과")]
    [TextArea(2, 4)] public string Description;             // 카드 설명 문구
    public List<CardEffects> Effects = new List<CardEffects>(); // 실행할 효과 블록 목록



    [Header("강화(+) 시 변경값")]
    public bool HasUpgradeOverride;                         // 강화 시 별도 수치/효과를 적용할지 여부
    [Min(0)] public int UpgradedCost = 1;                   // 강화 후 코스트
    [TextArea(2, 4)] public string UpgradedDescription;     // 강화 후 설명 문구
    public List<CardEffects> UpgradedEffects = new List<CardEffects>(); // 강화 후 효과 목록


    // 강화 여부에 따라 화면 표시용 이름 반환 (강화면 뒤에 '+' 붙임)
    public string GetDisplayName(bool isUpgraded)
    {
        if (isUpgraded)
        {
            return CardName + "+";
        }
        return CardName;
    }



    // 강화 여부에 따른 실제 사용 코스트 반환
    public int GetCost(bool isUpgraded)
    {
        if (isUpgraded && HasUpgradeOverride)
        {
            return UpgradedCost;
        }
        return Cost;
    }



    // 강화 여부에 따라 카드 설명 문구 반환
    public string GetDescription(bool isUpgraded)
    {
        if (isUpgraded && HasUpgradeOverride && !string.IsNullOrEmpty(UpgradedDescription))
        {
            return UpgradedDescription;
        }
        return Description;
    }


    // 카드의 기본 테트리스 블록 좌표 배열 반환 (Custom이면 정규화, 아니면 프리셋 사용)
    public Vector2Int[] GetBaseBlockCells()
    {
        if (ShapeType == BlockShapeType.Custom && CustomShapeCells != null && CustomShapeCells.Length > 0)
        {
            return BlockShapeUtility.Normalize(CustomShapeCells);
        }
        return BlockShapeUtility.GetPresetCells(ShapeType);
    }

}
