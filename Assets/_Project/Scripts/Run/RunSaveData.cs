using System;
using System.Collections.Generic;

// JSON 저장용 개별 카드 항목 (원본 ID + 강화 여부)
[Serializable]
public class SavedCardEntry
{
    public string CardId;
    public bool IsUpgraded;

    public SavedCardEntry()
    {
    }

    public SavedCardEntry(string cardId, bool isUpgraded)
    {
        CardId = cardId;
        IsUpgraded = isUpgraded;
    }
}

// 1막 미니 런 진행 상태 전체를 JSON으로 직렬화하기 위한 데이터 모델
[Serializable]
public class RunSaveData
{
    public bool HasActiveRun;
    public string PlayerName;
    public int PlayerMaxHp;
    public int PlayerCurrentHp;
    public int Credits;
    public int CurrentStageIndex;
    public List<SavedCardEntry> MasterDeck = new List<SavedCardEntry>();
}
