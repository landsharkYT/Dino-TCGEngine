using Xunit;

public sealed class TemporaryKeywordModifierTests
{
    [Fact]
    public void TemporaryKeywordAddsValidGrant()
    {
        CardInstance card = CreateDinosaur(104000);

        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 2),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0));

        Assert.True(card.HasKeyword(Keywords.Haste.Name, 2));
        Assert.Equal(2, card.GetKeywordLevel(Keywords.Haste.Name));
    }

    [Fact]
    public void TemporaryKeywordLookupIsCaseInsensitive()
    {
        CardInstance card = CreateDinosaur(104001);

        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType("HaStE", 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0));

        Assert.True(card.HasKeyword("HASTE", 1));
        Assert.Equal(1, card.GetKeywordLevel("hAsTe"));
    }

    [Fact]
    public void TemporaryKeywordRejectsNonDinosaur()
    {
        CardInstance instant = CreateInstant(104002);

        Assert.False(instant.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0));
    }

    [Fact]
    public void TemporaryKeywordRejectsInvalidKeywordName()
    {
        CardInstance card = CreateDinosaur(104003);

        Assert.False(card.AddTemporaryKeywordModifier(
            new KeywordType("not-a-real-keyword", 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0));
        Assert.Equal(0, card.GetKeywordLevel("not-a-real-keyword"));
    }

    [Fact]
    public void TemporaryKeywordRejectsInvalidTurnOrDuration()
    {
        CardInstance card = CreateDinosaur(104004);
        KeywordType haste = new KeywordType(Keywords.Haste.Name, 1);

        Assert.False(card.AddTemporaryKeywordModifier(
            haste,
            -1,
            TemporaryStatModifierDuration.EndOfTurn,
            0));
        Assert.False(card.AddTemporaryKeywordModifier(
            haste,
            2,
            TemporaryStatModifierDuration.EndOfTurn,
            1));
        Assert.False(card.AddTemporaryKeywordModifier(
            haste,
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            null));
        Assert.False(card.AddTemporaryKeywordModifier(
            haste,
            0,
            TemporaryStatModifierDuration.EndOfCombatPhase,
            0));
        Assert.False(card.AddTemporaryKeywordModifier(
            haste,
            0,
            (TemporaryStatModifierDuration)999,
            null));
    }

    [Fact]
    public void TemporaryKeywordLevelLookupReturnsHighestLevel()
    {
        CardInstance card = CreateDinosaur(104005);

        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            2));
        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 4),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            2));

        Assert.Equal(4, card.GetKeywordLevel(Keywords.Haste.Name));
    }

    [Fact]
    public void TemporaryKeywordExpirationPreservesOtherGrant()
    {
        CardInstance card = CreateDinosaur(104006);

        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 2),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0));
        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            2));

        Assert.True(card.ExpireTemporaryKeywordModifiers(0));
        Assert.False(card.HasKeyword(Keywords.Haste.Name, 2));
        Assert.Equal(1, card.GetKeywordLevel(Keywords.Haste.Name));
    }

    [Fact]
    public void TemporaryKeywordEndOfTurnGrantExpiresAtCleanup()
    {
        KeywordCleanupFixture fixture = CreateKeywordCleanupFixture(104007);
        int turn = fixture.Game.GetTurnCount;

        Assert.True(fixture.Card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            turn,
            TemporaryStatModifierDuration.EndOfTurn,
            turn));

        AdvanceToCleanup(fixture.Game);
        Assert.True(fixture.Card.HasKeyword(Keywords.Haste.Name));

        Assert.True(fixture.Game.AdvancePhase());
        Assert.False(fixture.Card.HasKeyword(Keywords.Haste.Name));
    }

    [Fact]
    public void TemporaryKeywordEndOfCombatGrantExpiresWhenCombatEnds()
    {
        KeywordCleanupFixture fixture = CreateKeywordCleanupFixture(104008);
        int turn = fixture.Game.GetTurnCount;

        Assert.True(fixture.Card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Frenzied.Name, 1),
            turn,
            TemporaryStatModifierDuration.EndOfCombatPhase,
            null));

        Assert.True(fixture.Game.AdvancePhase());
        Assert.True(fixture.Card.HasKeyword(Keywords.Frenzied.Name));

        Assert.True(fixture.Game.DeclareAttackers(
            fixture.Active,
            new List<CardInstance>()));
        Assert.True(fixture.Game.FinishBlockerDeclaration());
        Assert.True(fixture.Game.ResolveCombat());
        Assert.True(fixture.Game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.End, fixture.Game.GetCurrentPhase);
        Assert.False(fixture.Card.HasKeyword(Keywords.Frenzied.Name));
    }

    [Fact]
    public void TemporaryKeywordClearsWhenCardLeavesPlay()
    {
        CardInstance tarpits = CreateDinosaur(104009);
        CardInstance exile = CreateDinosaur(104010);
        CardInstance hand = CreateDinosaur(104011);

        foreach (CardInstance card in new[] { tarpits, exile, hand })
        {
            Assert.True(card.DinoEnterPlay(BiomeType.Tundra));
            Assert.True(card.AddTemporaryKeywordModifier(
                new KeywordType(Keywords.Haste.Name, 1),
                0,
                TemporaryStatModifierDuration.EndOfTurn,
                5));
        }

        Assert.True(tarpits.SendToTarpits());
        Assert.True(exile.SendToExile());
        Assert.True(hand.SendToHand());

        Assert.False(tarpits.HasKeyword(Keywords.Haste.Name));
        Assert.False(exile.HasKeyword(Keywords.Haste.Name));
        Assert.False(hand.HasKeyword(Keywords.Haste.Name));
    }

    [Fact]
    public void TemporaryKeywordDoesNotReturnAfterCardReentersPlay()
    {
        CardInstance card = CreateDinosaur(104012);

        Assert.True(card.DinoEnterPlay(BiomeType.Tundra));
        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            5));
        Assert.True(card.SendToTarpits());
        Assert.True(card.DinoEnterPlay(BiomeType.Tundra));

        Assert.False(card.HasKeyword(Keywords.Haste.Name));
    }

    [Fact]
    public void PrintedKeywordsStayUnchangedByTemporaryGrant()
    {
        CardInstance card = CreateDinosaur(
            104013,
            new[] { Keywords.Haste });

        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Frenzied.Name, 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0));

        Assert.Contains(
            card.GetPrintedKeywords(),
            keyword => keyword.Name.Equals(
                Keywords.Haste.Name,
                StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            card.GetPrintedKeywords(),
            keyword => keyword.Name.Equals(
                Keywords.Frenzied.Name,
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CurrentKeywordsIncludesTemporaryGrant()
    {
        CardInstance card = CreateDinosaur(104014);

        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0));
        Assert.Contains(
            card.GetCurrentKeywords(),
            keyword => keyword.Name.Equals(
                Keywords.Haste.Name,
                StringComparison.OrdinalIgnoreCase));

        Assert.True(card.ExpireTemporaryKeywordModifiers(0));
        Assert.DoesNotContain(
            card.GetCurrentKeywords(),
            keyword => keyword.Name.Equals(
                Keywords.Haste.Name,
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CurrentKeywordsDoesNotDuplicateIdenticalGrant()
    {
        CardInstance card = CreateDinosaur(
            104015,
            new[] { Keywords.Haste });

        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType("HASTE", 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            0));

        Assert.Equal(
            1,
            card.GetCurrentKeywords().Count(keyword =>
                keyword.Name.Equals(
                    Keywords.Haste.Name,
                    StringComparison.OrdinalIgnoreCase) &&
                keyword.Level == 1));
    }

    [Fact]
    public void BoardExpirationCoversBothPlayers()
    {
        BoardState board = new BoardState();
        PlayerState first = new PlayerState(new Deck());
        PlayerState second = new PlayerState(new Deck());
        CardInstance firstCard = CreateDinosaur(104016);
        CardInstance secondCard = CreateDinosaur(104017);

        Assert.True(board.AddCardToBoard(first, firstCard, BiomeType.Tundra));
        Assert.True(board.AddCardToBoard(second, secondCard, BiomeType.Tundra));
        Assert.True(firstCard.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            1));
        Assert.True(secondCard.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Frenzied.Name, 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            1));

        Assert.True(board.ExpireTemporaryKeywordModifiers(1));
        Assert.False(firstCard.HasKeyword(Keywords.Haste.Name));
        Assert.False(secondCard.HasKeyword(Keywords.Frenzied.Name));
    }

    [Fact]
    public void BoardExpirationDoesNotChangeLastingStatValues()
    {
        BoardState board = new BoardState();
        PlayerState player = new PlayerState(new Deck());
        CardInstance card = CreateDinosaur(
            104018,
            new[] { Keywords.Haste });

        Assert.True(board.AddCardToBoard(player, card, BiomeType.Tundra));
        Assert.True(card.ModifyCurrentAttack(1));
        Assert.True(card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Frenzied.Name, 1),
            0,
            TemporaryStatModifierDuration.EndOfTurn,
            1));
        int attackBefore = card.GetCurrentAttack();

        Assert.True(board.ExpireTemporaryKeywordModifiers(1));
        Assert.Equal(attackBefore, card.GetCurrentAttack());
        Assert.True(card.HasKeyword(Keywords.Haste.Name));
        Assert.False(card.HasKeyword(Keywords.Frenzied.Name));
    }

    [Fact]
    public void GameCleanupExpiresModifiers()
    {
        KeywordCleanupFixture fixture = CreateKeywordCleanupFixture(104019);
        int turn = fixture.Game.GetTurnCount;

        Assert.True(fixture.Card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            turn,
            TemporaryStatModifierDuration.EndOfTurn,
            turn));

        AdvanceToCleanup(fixture.Game);
        Assert.True(fixture.Game.AdvancePhase());
        Assert.False(fixture.Card.HasKeyword(Keywords.Haste.Name));
    }

    [Fact]
    public void CleanupDoesNotExpireModifiersBeforeTheEndOfTurn()
    {
        KeywordCleanupFixture fixture = CreateKeywordCleanupFixture(104020);
        int turn = fixture.Game.GetTurnCount;

        Assert.True(fixture.Card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            turn,
            TemporaryStatModifierDuration.EndOfTurn,
            turn));

        AdvanceToCleanup(fixture.Game);
        Assert.True(fixture.Card.HasKeyword(Keywords.Haste.Name));
    }

    [Fact]
    public void CleanupBlockedByHandLimitDoesNotExpireModifiers()
    {
        KeywordCleanupFixture fixture = CreateKeywordCleanupFixture(104021);
        int turn = fixture.Game.GetTurnCount;

        Assert.True(fixture.Card.AddTemporaryKeywordModifier(
            new KeywordType(Keywords.Haste.Name, 1),
            turn,
            TemporaryStatModifierDuration.EndOfTurn,
            turn));
        AddCardsToHand(fixture.Active, 3, 104100);

        AdvanceToCleanup(fixture.Game);
        Assert.False(fixture.Game.AdvancePhase());
        Assert.True(fixture.Card.HasKeyword(Keywords.Haste.Name));

        CardInstance discarded = fixture.Active.Hand.Pop();
        Assert.True(discarded.SendToTarpits());
        Assert.True(fixture.Active.AddCardToTarpits(discarded));
        Assert.True(fixture.Game.AdvancePhase());
        Assert.False(fixture.Card.HasKeyword(Keywords.Haste.Name));
    }

    [Fact]
    public void EmptyBoardCanExpireModifiers()
    {
        Assert.True(new BoardState().ExpireTemporaryKeywordModifiers(1));
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        IEnumerable<KeywordType>? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Temporary Keyword Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            2,
            -1,
            "temporary-keyword-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());

        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateInstant(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Temporary Keyword Instant",
                TestCardIDs.FromInt((int)instanceID),
                1,
                -1,
                CardType.Instant),
            instanceID);
    }

    private static KeywordCleanupFixture CreateKeywordCleanupFixture(long cardID)
    {
        PlayerState first = new PlayerState(CreateDeck(105000));
        PlayerState second = new PlayerState(CreateDeck(106000));
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());

        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        PlayerState active = game.GetActivePlayer()!;
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        CardInstance card = CreateDinosaur(cardID);
        Assert.True(game.Board.AddCardToBoard(active, card, BiomeType.Tundra));
        return new KeywordCleanupFixture(game, active, card);
    }

    private static void AdvanceToCleanup(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        PlayerState active = game.GetActivePlayer()!;
        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance>()));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
    }

    private static void AddCardsToHand(
        PlayerState player,
        int count,
        int firstInstanceID)
    {
        for (int index = 0; index < count; index++)
        {
            CardInstance card = CreateDinosaur(firstInstanceID + index);
            Assert.True(card.SendToHand());
            Assert.True(player.Hand.Push(card));
        }
    }

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstInstanceID + index)));
        }
        return deck;
    }

    private sealed record KeywordCleanupFixture(
        GameInstance Game,
        PlayerState Active,
        CardInstance Card);
}
