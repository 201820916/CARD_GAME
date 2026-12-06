using System;
using System.Collections.Generic;

// 1막 미니 런의 개별 스테이지(노드) 정의
[Serializable]
public class RunStageData
{
    public int StageNumber;
    public string StageName;
    public RunNodeType NodeType;
    public List<EnemyData> Enemies = new List<EnemyData>();
    public int BonusCredits;

    public RunStageData()
    {
    }

    public RunStageData(int stageNumber, string stageName, RunNodeType nodeType, List<EnemyData> enemies = null, int bonusCredits = 0)
    {
        StageNumber = stageNumber;
        StageName = stageName;
        NodeType = nodeType;
        Enemies = enemies != null ? new List<EnemyData>(enemies) : new List<EnemyData>();
        BonusCredits = bonusCredits;
    }
}

// 블랙마켓(상점)에서 판매하는 카드 상품 1개 정보
[Serializable]
public class ShopOffer
{
    public CardData Card;
    public int Price;
    public bool IsPurchased;

    public ShopOffer(CardData card, int price)
    {
        Card = card;
        Price = price;
        IsPurchased = false;
    }
}
