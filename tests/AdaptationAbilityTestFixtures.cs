using Xunit;

internal static class AdaptationAbilityTestFixtures
{
    private static int _nextInstanceId = 2_000_000;

    public static long NextInstanceId()
    {
        return Interlocked.Increment(ref _nextInstanceId);
    }

    public static GameInstance StartedGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        PlayerState first = new PlayerState(CreateDeck());
        PlayerState second = new PlayerState(CreateDeck());
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());

        Assert.True(game.StartGame());
        Assert.True(game.KeepOpeningHand(first));
        Assert.True(game.KeepOpeningHand(second));
        active = game.GetActivePlayer()!;
        opponent = active == first ? second : first;
        return game;
    }

    public static GameInstance MainGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        GameInstance game = StartedGame(out active, out opponent);
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        return game;
    }

    public static CardInstance CreateDinosaur(
        long instanceId,
        int maxHealth = 5,
        int attack = 3,
        int defense = 2,
        int size = 2,
        IEnumerable<string>? traits = null,
        IEnumerable<KeywordType>? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Adaptation ability test dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            0,
            maxHealth,
            attack,
            defense,
            size,
            -1,
            "adaptation-ability-test-dinosaur",
            (int)TribeType.Tyrannosaurs,
            traits?.ToList() ?? new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());

        return new CardInstance(data, instanceId);
    }

    public static CardInstance PutDinosaurInPlay(
        GameInstance game,
        PlayerState controller,
        BiomeType biome = BiomeType.Tundra,
        int maxHealth = 5,
        int attack = 3,
        int defense = 2,
        int size = 2,
        IEnumerable<string>? traits = null,
        IEnumerable<KeywordType>? keywords = null)
    {
        CardInstance dinosaur = CreateDinosaur(
            NextInstanceId(),
            maxHealth,
            attack,
            defense,
            size,
            traits,
            keywords);
        Assert.True(game.Board.AddCardToBoard(controller, dinosaur, biome));
        return dinosaur;
    }

    public static CardInstance CreateAdaptation(
        long instanceId,
        params string[] abilityKeys)
    {
        EffectCardData data = new EffectCardData(
            $"Adaptation ability test {instanceId}",
            TestCardIDs.FromInt((int)instanceId),
            0,
            -1,
            CardType.Adaptation)
        {
            AbilityKeys = abilityKeys.ToList()
        };
        return new CardInstance(data, instanceId);
    }

    public static CardInstance Attach(
        GameInstance game,
        PlayerState owner,
        CardInstance host,
        params string[] abilityKeys)
    {
        CardInstance adaptation = CreateAdaptation(NextInstanceId(), abilityKeys);
        Assert.True(adaptation.SendToHand());
        Assert.True(owner.Hand.Push(adaptation));
        Assert.True(game.Board.AttachAdaptation(owner, host, adaptation));
        return adaptation;
    }

    public static void Damage(CardInstance dinosaur, int amount)
    {
        Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-amount, false));
    }

    public static void ResolveTopEffect(GameInstance game)
    {
        PlayerState firstPass = Assert.IsType<PlayerState>(game.GetPriorityPlayer());
        PlayerState secondPass = firstPass == game.GetActivePlayer()
            ? game.GetNonActivePlayer()!
            : game.GetActivePlayer()!;

        Assert.True(game.PassPriority(firstPass));
        Assert.True(game.PassPriority(secondPass));
    }

    private static Deck CreateDeck()
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(NextInstanceId(), maxHealth: 1)));
        }
        return deck;
    }
}

internal sealed class AdaptationNoOpPendingEffect : PendingEffect
{
    public AdaptationNoOpPendingEffect(PlayerState controller)
        : base(null, controller)
    {
    }

    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return true;
    }
}
