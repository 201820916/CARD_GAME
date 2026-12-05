using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class DeckManagerTests
{
    private readonly List<Object> createdAssets = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < createdAssets.Count; i++)
        {
            if (createdAssets[i] != null)
            {
                Object.DestroyImmediate(createdAssets[i]);
            }
        }
        createdAssets.Clear();
    }

    private CardData CreateCard(string id, bool isExhaust = false)
    {
        CardData card = ScriptableObject.CreateInstance<CardData>();
        card.CardID = id;
        card.CardName = id;
        card.Cost = 1;
        card.IsExhaust = isExhaust;
        createdAssets.Add(card);
        return card;
    }

    [Test]
    public void Draw_ReshufflesDiscardPileWhenDrawPileEmpty()
    {
        DeckManager deck = new DeckManager(maxHandSize: 10);
        deck.InitializeMasterDeck(new List<CardData>
        {
            CreateCard("c1"),
            CreateCard("c2"),
            CreateCard("c3")
        });

        deck.StartBattle();
        deck.Draw(3);
        Assert.AreEqual(3, deck.GetHand().Count);
        Assert.AreEqual(0, deck.GetDrawPile().Count);

        deck.DiscardHand();
        Assert.AreEqual(0, deck.GetHand().Count);
        Assert.AreEqual(3, deck.GetDiscardPile().Count);

        List<CardInstance> redrawn = deck.Draw(2);
        Assert.AreEqual(2, redrawn.Count);
        Assert.AreEqual(2, deck.GetHand().Count);
        Assert.AreEqual(1, deck.GetDrawPile().Count);
        Assert.AreEqual(0, deck.GetDiscardPile().Count);
    }

    [Test]
    public void PlayCard_RoutesNormalToDiscardAndExhaustToExhaustPile()
    {
        DeckManager deck = new DeckManager(maxHandSize: 10);
        CardData normalData = CreateCard("normal", isExhaust: false);
        CardData exhaustData = CreateCard("exhaust", isExhaust: true);

        deck.InitializeMasterDeck(new List<CardData> { normalData, exhaustData });
        deck.StartBattle();
        deck.Draw(2);

        CardInstance normalCard = deck.GetHand().Find(c => c.Data == normalData);
        CardInstance exhaustCard = deck.GetHand().Find(c => c.Data == exhaustData);

        deck.PlayCard(normalCard);
        deck.PlayCard(exhaustCard);

        Assert.AreEqual(0, deck.GetHand().Count);
        Assert.AreEqual(1, deck.GetDiscardPile().Count);
        Assert.AreEqual(1, deck.GetExhaustPile().Count);
    }
}
