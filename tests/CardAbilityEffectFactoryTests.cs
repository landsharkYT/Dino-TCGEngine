using Xunit;

public sealed class CardAbilityEffectFactoryTests
{
    [Fact]
    public void ReinforceKeyCreatesReinforceEffect()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();

        PlayerState controller =
            new PlayerState(new Deck());

        CardInstance card = CreateReinforceCard();
        CardInstance target = CreateDinosaur();

        bool created = factory.TryCreate(
            card,
            controller,
            target,
            out InstantEffect? effect);

        Assert.True(created);
        Assert.IsType<ReinforceInstantEffect>(effect);
        Assert.Same(card, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);
    }

    [Fact]
    public void UnknownAbilityKeyDoesNotCreateEffect()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();

        PlayerState controller =
            new PlayerState(new Deck());

        CardInstance card = CreateUnknownInstant();
        CardInstance target = CreateDinosaur();

        bool created = factory.TryCreate(
            card,
            controller,
            target,
            out InstantEffect? effect);

        Assert.False(created);
        Assert.Null(effect);
    }

    [Fact]
    public void ReinforceRequiresATarget()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();

        PlayerState controller =
            new PlayerState(new Deck());

        CardInstance card = CreateReinforceCard();

        bool created = factory.TryCreate(
            card,
            controller,
            null,
            out InstantEffect? effect);

        Assert.False(created);
        Assert.Null(effect);
    }

    [Fact]
    public void FactoryRejectsNonInstantCards()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();

        PlayerState controller =
            new PlayerState(new Deck());

        CardInstance dinosaur = CreateDinosaur();
        CardInstance target = CreateDinosaur();

        bool created = factory.TryCreate(
            dinosaur,
            controller,
            target,
            out InstantEffect? effect);

        Assert.False(created);
        Assert.Null(effect);
    }

    [Fact]
    public void FactoryRejectsNullCard()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();

        bool created = factory.TryCreate(
            null!,
            new PlayerState(new Deck()),
            CreateDinosaur(),
            out InstantEffect? effect);

        Assert.False(created);
        Assert.Null(effect);
    }

    [Fact]
    public void FactoryRejectsNullController()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();

        bool created = factory.TryCreate(
            CreateReinforceCard(),
            null!,
            CreateDinosaur(),
            out InstantEffect? effect);

        Assert.False(created);
        Assert.Null(effect);
    }

    [Fact]
    public void FactorySkipsUnknownKeyAndFindsKnownKey()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateInstantWithKeys(
            70005,
            "unknown-effect",
            "reinforce-effect");

        bool created = factory.TryCreate(
            card,
            controller,
            CreateDinosaur(),
            out InstantEffect? effect);

        Assert.True(created);
        Assert.IsType<ReinforceInstantEffect>(effect);
    }

    [Fact]
    public void FactoryNormalizesAbilityKeyWhitespaceAndCase()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateInstantWithKeys(
            70006,
            "  REINFORCE-EFFECT  ");

        bool created = factory.TryCreate(
            card,
            controller,
            CreateDinosaur(),
            out InstantEffect? effect);

        Assert.True(created);
        Assert.IsType<ReinforceInstantEffect>(effect);
    }

    [Fact]
    public void FactoryRejectsDuplicateRegistration()
    {
        CardAbilityEffectFactory factory = new CardAbilityEffectFactory();

        factory.Register(
            "custom-effect",
            (_, _, _) => null);

        Assert.Throws<ArgumentException>(() => factory.Register(
            " CUSTOM-EFFECT ",
            (_, _, _) => null));
    }

    [Fact]
    public void FactoryRejectsEmptyRegistrationKey()
    {
        CardAbilityEffectFactory factory = new CardAbilityEffectFactory();

        Assert.Throws<ArgumentException>(() => factory.Register(
            "  ",
            (_, _, _) => null));
    }

    [Fact]
    public void FactoryPreservesCardAndControllerIdentity()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateReinforceCard();

        Assert.True(factory.TryCreate(
            card,
            controller,
            CreateDinosaur(),
            out InstantEffect? effect));
        Assert.Same(card, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);
    }

    [Fact]
    public void GameInstanceCanPlayAndResolveMappedReinforce()
    {
        PlayerState firstPlayer =
            new PlayerState(CreateGameDeck(71000));

        PlayerState secondPlayer =
            new PlayerState(CreateGameDeck(72000));

        GameInstance game = new GameInstance(
            firstPlayer,
            secondPlayer,
            new CardInstanceIDGenerator());

        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, firstPlayer, secondPlayer));

        PlayerState activePlayer =
            game.GetActivePlayer()!;

        PlayerState opponent =
            activePlayer == firstPlayer
                ? secondPlayer
                : firstPlayer;

        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        CardInstance target = CreatePlayTarget();

        Assert.True(target.SendToHand());
        Assert.True(activePlayer.Hand.Push(target));
        Assert.True(activePlayer.AddBiomass(10));

        Assert.True(
            game.PlayCard(
                activePlayer,
                target,
                BiomeType.Tundra));

        Assert.True(target.ApplyArmorDamage(1));
        Assert.Equal(1, target.GetCurrentDefense());

        CardInstance reinforce = CreateReinforceCard();

        Assert.True(reinforce.SendToHand());
        Assert.True(activePlayer.Hand.Push(reinforce));
        Assert.True(game.OpenResponseWindow(activePlayer));

        Assert.True(
            game.PlayMappedInstant(
                activePlayer,
                reinforce,
                target));

        Assert.Equal(CardZones.Stack, reinforce.GetCurrentZoneName());
        Assert.False(activePlayer.Hand.Contains(reinforce));

        Assert.True(game.PassPriority(opponent));
        Assert.True(game.PassPriority(activePlayer));

        Assert.Equal(CardZones.Tarpits, reinforce.GetCurrentZoneName());
        Assert.Equal(2, target.GetCurrentDefense());
        Assert.False(game.IsResponseWindowOpen());
    }

    private static CardInstance CreatePlayTarget()
    {
        DinoCardData data = new DinoCardData(
            "Play Target",
            TestCardIDs.FromInt(70004),
            1,
            5,
            3,
            2,
            2,
            -1,
            "play-target",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());

        return new CardInstance(data, 70004);
    }

    private static Deck CreateGameDeck(int firstInstanceID)
    {
        Deck deck = new Deck();

        for (int index = 0; index < 60; index++)
        {
            DinoCardData data = new DinoCardData(
                $"Deck Dinosaur {index}",
                TestCardIDs.FromInt(firstInstanceID + index),
                0,
                1,
                0,
                0,
                1,
                -1,
                "deck-dinosaur",
                (int)TribeType.Tyrannosaurs,
                new List<string>(),
                new List<KeywordType>());

            CardInstance card = new CardInstance(
                data,
                firstInstanceID + index);

            Assert.True(deck.Push(card));
        }

        return deck;
    }

    private static CardInstance CreateReinforceCard()
    {
        EffectCardData data = new EffectCardData(
            "Reinforce",
            TestCardIDs.FromInt(70001),
            1,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string>
            {
                "reinforce-effect"
            }
        };

        return new CardInstance(data, 70001);
    }

    private static CardInstance CreateUnknownInstant()
    {
        EffectCardData data = new EffectCardData(
            "Unknown Instant",
            TestCardIDs.FromInt(70002),
            1,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string>
            {
                "unknown-effect"
            }
        };

        return new CardInstance(data, 70002);
    }

    private static CardInstance CreateInstantWithKeys(
        long instanceID,
        params string[] abilityKeys)
    {
        EffectCardData data = new EffectCardData(
            "Mapped Instant",
            TestCardIDs.FromInt((int)instanceID),
            1,
            -1,
            CardType.Instant)
        {
            AbilityKeys = abilityKeys.ToList().AsReadOnly()
        };

        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateDinosaur()
    {
        DinoCardData data = new DinoCardData(
            "Target Dinosaur",
            TestCardIDs.FromInt(70003),
            1,
            5,
            3,
            2,
            2,
            -1,
            "target-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());

        return new CardInstance(data, 70003);
    }
}
