using System;
using System.Collections.Generic;
using UnityEngine;

// DeckManager의 손패 변화를 구독해 CardView들을 가로로 정렬·표시하는 UI 컨트롤러
public class HandView : MonoBehaviour
{
    [Header("손패 배치 설정")]
    public CardView CardPrefab;
    public RectTransform CardContainer;
    public float CardSpacing = 210f;
    public float MaxTotalWidth = 1120f;

    private BattleManager battle;
    private DeckManager deck;
    private Action<CardInstance, EnemyUnit> onCardDropPlay;
    private Action<EnemyUnit> onDragHoverEnemy;
    private List<CardView> activeViews = new List<CardView>();

    // 전투 매니저와 덱 매니저 이벤트를 구독하고 초기 손패를 그림
    public void Bind(BattleManager battleManager, DeckManager deckManager, Action<CardInstance, EnemyUnit> cardDropPlayCallback, Action<EnemyUnit> dragHoverEnemyCallback = null)
    {
        Unbind();

        battle = battleManager;
        deck = deckManager;
        onCardDropPlay = cardDropPlayCallback;
        onDragHoverEnemy = dragHoverEnemyCallback;

        if (deck != null)
        {
            deck.OnPilesChanged += RefreshHand;
        }
        if (battle != null)
        {
            battle.OnEnergyChanged += HandleEnergyChanged;
            battle.OnBattleStateChanged += HandleBattleStateChanged;
        }

        RefreshHand();
    }

    // 이벤트 구독 해제 및 뷰 정리
    public void Unbind()
    {
        if (deck != null)
        {
            deck.OnPilesChanged -= RefreshHand;
        }
        if (battle != null)
        {
            battle.OnEnergyChanged -= HandleEnergyChanged;
            battle.OnBattleStateChanged -= HandleBattleStateChanged;
        }
    }

    private void OnDestroy()
    {
        Unbind();
    }

    // 현재 손패 목록을 기준으로 CardView를 다시 배치
    public void RefreshHand()
    {
        ClearViews();

        if (deck == null || CardPrefab == null || CardContainer == null)
        {
            return;
        }

        List<CardInstance> hand = deck.GetHand();
        int count = hand.Count;
        if (count == 0)
        {
            return;
        }

        float spacing = CardSpacing;
        if (count > 1 && spacing * (count - 1) > MaxTotalWidth)
        {
            spacing = MaxTotalWidth / (count - 1);
        }

        float startX = -spacing * (count - 1) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            CardInstance card = hand[i];
            CardView view = Instantiate(CardPrefab, CardContainer);
            view.gameObject.SetActive(true);

            bool playable = IsCardCurrentlyPlayable(card);
            view.Bind(card, playable, onCardDropPlay, onDragHoverEnemy);
            view.SetBaseAnchoredPosition(new Vector2(startX + spacing * i, 0f));

            activeViews.Add(view);
        }
    }

    // 에너지가 바뀌었을 때 카드 재생성 없이 사용 가능 하이라이트만 갱신
    private void HandleEnergyChanged(int currentEnergy, int maxEnergy)
    {
        RefreshPlayableStates();
    }

    private void HandleBattleStateChanged(BattleState state)
    {
        RefreshPlayableStates();
    }

    private void RefreshPlayableStates()
    {
        for (int i = 0; i < activeViews.Count; i++)
        {
            CardView view = activeViews[i];
            if (view != null)
            {
                view.SetPlayable(IsCardCurrentlyPlayable(view.GetCardInstance()));
            }
        }
    }

    private bool IsCardCurrentlyPlayable(CardInstance card)
    {
        if (battle == null || card == null)
        {
            return false;
        }
        if (battle.State != BattleState.PlayerTurn)
        {
            return false;
        }
        return battle.CurrentEnergy >= card.GetCost();
    }

    private void ClearViews()
    {
        for (int i = 0; i < activeViews.Count; i++)
        {
            if (activeViews[i] != null)
            {
                Destroy(activeViews[i].gameObject);
            }
        }
        activeViews.Clear();
    }
}
