internal sealed class TestTargetedInstantEffect : TargetedInstantEffect
{
    private readonly bool _legal;

    public int ResolveCount { get; private set; }

    public TestTargetedInstantEffect(
        CardInstance instantCard,
        PlayerState controller,
        CardInstance target,
        bool legal = true)
        : base(instantCard, controller, target)
    {
        _legal = legal;
    }

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return _legal && target.IsInPlay();
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        ResolveCount++;
        return target.ModifyCurrentHealthWithoutDeathResolution(-1, false);
    }
}

internal static partial class SmokeTests
{
    private static void InstantTimingBoundariesSmoke()
    {
        var setup = new GameInstance(
            new PlayerState(new Deck()),
            new PlayerState(new Deck()),
            new CardInstanceIDGenerator());
        var setupPlayer = new PlayerState(new Deck());
        var setupCard = InstantCard(54100);
        PutInstantInHand(setupPlayer, setupCard);
        var setupEffect = new RecordingInstantEffect(setupCard, setupPlayer, 100, new List<int>());
        Check(!setup.PlayInstant(setupPlayer, setupCard, setupEffect),
            "An Instant cannot be played before the game starts.");

        var game = NewStartedGame(out var active, out var opponent);
        var activeCard = InstantCard(54101);
        var opponentCard = InstantCard(54102);
        PutInstantInHand(active, activeCard);
        PutInstantInHand(opponent, opponentCard);
        Check(active.AddBiomass(4) && opponent.AddBiomass(2) &&
            game.OpenResponseWindow(active),
            "The timing fixture should open a response window for the active player.");
        var order = new List<int>();
        var activeEffect = new RecordingInstantEffect(activeCard, active, 101, order);
        var opponentEffect = new RecordingInstantEffect(opponentCard, opponent, 102, order);

        Check(game.PlayInstant(opponent, opponentCard, opponentEffect) == false &&
            game.GetPriorityPlayer() == active,
            "A player without priority cannot play an Instant.");
        Check(game.PassPriority(active) && game.GetPriorityPlayer() == opponent,
            "Passing priority should alternate to the other player.");
        Check(game.PlayInstant(opponent, opponentCard, opponentEffect),
            "Either player should be able to play an Instant when they have priority.");
        Check(game.PassPriority(active) && game.PassPriority(opponent) &&
            order.SequenceEqual(new[] { 102 }),
            "Two consecutive passes should resolve the top effect.");
    }

    private static void InstantCostAndMovementBoundariesSmoke()
    {
        var game = NewStartedGame(out var active, out _);
        var order = new List<int>();
        var card = InstantCard(54110, 3);
        PutInstantInHand(active, card);
        Check(active.AddBiomass(2) && game.OpenResponseWindow(active),
            "The insufficient-cost fixture should open a response window.");
        var effect = new RecordingInstantEffect(card, active, 110, order);
        Check(!game.PlayInstant(active, card, effect) &&
            active.GetCurrentBiomass() == 2 &&
            active.Hand.Contains(card) &&
            card.GetCurrentZoneName() == CardZones.Hand,
            "Insufficient Biomass should reject the play without spending or moving the Instant.");

        var sources = new[]
        {
            (CardZones.Tarpits, (Func<CardInstance>)(() => InstantCard(54111))),
            ("exile", (Func<CardInstance>)(() => InstantCard(54112))),
            (CardZones.Biomass, (Func<CardInstance>)(() => InstantCard(54113))),
            ("deck", (Func<CardInstance>)(() => InstantCard(54114)))
        };
        foreach (var (zone, create) in sources)
        {
            var offHand = create();
            if (zone == CardZones.Tarpits) Check(offHand.SendToTarpits(), "The Tarpits fixture should be prepared.");
            if (zone == "exile") Check(offHand.SendToExile(), "The Exile fixture should be prepared.");
            if (zone == CardZones.Biomass) Check(offHand.SendToHand() && offHand.SendToBiomass(), "The Biomass fixture should be prepared.");
            if (zone == "deck") active.Deck.Push(offHand);
            var offHandEffect = new RecordingInstantEffect(offHand, active, 115, order);
            Check(!game.PlayInstant(active, offHand, offHandEffect) &&
                offHand.GetCurrentZoneName() == zone,
                $"An Instant should not be played from {zone}.");
        }

        var normal = Instance(54115);
        PutInstantInHand(active, normal);
        var normalEffectCard = InstantCard(54116);
        var normalEffect = new RecordingInstantEffect(normalEffectCard, active, 116, order);
        Check(!game.PlayInstant(active, normal, normalEffect),
            "A non-Instant card should be rejected.");
    }

    private static void InstantStackAndFailureBoundariesSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        var first = InstantCard(54120);
        var second = InstantCard(54121);
        PutInstantInHand(active, first);
        PutInstantInHand(active, second);
        Check(active.AddBiomass(4) && game.OpenResponseWindow(active),
            "The stack fixture should be prepared.");
        var order = new List<int>();
        var firstEffect = new RecordingInstantEffect(first, active, 1, order);
        var secondEffect = new RecordingInstantEffect(second, active, 2, order);

        Check(game.PlayInstant(active, first, firstEffect) &&
            game.PassPriority(opponent) &&
            game.PlayInstant(active, second, secondEffect),
            "A second Instant should be playable after the first player passes.");
        Check(game.PassPriority(opponent) && game.PassPriority(active) &&
            order.SequenceEqual(new[] { 2 }) && first.IsOnStack() &&
            game.HasPendingEffects() && game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == active,
            "The newest Instant should resolve first while the older one remains pending.");
        Check(game.PassPriority(active) && game.PassPriority(opponent) &&
            order.SequenceEqual(new[] { 2, 1 }) &&
            !game.HasPendingEffects() && !game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == null &&
            firstEffect.ResolveCount == 1 && secondEffect.ResolveCount == 1,
            "Each effect should resolve exactly once and close the response window when empty.");

