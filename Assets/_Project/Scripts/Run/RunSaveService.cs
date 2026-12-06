using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// RunManager 상태를 로컬 JSON 파일로 자동 저장·복원·삭제하는 순수 C# 서비스
public static class RunSaveService
{
    public const string DefaultSaveFileName = "project_card_run_save.json";

    // 기본 저장 경로 (Application.persistentDataPath 기준)
    public static string GetDefaultSavePath()
    {
        return Path.Combine(Application.persistentDataPath, DefaultSaveFileName);
    }

    // 현재 RunManager 상태에서 저장용 스냅샷 생성
    public static RunSaveData BuildSaveData(RunManager run)
    {
        RunSaveData data = new RunSaveData();
        if (run == null || run.Player == null || run.Deck == null)
        {
            data.HasActiveRun = false;
            return data;
        }

        bool isActive = run.State == RunState.InBattle
            || run.State == RunState.BattleReward
            || run.State == RunState.RestNode
            || run.State == RunState.ShopNode;

        data.HasActiveRun = isActive;
        data.PlayerName = run.Player.Name;
        data.PlayerMaxHp = run.Player.MaxHp;
        data.PlayerCurrentHp = run.Player.CurrentHp;
        data.Credits = run.Credits;
        // 전투 보상 화면에서 저장된 경우, 이어하기 시 다음 스테이지부터 재개되도록 보정
        data.CurrentStageIndex = run.State == RunState.BattleReward
            ? (run.CurrentStageIndex + 1)
            : run.CurrentStageIndex;

        List<CardInstance> deck = run.Deck.GetMasterDeck();
        data.MasterDeck = new List<SavedCardEntry>(deck.Count);
        for (int i = 0; i < deck.Count; i++)
        {
            if (deck[i] != null && deck[i].Data != null)
            {
                data.MasterDeck.Add(new SavedCardEntry(deck[i].Data.CardID, deck[i].IsUpgraded));
            }
        }

        return data;
    }

    public static string Serialize(RunSaveData data)
    {
        if (data == null) return "";
        return JsonUtility.ToJson(data, true);
    }

    public static RunSaveData Deserialize(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonUtility.FromJson<RunSaveData>(json);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static bool SaveToFile(string filePath, RunSaveData data)
    {
        if (string.IsNullOrEmpty(filePath) || data == null) return false;
        try
        {
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(filePath, Serialize(data));
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static RunSaveData LoadFromFile(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
        try
        {
            string json = File.ReadAllText(filePath);
            RunSaveData data = Deserialize(json);
            if (data != null && data.HasActiveRun)
            {
                return data;
            }
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static bool HasValidSave(string filePath)
    {
        return LoadFromFile(filePath) != null;
    }

    public static void DeleteSaveFile(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;
        try
        {
            File.Delete(filePath);
        }
        catch (Exception)
        {
            // 파일 삭제 실패 시 무시
        }
    }
}
