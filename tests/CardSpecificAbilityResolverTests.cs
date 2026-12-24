using Xunit;

public sealed class CardSpecificAbilityResolverTests
{
    [Fact]
    public void MatchingAbilityKeysInvokeTheirHandler()
    {
        (GameInstance game, PlayerState controller) = GameFixture();
        CardInstance source = SourceWithAbilities("repair");
        var handler = new CountingHandler("repair", true);
        var resolver = new CardSpecificAbilityResolver(game, new[] { handler });

        bool resolved = resolver.Resolve(EventFor(source, controller));

        Assert.True(resolved);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public void NonmatchingKeysDoNotInvokeAHandler()
    {
        (GameInstance game, PlayerState controller) = GameFixture();
        CardInstance source = SourceWithAbilities("runner");
        var handler = new CountingHandler("repair", true);
        var resolver = new CardSpecificAbilityResolver(game, new[] { handler });

        bool resolved = resolver.Resolve(EventFor(source, controller));

        Assert.False(resolved);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public void ACardWithTwoKeysCanInvokeTwoHandlers()
    {
        (GameInstance game, PlayerState controller) = GameFixture();
        CardInstance source = SourceWithAbilities("repair", "runner");
        var repair = new CountingHandler("repair", true);
        var runner = new CountingHandler("runner", true);
        var resolver = new CardSpecificAbilityResolver(game, new[] { repair, runner });

        bool resolved = resolver.Resolve(EventFor(source, controller));

        Assert.True(resolved);
        Assert.Equal(1, repair.CallCount);
        Assert.Equal(1, runner.CallCount);
    }

    [Fact]
    public void UnknownKeysDoNotThrow()
    {
        (GameInstance game, PlayerState controller) = GameFixture();
        CardInstance source = SourceWithAbilities("not-registered");
        var resolver = new CardSpecificAbilityResolver(
            game,
            new[] { new CountingHandler("repair", true) });

        bool resolved = resolver.Resolve(EventFor(source, controller));

        Assert.False(resolved);
    }

    [Fact]
    public void DuplicateHandlerKeysAreRejected()
    {
        (GameInstance game, _) = GameFixture();

        Assert.Throws<ArgumentException>(() => new CardSpecificAbilityResolver(
            game,
            new ICardAbilityHandler[]
            {
                new CountingHandler("repair", true),
                new CountingHandler(" REPAIR ", true)
            }));
    }

    [Fact]
    public void NullOrIncompleteEventsReturnFalse()
    {
        (GameInstance game, PlayerState controller) = GameFixture();
        CardInstance source = SourceWithAbilities("repair");
        var resolver = new CardSpecificAbilityResolver(
            game,
            new[] { new CountingHandler("repair", true) });

        Assert.False(resolver.Resolve(null!));
        Assert.False(resolver.Resolve(new CardEnteredPlayEvent
        {
            Controller = controller
        }));
        Assert.False(resolver.Resolve(new CardEnteredPlayEvent
        {
            Source = source
        }));
    }

    [Fact]
    public void EachHandlerRunsAtMostOncePerEvent()
    {
        (GameInstance game, PlayerState controller) = GameFixture();
        CardInstance source = SourceWithAbilities("repair", "REPAIR", " repair ");
        var handler = new CountingHandler("repair", true);
        var resolver = new CardSpecificAbilityResolver(game, new[] { handler });

        bool resolved = resolver.Resolve(EventFor(source, controller));

        Assert.True(resolved);
        Assert.Equal(1, handler.CallCount);
    }

    private static (GameInstance Game, PlayerState Controller) GameFixture()
    {
        var first = new PlayerState(new Deck());
        var second = new PlayerState(new Deck());
        return (
            new GameInstance(first, second, new CardInstanceIDGenerator()),
            first);
    }

    private static CardInstance SourceWithAbilities(params string[] abilityKeys)
    {
        var data = new EffectCardData(
            "Ability Source",
            TestCardIDs.FromInt(62301),
            0,
            -1,
            CardType.Instant)
        {
            AbilityKeys = abilityKeys
        };
        return new CardInstance(data, 62301);
    }

    private static CardEnteredPlayEvent EventFor(
        CardInstance source,
        PlayerState controller)
    {
        return new CardEnteredPlayEvent
        {
            Source = source,
            Controller = controller,
            Biome = BiomeType.Tundra
        };
    }

    private sealed class CountingHandler : ICardAbilityHandler
    {
        public CountingHandler(string abilityKey, bool result)
        {
            AbilityKey = abilityKey;
            Result = result;
        }

        public string AbilityKey { get; }
        public bool Result { get; }
        public int CallCount { get; private set; }

        public bool Resolve(GameInstance game, AbilityEvent abilityEvent)
        {
            CallCount++;
            return Result;
        }
    }
}
