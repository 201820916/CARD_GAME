using System;
using System.Collections.Generic;
using UnityEngine;

public enum BattleState
{
    NotStarted,
    PlayerTurn,
    EnemyTurn,
    Victory,
    Defeat
}

// 턴제 전투 규칙 전체를 관리하는 순수 C# 전투 엔진
public class BattleManager
{
    public BattleState State { get; private set; } = BattleState.NotStarted;
    public Combatant Player { get; private set; }
    public List<EnemyUnit> Enemies { get; private set; } = new List<EnemyUnit>();
    public DeckManager Deck { get; private set; }

    public int MaxEnergy { get; private set; }
    public int CurrentEnergy { get; private set; }
    public int BaseDrawCount { get; private set; }
    public int TurnNumber { get; private set; }

    // 다음 턴 시작 시 적용될 예약 보너스
    private int nextTurnBonusDraw;
    private int nextTurnBonusEnergy;

    private System.Random rng;

    // UI 및 연출 연동용 이벤트
    public event Action<BattleState> OnBattleStateChanged;
    public event Action<int, int> OnEnergyChanged;                  // (currentEnergy, maxEnergy)
    public event Action<int> OnTurnStarted;                         // (turnNumber)
    public event Action<CardInstance, EnemyUnit> OnCardPlayed;      // (card, target)
    public event Action<EnemyUnit, EnemyActionData> OnEnemyActed;   // (enemy, action)

    public BattleManager(int maxEnergy = 3, int baseDrawCount = 5, System.Random rng = null)
    {
        MaxEnergy = Mathf.Max(1, maxEnergy);
        BaseDrawCount = Mathf.Max(1, baseDrawCount);
        this.rng = rng != null ? rng : new System.Random();
    }

    // 전투 초기화 및 첫 플레이어 턴 시작
    public void StartBattle(Combatant player, DeckManager deck, List<EnemyData> enemyDataList)
    {
        if (player == null) throw new ArgumentNullException("player");
        if (deck == null) throw new ArgumentNullException("deck");

        Player = player;
        Deck = deck;
        Enemies.Clear();

        TurnNumber = 0;
        nextTurnBonusDraw = 0;
        nextTurnBonusEnergy = 0;

        Player.ClearBattleState();
        Deck.StartBattle();

        if (enemyDataList != null)
        {
            for (int i = 0; i < enemyDataList.Count; i++)
            {
                if (enemyDataList[i] != null)
                {
                    EnemyUnit unit = new EnemyUnit(enemyDataList[i]);
                    unit.DecideNextIntent(rng);
                    Enemies.Add(unit);
                }
            }
        }

        if (Enemies.Count == 0)
        {
            SetState(BattleState.Victory);
            return;
        }

        StartPlayerTurn();
    }

    // 현재 카드를 지정 타겟에게 사용할 수 있는지 검증
    public bool CanPlayCard(CardInstance card, EnemyUnit target = null)
    {
        if (State != BattleState.PlayerTurn) return false;
        if (card == null) return false;
        if (!Deck.GetHand().Contains(card)) return false;
        if (CurrentEnergy < card.GetCost()) return false;

        if (card.GetTargetType() == CardTargetType.SingleEnemy)
        {
            if (target == null || target.IsDead || !Enemies.Contains(target))
            {
                return false;
            }
        }

        return true;
    }

    // 플레이어 카드 사용 실행 (에너지 차감 → 10종 효과 실행 → 폐기/소멸 → 승패 판정)
    public bool TryPlayCard(CardInstance card, EnemyUnit target = null)
    {
        if (!CanPlayCard(card, target))
        {
            return false;
        }

        CurrentEnergy -= card.GetCost();
        OnEnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);

        CardTargetType targetType = card.GetTargetType();
        List<CardEffects> effects = card.GetEffects();

        for (int i = 0; i < effects.Count; i++)
        {
            ExecutePlayerEffect(effects[i], targetType, target);

            if (CheckBattleEnd())
            {
                break;
            }
        }

        Deck.PlayCard(card);
        OnCardPlayed?.Invoke(card, target);