        var failedCard = InstantCard(54122);
        PutInstantInHand(active, failedCard);
        Check(active.AddBiomass(2) && game.OpenResponseWindow(active),
            "The failed-resolution fixture should open a new response window.");
        var failed = new RecordingInstantEffect(failedCard, active, 3, order, shouldResolve: false);
        Check(game.PlayInstant(active, failedCard, failed) &&
            game.PassPriority(opponent) &&
            !game.PassPriority(active) &&
            game.HasPendingEffects() &&
            game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == active &&
            failedCard.IsOnStack(),
            "A failed resolution should remain pending and preserve priority state.");
    }

    private static void InstantTargetingBoundariesSmoke()
    {
        var game = NewStartedGame(out var active, out _);
        var target = Instance(54130);
        Check(target.DinoEnterPlay(BiomeType.Tundra), "The legal target should be in play.");

        var illegalCard = InstantCard(54131);
        PutInstantInHand(active, illegalCard);
        Check(active.AddBiomass(2) && game.OpenResponseWindow(active),
            "The illegal-target fixture should open a response window.");
        var illegal = new TestTargetedInstantEffect(illegalCard, active, target, legal: false);
        Check(!illegal.HasLegalTarget(game) &&
            !game.PlayInstant(active, illegalCard, illegal) &&
            active.GetCurrentBiomass() == 2 &&
            active.Hand.Contains(illegalCard),
            "An illegal target should reject the Instant before payment and leave it in Hand.");

        var legalCard = InstantCard(54132);
        PutInstantInHand(active, legalCard);
        var legal = new TestTargetedInstantEffect(legalCard, active, target);
        Check(game.PlayInstant(active, legalCard, legal),
            "A legal target should allow the Instant to be played.");
        Check(target.SendToTarpits() &&
            game.PassPriority(game.GetPriorityPlayer()!) &&
            game.PassPriority(active) &&
            legal.ResolveCount == 0 &&
            legalCard.IsInTarpits(),
            "A target that leaves play should become illegal and make the Instant do nothing at resolution.");
    }

    private static void ProwlerResponseWindowPlaySmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        var prowler = ProwlerCard(54140);
        var normal = Instance(54141);
        PutInstantInHand(active, prowler);
        PutInstantInHand(active, normal);
        Check(active.AddBiomass(4) && game.OpenResponseWindow(active),
            "The Prowler response fixture should open a response window.");

        Check(game.PlayCard(active, prowler, BiomeType.Tundra) &&
            prowler.IsInPlay() && prowler.IsTapped(),
            "A player with priority should play Prowler outside Main, and it should enter tapped.");
        Check(!game.PlayCard(opponent, normal, BiomeType.Tundra),
            "The player without priority cannot play a normal dinosaur in the response window.");

        var normalGame = NewStartedGame(out var normalPlayer, out _);
        var normalCard = Instance(54142);
        PutInstantInHand(normalPlayer, normalCard);
        Check(normalPlayer.AddBiomass(2) && normalGame.OpenResponseWindow(normalPlayer) &&
            !normalGame.PlayCard(normalPlayer, normalCard, BiomeType.Tundra),
            "A normal dinosaur cannot be played outside Main.");

        var hasteGame = NewStartedGame(out var hastePlayer, out _);
        var hasteProwler = ProwlerCard(54143, haste: true);
        PutInstantInHand(hastePlayer, hasteProwler);
        Check(hastePlayer.AddBiomass(2) && hasteGame.OpenResponseWindow(hastePlayer) &&
            hasteGame.PlayCard(hastePlayer, hasteProwler, BiomeType.Tundra) &&
            !hasteProwler.IsTapped(),
            "Haste should let a Prowler enter untapped during a response window.");
    }

    private static void ProwlerAndHasteAbilityTimingSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var hasteRunner = Instance(54150, keywords: new List<KeywordType>
        {
            Keywords.Runner,
            Keywords.Haste
        });
        PutInstantInHand(player, hasteRunner);
        Check(player.AddBiomass(2) && game.PlayCard(player, hasteRunner, BiomeType.Tundra),
            "The Haste Runner should enter play.");
        Check(game.AdvancePhase() &&
            game.OpenResponseWindow(player) &&
            game.UseRunner(player, hasteRunner, BiomeType.Wetlands) &&
            hasteRunner.GetCurrentBiome() == BiomeType.Wetlands,
            "Haste should allow a dinosaur ability during an Instant-speed priority window.");

        var prowlerGame = NewStartedGame(out var prowlerPlayer, out _);
        AdvanceToMain(prowlerGame);
        var prowlerRunner = Instance(54151, keywords: new List<KeywordType>
        {
            Keywords.Runner,
            Keywords.Prowler
        });
        PutInstantInHand(prowlerPlayer, prowlerRunner);
        Check(prowlerPlayer.AddBiomass(2) && prowlerGame.PlayCard(prowlerPlayer, prowlerRunner, BiomeType.Tundra) &&
            prowlerRunner.UntapCard() &&
            prowlerGame.AdvancePhase() &&
            prowlerGame.OpenResponseWindow(prowlerPlayer) &&
            prowlerGame.UseRunner(prowlerPlayer, prowlerRunner, BiomeType.Wetlands),
            "Prowler should allow its dinosaur abilities during an Instant-speed priority window.");

        var normalGame = NewStartedGame(out var normalPlayer, out _);
        AdvanceToMain(normalGame);
        var normalRunner = Instance(54152, keywords: new List<KeywordType> { Keywords.Runner });
        PutInstantInHand(normalPlayer, normalRunner);
        Check(normalPlayer.AddBiomass(2) && normalGame.PlayCard(normalPlayer, normalRunner, BiomeType.Tundra) &&
            normalRunner.UntapCard() && normalGame.AdvancePhase() && normalGame.OpenResponseWindow(normalPlayer) &&
            !normalGame.UseRunner(normalPlayer, normalRunner, BiomeType.Wetlands),
            "A normal dinosaur ability should remain Main-phase-only.");

        var coldGame = NewStartedGame(out var coldPlayer, out _);
        AdvanceToMain(coldGame);
        var cold = Instance(54153, traits: new List<string> { Traits.Ectotherm }, keywords: new List<KeywordType>
        {
            Keywords.Prowler,
            Keywords.Haste
        });
        PutInstantInHand(coldPlayer, cold);
        Check(coldPlayer.AddBiomass(2) && coldGame.PlayCard(coldPlayer, cold, BiomeType.Tundra) &&
            coldGame.AdvancePhase() &&
            !coldGame.DeclareAttackers(coldPlayer, new List<CardInstance> { cold }),
            "Haste and Prowler should not bypass unrelated cold attack restrictions.");
    }
}
