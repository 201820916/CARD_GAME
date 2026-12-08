using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 5x5 SRPG 전투 씬 전체(SPD 턴 순서 바, 타일 보드, 4인 파티 정보, 커맨드 바, 적 턴 연출)를 총괄
public class SrpgBattleSceneController : MonoBehaviour
{
    private enum CommandMode
    {
        None,
        Move,
        BasicAttack,
        Skill
    }

    [Header("유닛 데이터 (아군 최대 4명 / 적 최대 4명)")]
    public List<UnitData> AllyPartyData = new List<UnitData>();
    public List<UnitData> EnemyEncounterData = new List<UnitData>();
    public float EnemyTurnDelay = 0.45f;
    public bool StartBattleAutomatically = true;

    [Header("상단 HUD")]
    public TMP_Text RoundText;
    public TMP_Text TurnOrderText;
    public Button MuteButton;
    public TMP_Text MuteButtonText;

    [Header("5x5 그리드 타일 뷰 (25개)")]
    public List<GridTileView> TileViews = new List<GridTileView>();
    public TMP_FontAsset UiFont;

    [Header("좌측 정보 패널")]
    public TMP_Text ActiveUnitInfoText;
    public TMP_Text PartyStatusText;
    public TMP_Text BattleLogText;

    [Header("하단 커맨드 버튼")]
    public Button MoveButton;
    public Button UndoMoveButton;
    public Button AttackButton;
    public Button Skill1Button;
    public TMP_Text Skill1ButtonText;
    public Button Skill2Button;
    public TMP_Text Skill2ButtonText;
    public Button WaitButton;

    [Header("결과 팝업 & 오디오")]
    public GameObject ResultPanel;
    public TMP_Text ResultTitleText;
    public Button RestartButton;
    public BattleAudioManager AudioManager;

    private TacticalBattleManager battleManager;
    private Dictionary<Vector2Int, GridTileView> tileLookup = new Dictionary<Vector2Int, GridTileView>();
    private CommandMode currentMode = CommandMode.None;
    private SkillData selectedSkill = null;
    private List<string> recentLogs = new List<string>();
    private Coroutine enemyTurnCoroutine;
    private System.Action<bool> onBattleFinishedCallback;
    private bool lastBattleVictory = false;

    public void SetBattleFinishedCallback(System.Action<bool> callback)
    {
        onBattleFinishedCallback = callback;
    }

    private void Start()
    {
        BuildTileLookup();
        BindButtons();
        RefreshMuteLabel();
        if (StartBattleAutomatically)
        {
            StartNewBattle();
        }
    }

    private void OnDestroy()
    {
        UnbindBattleEvents();
        UnbindButtons();
    }

    public void StartNewBattle()
    {
        if (enemyTurnCoroutine != null)
        {
            StopCoroutine(enemyTurnCoroutine);
            enemyTurnCoroutine = null;
        }

        UnbindBattleEvents();
        recentLogs.Clear();
        currentMode = CommandMode.None;
        selectedSkill = null;

        if (ResultPanel != null) ResultPanel.SetActive(false);

        // 5x5 전장 + 기본 장애물/엄폐 배치
        SrpgGridMap map = new SrpgGridMap(5, 5);
        map.SetTileType(new Vector2Int(2, 1), TileType.Obstacle);
        map.SetTileType(new Vector2Int(2, 3), TileType.Obstacle);
        map.SetTileType(new Vector2Int(1, 2), TileType.Cover);
        map.SetTileType(new Vector2Int(3, 2), TileType.Cover);

        List<TacticalUnit> units = new List<TacticalUnit>();
        Vector2Int[] allySpawns = new Vector2Int[]
        {
            new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 3), new Vector2Int(0, 4)
        };
        Vector2Int[] enemySpawns = new Vector2Int[]
        {
            new Vector2Int(4, 0), new Vector2Int(4, 1), new Vector2Int(4, 3), new Vector2Int(4, 4)
        };

        int spawnOrder = 0;
        for (int i = 0; i < AllyPartyData.Count && i < 4; i++)
        {
            if (AllyPartyData[i] != null)
            {
                TacticalUnit u = new TacticalUnit(AllyPartyData[i], allySpawns[i], spawnOrder++);
                BindUnitEvents(u);
                units.Add(u);
            }
        }
        for (int i = 0; i < EnemyEncounterData.Count && i < 4; i++)
        {
            if (EnemyEncounterData[i] != null)
            {
                TacticalUnit u = new TacticalUnit(EnemyEncounterData[i], enemySpawns[i], spawnOrder++);
                BindUnitEvents(u);
                units.Add(u);
            }
        }