        CheckBattleEnd();
        return true;
    }

    // 플레이어 턴 종료 (Virus/디버프 처리 → 손패 버리기 → 적 턴 실행)
    public void EndPlayerTurn()
    {
        if (State != BattleState.PlayerTurn)
        {
            return;
        }

        Player.ApplyTurnEndStatuses();
        if (CheckBattleEnd())
        {
            return;
        }

        Deck.DiscardHand();
        ExecuteEnemyTurn();
    }

    // UI용: 카드의 기본 피해량이 현재 상태이상 기준으로 몇 데미지가 될지 미리 계산
    public int PreviewCardDamage(int baseDamage, EnemyUnit target = null)
    {
        if (Player == null || baseDamage <= 0)
        {
            return 0;
        }

        return CalculateAttackDamage(Player, target, baseDamage);
    }

    // 살아있는 적 목록 반환
    public List<EnemyUnit> GetAliveEnemies()
    {
        List<EnemyUnit> alive = new List<EnemyUnit>();
        for (int i = 0; i < Enemies.Count; i++)
        {
            if (!Enemies[i].IsDead)
            {
                alive.Add(Enemies[i]);
            }
        }
        return alive;
    }

    public bool AreAllEnemiesDead()
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            if (!Enemies[i].IsDead)
            {
                return false;
            }
        }
        return true;
    }

    // 플레이어 턴 시작 (실드 초기화 → 에너지 회복 → 드로우)
    private void StartPlayerTurn()
    {
        TurnNumber++;
        Player.ResetShield();

        CurrentEnergy = MaxEnergy + nextTurnBonusEnergy;
        nextTurnBonusEnergy = 0;
        OnEnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);

        int drawCount = BaseDrawCount + nextTurnBonusDraw;
        nextTurnBonusDraw = 0;
        Deck.Draw(drawCount);

        SetState(BattleState.PlayerTurn);
        OnTurnStarted?.Invoke(TurnNumber);
    }

    // 적 턴 실행 (살아있는 적 순서대로 행동 → Virus/디버프 처리 → 다음 의도 결정 → 플레이어 턴)
    private void ExecuteEnemyTurn()
    {
        SetState(BattleState.EnemyTurn);

        for (int i = 0; i < Enemies.Count; i++)
        {
            EnemyUnit enemy = Enemies[i];
            if (enemy.IsDead)
            {
                continue;
            }

            enemy.ResetShield();

            EnemyActionData intent = enemy.CurrentIntent;
            if (intent != null && intent.Effects != null)
            {
                for (int e = 0; e < intent.Effects.Count; e++)
                {
                    ExecuteEnemyEffect(enemy, intent.Effects[e]);

                    if (CheckBattleEnd())
                    {
                        return;
                    }
                }
            }

            OnEnemyActed?.Invoke(enemy, intent);

            if (CheckBattleEnd())
            {
                return;
            }

            enemy.ApplyTurnEndStatuses();

            if (CheckBattleEnd())
            {
                return;
            }
        }

        // 살아있는 적들의 다음 턴 의도 확정
        for (int i = 0; i < Enemies.Count; i++)
        {
            if (!Enemies[i].IsDead)
            {
                Enemies[i].DecideNextIntent(rng);
            }
        }

        StartPlayerTurn();
    }

    // 플레이어 카드 효과 10종 실행
    private void ExecutePlayerEffect(CardEffects effect, CardTargetType targetType, EnemyUnit target)
    {
        int repeat = effect.EffectiveRepeatCount;

        for (int r = 0; r < repeat; r++)
        {
            switch (effect.EffectType)
            {
                case CardEffectType.Damage:
                    if (effect.ApplyToSelf)
                    {
                        int selfDmg = CalculateAttackDamage(Player, Player, effect.Amount);
                        Player.TakeDamage(selfDmg, false);
                    }
                    else if (targetType == CardTargetType.MultiEnemy)
                    {
                        for (int i = 0; i < Enemies.Count; i++)
                        {
                            EnemyUnit enemy = Enemies[i];
                            if (!enemy.IsDead)
                            {
                                int dmg = CalculateAttackDamage(Player, enemy, effect.Amount);
                                enemy.TakeDamage(dmg, false);
                            }
                        }
                    }
                    else if (target != null && !target.IsDead)
                    {
                        int dmg = CalculateAttackDamage(Player, target, effect.Amount);
                        target.TakeDamage(dmg, false);
                    }
                    break;

                case CardEffectType.GetShield:
                    Player.GainShield(effect.Amount);
                    break;

                case CardEffectType.Heal:
                    Player.Heal(effect.Amount);
                    break;

                case CardEffectType.Buff:
                    Player.Status.AddStatus(effect.StatusType, effect.Amount);
                    break;

                case CardEffectType.DeBuff:
                    ApplyDebuffFromPlayer(effect, targetType, target);
                    break;

                case CardEffectType.Draw:
                    Deck.Draw(effect.Amount);
                    break;

                case CardEffectType.GainEnergy:
                    GainEnergy(effect.Amount);
                    break;

                case CardEffectType.NextTurnDraw:
                    nextTurnBonusDraw += effect.Amount;
                    break;

                case CardEffectType.NextTurnEnergy:
                    nextTurnBonusEnergy += effect.Amount;
                    break;

                case CardEffectType.SelfDamage:
                    Player.TakeDamage(effect.Amount, true);
                    break;
            }

            if (Player.IsDead || AreAllEnemiesDead())
            {
                break;
            }
        }
    }

    // 적 행동 효과 실행
    private void ExecuteEnemyEffect(EnemyUnit enemy, CardEffects effect)
    {
        int repeat = effect.EffectiveRepeatCount;

        for (int r = 0; r < repeat; r++)
        {
            switch (effect.EffectType)
            {
                case CardEffectType.Damage:
                    int dmg = CalculateAttackDamage(enemy, Player, effect.Amount);
                    Player.TakeDamage(dmg, false);
                    break;

                case CardEffectType.GetShield:
                    enemy.GainShield(effect.Amount);
                    break;

                case CardEffectType.Heal:
                    enemy.Heal(effect.Amount);
                    break;

                case CardEffectType.Buff:
                    enemy.Status.AddStatus(effect.StatusType, effect.Amount);
                    break;

                case CardEffectType.DeBuff:
                    if (effect.ApplyToSelf)
                    {
                        enemy.Status.AddStatus(effect.StatusType, effect.Amount);
                    }
                    else
                    {
                        Player.Status.AddStatus(effect.StatusType, effect.Amount);
                    }
                    break;

                case CardEffectType.SelfDamage:
                    enemy.TakeDamage(effect.Amount, true);
                    break;
            }

            if (Player.IsDead || enemy.IsDead)
            {
                break;
            }
        }
    }

    private void ApplyDebuffFromPlayer(CardEffects effect, CardTargetType targetType, EnemyUnit target)
    {
        if (effect.ApplyToSelf || targetType == CardTargetType.Self)
        {
            Player.Status.AddStatus(effect.StatusType, effect.Amount);
            return;
        }

        if (targetType == CardTargetType.MultiEnemy)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (!Enemies[i].IsDead)
                {
                    Enemies[i].Status.AddStatus(effect.StatusType, effect.Amount);
                }
            }
        }
        else if (target != null && !target.IsDead)
        {
            target.Status.AddStatus(effect.StatusType, effect.Amount);
        }
    }

    private void GainEnergy(int amount)
    {
        if (amount <= 0) return;

        CurrentEnergy += amount;
        OnEnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
    }

    private int CalculateAttackDamage(Combatant attacker, Combatant defender, int baseDamage)
    {
        int dmg = attacker.Status.ModifyOutgoingAttackDamage(baseDamage);
        if (defender != null)
        {
            dmg = defender.Status.ModifyIncomingAttackDamage(dmg);
        }
        return dmg;
    }

    // 승패 판정 (플레이어 사망 우선 체크 → 적 전원 사망 체크)
    private bool CheckBattleEnd()
    {
        if (State == BattleState.Victory || State == BattleState.Defeat)
        {
            return true;
        }

        if (Player.IsDead)
        {
            SetState(BattleState.Defeat);
            return true;
        }

        if (AreAllEnemiesDead())
        {
            SetState(BattleState.Victory);
            return true;
        }

        return false;
    }

    private void SetState(BattleState nextState)
    {
        if (State == nextState)
        {
            return;
        }

        State = nextState;
        OnBattleStateChanged?.Invoke(State);
    }
}
