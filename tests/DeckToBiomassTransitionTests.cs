using Xunit;

public sealed class DeckToBiomassTransitionTests
{
    [Fact]
    public void DeckCardMovesToBiomassFaceDownAndUntappedWithoutChangingResources()
    {
        PlayerState player = new PlayerState(new Deck());
        CardInstance card = CreateDinosaur(130001);
        Assert.True(card.TapCard());
        Assert.True(player.Deck.Push(card));
        Assert.True(player.AddBiomass(3));

        Assert.True(player.AddCardToBiomassFromDeck(card));

        Assert.False(player.Deck.Contains(card));
        Assert.True(player.Biomass.Contains(card));
        Assert.Equal(CardZones.Biomass, card.GetCurrentZoneName());
        Assert.False(card.IsFaceUp());
        Assert.False(card.IsTapped());
        Assert.Equal(3, player.GetCurrentBiomass());
    }

    [Fact]
    public void DoubleBiomassMovedFromDeckEntersFaceDown()
    {
        PlayerState player = new PlayerState(new Deck());
        CardInstance card = CreateDinosaur(
            130002,
            keywords: new List<KeywordType> { Keywords.DoubleBiomass });
        Assert.True(player.Deck.Push(card));

        Assert.True(player.AddCardToBiomassFromDeck(card));

        Assert.True(player.Biomass.Contains(card));
        Assert.False(card.IsFaceUp());
        Assert.False(card.IsTapped());
        Assert.Equal(0, player.GetCurrentBiomass());
    }

    [Fact]
    public void DeckToBiomassDoesNotUseOrResetNormalPlacement()
    {
        PlayerState player = new PlayerState(new Deck());
        CardInstance deckCard = CreateDinosaur(130003);
        CardInstance handCard = CreateDinosaur(130004);
        Assert.True(player.Deck.Push(deckCard));
        Assert.True(PutInHand(player, handCard));
        Assert.True(player.CanPlaceBiomass());

        Assert.True(player.AddCardToBiomassFromDeck(deckCard));

        Assert.True(player.CanPlaceBiomass());
        Assert.True(player.AddCardToBiomass(handCard));
        Assert.False(player.CanPlaceBiomass());
        Assert.True(player.Biomass.Contains(deckCard));
        Assert.True(player.Biomass.Contains(handCard));
    }

    [Fact]
    public void DeckToBiomassDoesNotResetAnAlreadyUsedNormalPlacement()
    {
        PlayerState player = new PlayerState(new Deck());
        CardInstance placedFromHand = CreateDinosaur(130005);
        CardInstance movedFromDeck = CreateDinosaur(130006);
        Assert.True(PutInHand(player, placedFromHand));
        Assert.True(player.Deck.Push(movedFromDeck));
        Assert.True(player.AddCardToBiomass(placedFromHand));
        Assert.False(player.CanPlaceBiomass());

        Assert.True(player.AddCardToBiomassFromDeck(movedFromDeck));

        Assert.False(player.CanPlaceBiomass());
        Assert.True(player.Biomass.Contains(placedFromHand));
        Assert.True(player.Biomass.Contains(movedFromDeck));
    }

    [Fact]
    public void DeckToBiomassRejectsNullAndCardAbsentFromDeckWithoutMutation()
    {
        PlayerState player = new PlayerState(new Deck());
        CardInstance absent = CreateDinosaur(130007);

        Assert.False(player.AddCardToBiomassFromDeck(null!));
        Assert.False(player.AddCardToBiomassFromDeck(absent));

        Assert.Empty(player.Deck.GetCards());
        Assert.Empty(player.Biomass.GetCards());
        Assert.Equal(CardZones.Deck, absent.GetCurrentZoneName());
    }

    [Fact]
    public void DeckToBiomassRejectsCardInWrongZoneWithoutMutation()
    {
        PlayerState player = new PlayerState(new Deck());
        CardInstance card = CreateDinosaur(130008);
        Assert.True(card.SendToHand());
        Assert.True(player.Hand.Push(card));

        Assert.False(player.AddCardToBiomassFromDeck(card));

        Assert.True(player.Hand.Contains(card));
        Assert.False(player.Deck.Contains(card));
        Assert.False(player.Biomass.Contains(card));
        Assert.Equal(CardZones.Hand, card.GetCurrentZoneName());
    }

    [Fact]
    public void DeckToBiomassRejectsDeckMemberWhoseZoneIsNotDeck()
    {
        PlayerState player = new PlayerState(new Deck());
        CardInstance card = CreateDinosaur(130009);
        Assert.True(player.Deck.Push(card));
        Assert.True(card.SendToHand());

        Assert.False(player.AddCardToBiomassFromDeck(card));

        Assert.True(player.Deck.Contains(card));
        Assert.Equal(CardZones.Hand, card.GetCurrentZoneName());
        Assert.False(player.Biomass.Contains(card));
    }

    [Fact]
    public void DeckToBiomassRejectsHatchlingWithoutChangingDeckOrZone()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        CardInstance parent = CreateDinosaur(
            130010,
            traits: new List<string> { Traits.Herbivore });
        Assert.True(board.AddCardToBoard(player, parent, BiomeType.Tundra));
        CardInstance hatchling = Hatchling.Create(parent, 130011);
        Assert.True(player.Deck.Push(hatchling));

        Assert.False(player.AddCardToBiomassFromDeck(hatchling));

        Assert.True(player.Deck.Contains(hatchling));
        Assert.False(player.Biomass.Contains(hatchling));
        Assert.Equal(CardZones.Deck, hatchling.GetCurrentZoneName());
    }

    private static bool PutInHand(PlayerState player, CardInstance card)
    {
        return card.SendToHand() && player.Hand.Push(card);
    }

    private static CardInstance CreateDinosaur(
        long instanceId,
        List<string>? traits = null,
        List<KeywordType>? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Deck to Biomass Dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            1,
            5,
            2,
            1,
            2,
            -1,
            "deck-to-biomass-dinosaur",
            (int)TribeType.Tyrannosaurs,
            traits ?? new List<string>(),
            keywords ?? new List<KeywordType>());
        return new CardInstance(data, instanceId);
    }
}