        battleManager = new TacticalBattleManager();
        battleManager.OnBattleStateChanged += HandleBattleStateChanged;
        battleManager.OnActiveUnitChanged += HandleActiveUnitChanged;
        battleManager.OnUnitMoved += HandleUnitMoved;
        battleManager.OnBattleLog += HandleBattleLog;

        battleManager.StartBattle(map, units);
        RefreshAllUi();
    }

    private void BuildTileLookup()
    {
        tileLookup.Clear();
        int idx = 0;
        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                if (idx < TileViews.Count && TileViews[idx] != null)
                {
                    Vector2Int coord = new Vector2Int(x, y);
                    TileViews[idx].Initialize(coord, HandleTileClicked, UiFont);
                    tileLookup[coord] = TileViews[idx];
                }
                idx++;
            }
        }
    }

    private void BindButtons()
    {
        if (MoveButton != null) MoveButton.onClick.AddListener(HandleMoveOrUndoClicked);
        if (UndoMoveButton != null) UndoMoveButton.onClick.AddListener(HandleUndoMoveClicked);
        if (AttackButton != null) AttackButton.onClick.AddListener(SelectAttackMode);
        if (Skill1Button != null) Skill1Button.onClick.AddListener(() => SelectSkillMode(0));
        if (Skill2Button != null) Skill2Button.onClick.AddListener(() => SelectSkillMode(1));
        if (WaitButton != null) WaitButton.onClick.AddListener(HandleWaitClicked);
        if (RestartButton != null) RestartButton.onClick.AddListener(HandleResultActionClicked);
        if (MuteButton != null) MuteButton.onClick.AddListener(HandleMuteClicked);
    }

    private void HandleResultActionClicked()
    {
        if (onBattleFinishedCallback != null)
        {
            onBattleFinishedCallback.Invoke(lastBattleVictory);
        }
        else
        {
            StartNewBattle();
        }
    }

    private void UnbindButtons()
    {
        if (MoveButton != null) MoveButton.onClick.RemoveAllListeners();
        if (UndoMoveButton != null) UndoMoveButton.onClick.RemoveAllListeners();
        if (AttackButton != null) AttackButton.onClick.RemoveAllListeners();
        if (Skill1Button != null) Skill1Button.onClick.RemoveAllListeners();
        if (Skill2Button != null) Skill2Button.onClick.RemoveAllListeners();
        if (WaitButton != null) WaitButton.onClick.RemoveAllListeners();
        if (RestartButton != null) RestartButton.onClick.RemoveAllListeners();
        if (MuteButton != null) MuteButton.onClick.RemoveAllListeners();
    }

    private void BindUnitEvents(TacticalUnit unit)
    {
        unit.OnDamaged += HandleUnitDamaged;
        unit.OnHealed += HandleUnitHealed;
    }

    private void UnbindBattleEvents()
    {
        if (battleManager != null)
        {
            battleManager.OnBattleStateChanged -= HandleBattleStateChanged;
            battleManager.OnActiveUnitChanged -= HandleActiveUnitChanged;
            battleManager.OnUnitMoved -= HandleUnitMoved;
            battleManager.OnBattleLog -= HandleBattleLog;

            for (int i = 0; i < battleManager.AllUnits.Count; i++)
            {
                if (battleManager.AllUnits[i] != null)
                {
                    battleManager.AllUnits[i].OnDamaged -= HandleUnitDamaged;
                    battleManager.AllUnits[i].OnHealed -= HandleUnitHealed;
                }
            }
        }
    }

    private void HandleMoveOrUndoClicked()
    {
        if (battleManager != null && UndoMoveButton == null && battleManager.CanUndoMove())
        {
            HandleUndoMoveClicked();
            return;
        }
        SelectMoveMode();
    }

    private void HandleUndoMoveClicked()
    {
        if (battleManager == null || !battleManager.TryUndoMoveActiveUnit()) return;
        if (AudioManager != null) AudioManager.PlayClick();
        currentMode = CommandMode.Move;
        selectedSkill = null;
        RefreshAllUi();
    }

    private void SelectMoveMode()
    {
        if (battleManager == null || battleManager.State != SrpgBattleState.WaitingForAllyInput) return;
        currentMode = CommandMode.Move;
        selectedSkill = null;
        if (AudioManager != null) AudioManager.PlayClick();
        RefreshAllUi();
    }

    private void SelectAttackMode()
    {
        if (battleManager == null || battleManager.State != SrpgBattleState.WaitingForAllyInput) return;
        currentMode = CommandMode.BasicAttack;
        selectedSkill = null;
        if (AudioManager != null) AudioManager.PlayClick();
        RefreshAllUi();
    }

    private void SelectSkillMode(int skillIndex)
    {
        if (battleManager == null || battleManager.State != SrpgBattleState.WaitingForAllyInput) return;
        TacticalUnit active = battleManager.GetActiveUnit();
        if (active == null || skillIndex < 0 || skillIndex >= active.Skills.Count) return;

        SkillData skill = active.Skills[skillIndex];
        if (!active.IsSkillReady(skill)) return;

        if (skill.TargetType == SkillTargetType.Self)
        {
            if (battleManager.TryUseSkill(skill, active.Position))
            {
                if (AudioManager != null) AudioManager.PlayShieldGain();
                currentMode = CommandMode.None;
                selectedSkill = null;
                CheckAutoEndTurn();
                RefreshAllUi();
            }
            return;
        }

        currentMode = CommandMode.Skill;
        selectedSkill = skill;
        if (AudioManager != null) AudioManager.PlayClick();
        RefreshAllUi();
    }

    private void HandleWaitClicked()
    {
        if (battleManager == null || battleManager.State != SrpgBattleState.WaitingForAllyInput) return;
        if (AudioManager != null) AudioManager.PlayClick();
        currentMode = CommandMode.None;
        selectedSkill = null;
        battleManager.EndActiveUnitTurn();
        RefreshAllUi();
    }

    private void HandleTileClicked(Vector2Int coord)
    {
        if (battleManager == null || battleManager.State != SrpgBattleState.WaitingForAllyInput) return;

        bool executed = false;
        if (currentMode == CommandMode.Move)
        {
            executed = battleManager.TryMoveActiveUnit(coord);
            if (executed)
            {
                if (AudioManager != null) AudioManager.PlayClick();
                currentMode = CommandMode.BasicAttack; // 이동 후 바로 공격 사거리 표시
            }
        }
        else if (currentMode == CommandMode.BasicAttack)
        {
            executed = battleManager.TryBasicAttack(coord);
            if (executed)
            {
                currentMode = CommandMode.None;
                CheckAutoEndTurn();
            }
        }
        else if (currentMode == CommandMode.Skill && selectedSkill != null)
        {
            executed = battleManager.TryUseSkill(selectedSkill, coord);
            if (executed)
            {
                currentMode = CommandMode.None;
                selectedSkill = null;
                CheckAutoEndTurn();
            }
        }

        if (executed)
        {
            RefreshAllUi();
        }
    }

    // 이동과 행동을 모두 마쳤으면 자동으로 다음 SPD 유닛으로 턴 전환
    private void CheckAutoEndTurn()
    {
        if (battleManager == null || battleManager.State != SrpgBattleState.WaitingForAllyInput) return;
        TacticalUnit active = battleManager.GetActiveUnit();
        if (active != null && active.HasMovedThisTurn && active.HasActedThisTurn)
        {
            battleManager.EndActiveUnitTurn();
        }
    }

    private void HandleBattleStateChanged(SrpgBattleState state)
    {
        if (state == SrpgBattleState.EnemyTurn)
        {
            currentMode = CommandMode.None;
            selectedSkill = null;
            if (enemyTurnCoroutine != null) StopCoroutine(enemyTurnCoroutine);
            enemyTurnCoroutine = StartCoroutine(RunEnemyTurnDelayed());
        }
        else if (state == SrpgBattleState.WaitingForAllyInput)
        {
            currentMode = CommandMode.Move; // 내 턴 시작 시 이동 가능 칸을 기본 표시
            selectedSkill = null;
        }
        else if (state == SrpgBattleState.Victory || state == SrpgBattleState.Defeat)
        {
            lastBattleVictory = (state == SrpgBattleState.Victory);
            if (ResultPanel != null) ResultPanel.SetActive(true);
            if (ResultTitleText != null)
            {
                ResultTitleText.text = lastBattleVictory ? "전투 승리!" : "전투 패배...";
            }
            if (RestartButton != null)
            {
                TMP_Text btnLabel = RestartButton.GetComponentInChildren<TMP_Text>();
                if (btnLabel != null)
                {
                    btnLabel.text = onBattleFinishedCallback != null ? "필드로 복귀" : "다시 도전";
                }
            }
            if (AudioManager != null)
            {
                if (lastBattleVictory) AudioManager.PlayVictory();
                else AudioManager.PlayDefeat();
            }
        }

        RefreshAllUi();
    }

    private IEnumerator RunEnemyTurnDelayed()
    {
        yield return new WaitForSeconds(EnemyTurnDelay);
        enemyTurnCoroutine = null;
        if (battleManager != null && battleManager.State == SrpgBattleState.EnemyTurn)
        {
            battleManager.ExecuteEnemyTurnStep();
            RefreshAllUi();
        }
    }

    private void HandleActiveUnitChanged(TacticalUnit unit)
    {
        RefreshAllUi();
    }

    private void HandleUnitMoved(TacticalUnit unit, Vector2Int from, Vector2Int to)
    {
        RefreshAllUi();
    }

    private void HandleUnitDamaged(TacticalUnit unit, int actualHpDamage, bool ignoredShield)
    {
        GridTileView tile;
        if (tileLookup.TryGetValue(unit.Position, out tile))
        {
            string msg = BattleJuiceHelper.FormatDamagePopup(actualHpDamage, ignoredShield);
            Color col = actualHpDamage <= 0 ? new Color(0.35f, 0.9f, 1f, 1f) : new Color(1f, 0.3f, 0.38f, 1f);
            tile.SpawnPopup(msg, col);
        }
        if (AudioManager != null) AudioManager.PlayAttackHit();
    }

    private void HandleUnitHealed(TacticalUnit unit, int healed)
    {
        GridTileView tile;
        if (tileLookup.TryGetValue(unit.Position, out tile))
        {
            tile.SpawnPopup(BattleJuiceHelper.FormatHealPopup(healed), new Color(0.25f, 1f, 0.55f, 1f));
        }
        if (AudioManager != null) AudioManager.PlayHeal();
    }

    private void HandleBattleLog(string line)
    {
        recentLogs.Add(line);
        if (recentLogs.Count > 4) recentLogs.RemoveAt(0);
    }

    private void HandleMuteClicked()
    {
        if (AudioManager != null) AudioManager.ToggleMute();
        RefreshMuteLabel();
    }

    private void RefreshMuteLabel()
    {
        if (MuteButtonText == null) return;
        bool muted = AudioManager != null && AudioManager.GetIsMuted();
        MuteButtonText.text = muted ? "SFX OFF" : "SFX ON";
    }

    private void RefreshAllUi()
    {
        if (battleManager == null || battleManager.Map == null) return;

        TacticalUnit active = battleManager.GetActiveUnit();
        bool isAllyTurn = battleManager.State == SrpgBattleState.WaitingForAllyInput && active != null;

        // 1) 상단 라운드 & SPD 턴 순서 바
        if (RoundText != null)
        {
            RoundText.text = "ROUND " + battleManager.TurnQueue.RoundNumber;
        }
        if (TurnOrderText != null)
        {
            List<TacticalUnit> order = battleManager.GetUpcomingTurnOrder(6);
            StringBuilder sb = new StringBuilder();
            sb.Append("턴 순서: ");
            for (int i = 0; i < order.Count; i++)
            {
                if (i > 0) sb.Append("  →  ");
                string tag = order[i].Team == TeamSide.Ally ? "[아군]" : "[적]";
                if (i == 0) sb.Append("▶ ");
                sb.Append(tag);
                sb.Append(order[i].UnitName);
                sb.Append("(");
                sb.Append(order[i].Speed);
                sb.Append(")");
            }
            TurnOrderText.text = sb.ToString();
        }

        // 2) 5x5 타일 하이라이트 계산
        HashSet<Vector2Int> highlighted = new HashSet<Vector2Int>();
        TileHighlightMode highlightMode = TileHighlightMode.None;
        if (isAllyTurn)
        {
            if (currentMode == CommandMode.Move)
            {
                highlightMode = TileHighlightMode.Move;
                List<Vector2Int> list = battleManager.GetMoveableTiles();
                for (int i = 0; i < list.Count; i++) highlighted.Add(list[i]);
            }
            else if (currentMode == CommandMode.BasicAttack)
            {
                highlightMode = TileHighlightMode.Attack;
                List<Vector2Int> list = battleManager.GetBasicAttackTiles();
                for (int i = 0; i < list.Count; i++) highlighted.Add(list[i]);
            }
            else if (currentMode == CommandMode.Skill && selectedSkill != null)
            {
                highlightMode = selectedSkill.TargetType == SkillTargetType.Enemy
                    ? TileHighlightMode.Attack
                    : TileHighlightMode.Support;
                List<Vector2Int> list = battleManager.GetSkillTargetTiles(selectedSkill);
                for (int i = 0; i < list.Count; i++) highlighted.Add(list[i]);
            }
        }

        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                GridTileView tv;
                if (tileLookup.TryGetValue(pos, out tv))
                {
                    TileType terrain = battleManager.Map.GetTileType(pos);
                    TacticalUnit occ = battleManager.Map.GetUnitAt(pos);
                    TileHighlightMode tileHighlight = highlighted.Contains(pos) ? highlightMode : TileHighlightMode.None;
                    bool isActiveTile = active != null && !active.IsDead() && active.Position == pos;
                    tv.Refresh(terrain, occ, tileHighlight, isActiveTile);
                }
            }
        }

        // 3) 좌측 선택 유닛 & 아군 4인 파티 정보
        if (ActiveUnitInfoText != null)
        {
            if (active != null)
            {
                string teamStr = active.Team == TeamSide.Ally ? "아군 턴" : "적 턴 진행 중...";
                ActiveUnitInfoText.text =
                    teamStr + "\n" +
                    active.UnitName + " (" + active.ClassName + ")\n" +
                    "HP: " + active.CurrentHp + " / " + active.MaxHp + (active.Shield > 0 ? ("  실드 +" + active.Shield) : "") + "\n" +
                    "ATK " + active.Attack + "  DEF " + active.Defense + "  SPD " + active.Speed + "\n" +
                    "이동 " + active.MoveRange + "  사거리 " + active.AttackRange;
            }
            else
            {
                ActiveUnitInfoText.text = "";
            }
        }

        if (PartyStatusText != null)
        {
            List<TacticalUnit> allies = battleManager.GetUnitsByTeam(TeamSide.Ally);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[아군 4인 파티]");
            for (int i = 0; i < allies.Count; i++)
            {
                TacticalUnit a = allies[i];
                string mark = (a == active) ? "▶ " : "• ";
                string hpPart = a.IsDead() ? "전투불능" : (a.CurrentHp + "/" + a.MaxHp);
                sb.AppendLine(mark + a.UnitName + " (" + a.ClassName + ")  " + hpPart);
            }
            PartyStatusText.text = sb.ToString();
        }

        if (BattleLogText != null)
        {
            BattleLogText.text = string.Join("\n", recentLogs);
        }

        // 4) 하단 커맨드 버튼 상태
        bool canUndo = battleManager.CanUndoMove();
        if (UndoMoveButton != null)
        {
            UndoMoveButton.interactable = canUndo;
            if (MoveButton != null) MoveButton.interactable = isAllyTurn && !active.HasMovedThisTurn;
        }
        else if (MoveButton != null)
        {
            // 별도 이동 취소 버튼이 연결되지 않은 씬에서도 이동 버튼이 '이동 취소'로 동작
            MoveButton.interactable = (isAllyTurn && !active.HasMovedThisTurn) || canUndo;
            TMP_Text moveLbl = MoveButton.GetComponentInChildren<TMP_Text>();
            if (moveLbl != null) moveLbl.text = canUndo ? "이동 취소" : "이동";
        }
        if (AttackButton != null) AttackButton.interactable = isAllyTurn && !active.HasActedThisTurn;
        if (WaitButton != null) WaitButton.interactable = isAllyTurn;

        RefreshSkillButton(Skill1Button, Skill1ButtonText, active, 0, isAllyTurn);
        RefreshSkillButton(Skill2Button, Skill2ButtonText, active, 1, isAllyTurn);
    }

    private void RefreshSkillButton(Button btn, TMP_Text label, TacticalUnit active, int index, bool isAllyTurn)
    {
        if (btn == null) return;
        if (!isAllyTurn || active == null || index >= active.Skills.Count || active.Skills[index] == null)
        {
            btn.gameObject.SetActive(false);
            return;
        }

        SkillData skill = active.Skills[index];
        int cd = active.GetSkillCooldown(skill);
        btn.gameObject.SetActive(true);
        btn.interactable = !active.HasActedThisTurn && cd <= 0;

        if (label != null)
        {
            label.text = cd > 0 ? (skill.SkillName + "\n(쿨 " + cd + ")") : skill.SkillName;
        }
    }
}
