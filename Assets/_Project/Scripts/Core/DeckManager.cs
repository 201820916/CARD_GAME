using UnityEngine;
using System.Collections.Generic;
using System;

public class DeckManager : MonoBehaviour
{
    public int MaxHandSize = 10;

    private List<CardInstance> masterDeck = new List<CardInstance>();   // 런 전체에서 보유 중인 내 덱
    private List<CardInstance> drawPile = new List<CardInstance>();     // 전투 중 뽑을 카드 더미
    private List<CardInstance> hand = new List<CardInstance>();         // 현재 손에 들고 있는 카드
    private List<CardInstance> discardPile = new List<CardInstance>();  // 사용하거나 버린 카드 더미
    private List<CardInstance> exhaustPile = new List<CardInstance>();  // 이번 전투에서 소멸된 카드 더미

    private System.Random rng; // 셔플용 난수 생성

    // 카드 더미나 손패가 바뀔 때 UI를 갱신하기 위한 이벤트
    public event Action OnPilesChanged;


    public DeckManager(int maxHandSize = 10)
    {
        if (maxHandSize > 0)
        {
            MaxHandSize = maxHandSize;
        }
        rng = new System.Random();
    }

    // 각 더미 조회용 메서드들
    public List<CardInstance> GetMasterDeck() { return masterDeck; }
    public List<CardInstance> GetDrawPile() { return drawPile; }
    public List<CardInstance> GetHand() { return hand; }
    public List<CardInstance> GetDiscardPile() { return discardPile; }
    public List<CardInstance> GetExhaustPile() { return exhaustPile; }




    // 새 런 시작 시 기본 덱(CardData 목록)으로 마스터 덱 초기화
    public void InitializeMasterDeck(List<CardData> starterCards)
    {
        masterDeck.Clear();
        if (starterCards != null)
        {
            for (int i = 0; i < starterCards.Count; i++)
            {
                if (starterCards[i] != null)
                {
                    masterDeck.Add(new CardInstance(starterCards[i]));
                }
            }
        }
        NotifyChanged();
    }

    // 전투 보상이나 상점에서 새 카드를 마스터 덱에 추가
    public CardInstance AddCardToMasterDeck(CardData data, bool isUpgraded = false)
    {
        if (data == null) return null;

        CardInstance instance = new CardInstance(data, isUpgraded);
        masterDeck.Add(instance);
        NotifyChanged();
        return instance;
    }

    // 상점 등에서 마스터 덱의 특정 카드 제거 (덱 압축)
    public bool RemoveCardFromMasterDeck(CardInstance card)
    {
        bool removed = masterDeck.Remove(card);
        if (removed)
        {
            NotifyChanged();
        }
        return removed;
    }

    // 전투 시작 시 마스터 덱을 뽑을 더미로 복사하고 셔플
    public void StartBattle()
    {
        drawPile.Clear();
        hand.Clear();
        discardPile.Clear();
        exhaustPile.Clear();

        for (int i = 0; i < masterDeck.Count; i++)
        {
            masterDeck[i].ClearTemporaryModifiers();
            drawPile.Add(masterDeck[i]);
        }

        Shuffle(drawPile);
        NotifyChanged();
    }

    // 카드 count장 드로우 (뽑을 더미가 비면 폐기 더미를 자동 셔플해서 리필)
    public List<CardInstance> Draw(int count)
    {
        List<CardInstance> drawn = new List<CardInstance>();

        for (int i = 0; i < count; i++)
        {
            // 손패가 가득 찼으면 중단
            if (hand.Count >= MaxHandSize)
            {
                break;
            }

            // 뽑을 더미가 비었으면 폐기 더미를 섞어서 다시 채움
            if (drawPile.Count == 0)
            {
                if (discardPile.Count == 0)
                {
                    break; // 더 이상 뽑을 카드가 없음
                }
                ReshuffleDiscardIntoDraw();
            }

            // 뽑을 더미 맨 위(마지막 인덱스) 카드 1장을 손패로 이동
            int lastIndex = drawPile.Count - 1;
            CardInstance card = drawPile[lastIndex];
            drawPile.RemoveAt(lastIndex);
            hand.Add(card);
            drawn.Add(card);
        }

        if (drawn.Count > 0)
        {
            NotifyChanged();
        }

        return drawn;
    }

    // 손패에서 카드를 사용했을 때 호출 (소멸 카드면 소멸 더미로, 아니면 폐기 더미로 이동)
    public void PlayCard(CardInstance card)
    {
        if (card == null) return;

        hand.Remove(card);

        if (card.GetIsExhaust())
        {
            exhaustPile.Add(card);
        }
        else
        {
            discardPile.Add(card);
        }

        NotifyChanged();
    }

    // 손패의 특정 카드 1장을 버림
    public void DiscardCard(CardInstance card)
    {
        if (card == null) return;

        if (hand.Remove(card))
        {
            discardPile.Add(card);
            NotifyChanged();
        }
    }

    // 턴 종료 시 손패에 남은 모든 카드를 폐기 더미로 이동
    public void DiscardHand()
    {
        if (hand.Count == 0) return;

        discardPile.AddRange(hand);
        hand.Clear();
        NotifyChanged();
    }

    // 내부용: 폐기 더미를 뽑을 더미로 옮기고 셔플
    private void ReshuffleDiscardIntoDraw()
    {
        drawPile.AddRange(discardPile);
        discardPile.Clear();
        Shuffle(drawPile);
    }

    // 내부용: 피셔-예이츠(Fisher-Yates) 셔플 알고리즘
    private void Shuffle(List<CardInstance> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            CardInstance temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    // 구독 중인 UI 등에 변경 알림 발송
    private void NotifyChanged()
    {
        if (OnPilesChanged != null)
        {
            OnPilesChanged.Invoke();
        }
    }

}
