internal sealed class RecordingInstantEffect : InstantEffect
{
    private readonly List<int> _resolutionOrder;
    private readonly int _id;
    private readonly bool _shouldResolve;

    public int ResolveCount { get; private set; }

    public RecordingInstantEffect(
        CardInstance instantCard,
        PlayerState controller,
        int id,
        List<int> resolutionOrder,
        bool shouldResolve = true)
        : base(instantCard, controller)
    {
        _id = id;
        _resolutionOrder = resolutionOrder;
        _shouldResolve = shouldResolve;
    }

    protected override bool ResolveInstant(GameInstance game)
    {
        ResolveCount++;
        _resolutionOrder.Add(_id);
        return _shouldResolve;
    }
}

internal static partial class SmokeTests
{
    private static CardInstance InstantCard(long id, int cost = 2)
    {
        return new CardInstance(
            new EffectCardData($"Test Instant {id}", TestCardIDs.FromInt((int)id), cost, 1, CardType.Instant),
            id);
    }

    private static void PutInstantInHand(PlayerState player, CardInstance card)
    {
        Check(card.SendToHand() && player.Hand.Push(card),
            "The test Instant should be placed in its controller's Hand.");
    }

    private static void PrepareInstantGame(
        out GameInstance game,
        out PlayerState active,
        out PlayerState opponent,
        out CardInstance card,
        int cost = 2)
    {
        game = NewStartedGame(out active, out opponent);
        card = InstantCard(54000 + cost, cost);
        PutInstantInHand(active, card);
        Check(active.AddBiomass(cost), "The Instant fixture should receive enough Biomass.");
    }

    private static void OpenForInstant(GameInstance game, PlayerState player)
    {
        Check(game.OpenResponseWindow(player),
            "The Instant fixture should open a response window.");
    }

    private static void ResponseWindowOpeningBoundariesSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        var outsider = new PlayerState(new Deck());

        Check(game.OpenResponseWindow(active) &&
            game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == active,
            "An active game should open a response window for the requested player.");
        Check(!game.OpenResponseWindow(opponent),
            "A second response window should be rejected while one is already open.");

        var setup = new GameInstance(
            new PlayerState(new Deck()),
            new PlayerState(new Deck()),
            new CardInstanceIDGenerator());
        Check(!setup.OpenResponseWindow(active),
            "A setup game should not open a response window.");

        Check(!game.OpenResponseWindow(null!) &&
            !game.OpenResponseWindow(outsider),
            "Null and outsider players should not open response windows.");

        var order = new List<int>();
        var pending = Pending(active, 54001, order);
        Check(game.PassPriority(active) &&
            game.GetPriorityPlayer() == opponent,
            "The first valid pass should transfer priority from the requested player.");
        Check(game.PassPriority(opponent) &&
            !game.IsResponseWindowOpen(),
            "The second pass should close an empty response window.");

        Check(game.AddPendingEffect(pending, active) &&
            !game.OpenResponseWindow(active),
            "A response window cannot be opened while effects are pending.");
    }

    private static void InstantPlayValidationSmoke()
    {
        PrepareInstantGame(out var game, out var active, out var opponent, out var card);
        var order = new List<int>();
        var effect = new RecordingInstantEffect(card, active, 1, order);
        OpenForInstant(game, active);

        Check(!game.PlayInstant(opponent, card, effect) &&
            game.GetPriorityPlayer() == active &&
            game.IsResponseWindowOpen(),
            "A player without priority cannot play an Instant or alter the response window.");

        Check(!game.PlayInstant(active, null!, effect) &&
            !game.PlayInstant(active, card, null!),
            "Null Instant cards and effects should be rejected.");

        var otherCard = InstantCard(54002);
        var otherEffect = new RecordingInstantEffect(otherCard, active, 2, order);
        Check(!game.PlayInstant(active, card, otherEffect),
            "An effect linked to another card should be rejected.");

        var outsider = new PlayerState(new Deck());
        var outsiderEffect = new RecordingInstantEffect(card, outsider, 3, order);
        Check(!game.PlayInstant(active, card, outsiderEffect),
            "An effect controlled by another player should be rejected.");

        var normal = Instance(54003);
        Check(normal.SendToHand() && active.Hand.Push(normal),
            "The non-Instant validation card should be placed in Hand.");
        var normalEffectCard = InstantCard(54004);
        var normalEffect = new RecordingInstantEffect(normalEffectCard, active, 4, order);
        Check(!game.PlayInstant(active, normal, normalEffect),
            "A non-Instant card should be rejected.");

        var offHand = InstantCard(54005);
        var offHandEffect = new RecordingInstantEffect(offHand, active, 5, order);
        Check(!game.PlayInstant(active, offHand, offHandEffect),
            "An Instant not in Hand should be rejected.");

        var outsideWindow = NewStartedGame(out var outsideActive, out _);
        var outsideCard = InstantCard(54006);
        PutInstantInHand(outsideActive, outsideCard);
        outsideActive.AddBiomass(2);
        var outsideEffect = new RecordingInstantEffect(outsideCard, outsideActive, 6, order);
        Check(!outsideWindow.PlayInstant(outsideActive, outsideCard, outsideEffect),
            "An Instant cannot be played outside a response window.");

        var poorGame = NewStartedGame(out var poorPlayer, out _);
        var poorCard = InstantCard(54007, 3);
        PutInstantInHand(poorPlayer, poorCard);
        Check(poorPlayer.AddBiomass(2), "The insufficient-Biomass fixture should receive two Biomass.");
        Check(poorGame.OpenResponseWindow(poorPlayer), "The insufficient-Biomass fixture should open a window.");
        var poorEffect = new RecordingInstantEffect(poorCard, poorPlayer, 7, order);
        Check(!poorGame.PlayInstant(poorPlayer, poorCard, poorEffect) &&
            poorPlayer.GetCurrentBiomass() == 2 &&
            poorPlayer.Hand.Contains(poorCard) &&
            !poorCard.IsOnStack(),
            "Insufficient Biomass should reject the Instant without spending or moving it.");
    }

    private static void InstantPlayAndResolutionSmoke()
    {
        PrepareInstantGame(out var game, out var active, out var opponent, out var card);
        var order = new List<int>();
        var effect = new RecordingInstantEffect(card, active, 10, order);
        OpenForInstant(game, active);

        var before = active.GetCurrentBiomass();
        Check(game.PlayInstant(active, card, effect) &&
            !active.Hand.Contains(card) &&
            card.GetCurrentZoneName() == CardZones.Stack &&
            card.IsOnStack() &&
            active.GetCurrentBiomass() == before - card.GetCurrentBiomassCost() &&
            game.GetPriorityPlayer() == opponent &&
            game.IsResponseWindowOpen(),
            "The priority player should play an Instant, pay once, move it to the stack, and pass priority.");

        Check(game.PassPriority(opponent) &&
            game.HasPendingEffects() &&
            effect.ResolveCount == 0,
            "The first pass should not resolve the Instant.");
        Check(game.PassPriority(active) &&
            effect.ResolveCount == 1 &&
            !game.HasPendingEffects() &&
            !game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == null &&
            card.IsInTarpits() &&
            active.Tarpits.Contains(card) &&
            active.GetCurrentBiomass() == before - card.GetCurrentBiomassCost(),
            "The second pass should resolve the Instant once, move it to Tarpits, retain payment, and close the window.");
    }

    private static void InstantResolutionOrderSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        var first = InstantCard(54010);
        var second = InstantCard(54011);
        PutInstantInHand(active, first);
        PutInstantInHand(active, second);
        Check(active.AddBiomass(4) && game.OpenResponseWindow(active),
            "The LIFO Instant fixture should be prepared.");
        var order = new List<int>();
        var firstEffect = new RecordingInstantEffect(first, active, 1, order);
        var secondEffect = new RecordingInstantEffect(second, active, 2, order);

        Check(game.PlayInstant(active, first, firstEffect) &&
            game.PassPriority(opponent) &&
            game.PlayInstant(active, second, secondEffect),
            "The active player should be able to add a second Instant after passing priority.");
        Check(game.PassPriority(opponent) && game.PassPriority(active) &&
            order.SequenceEqual(new[] { 2 }) &&
            game.HasPendingEffects() && first.IsOnStack() &&
            !second.IsOnStack() && second.IsInTarpits() &&
            game.GetPriorityPlayer() == active,
            "The second Instant should resolve first while the first remains pending.");
        Check(game.PassPriority(active) && game.PassPriority(opponent) &&
            order.SequenceEqual(new[] { 2, 1 }) &&
            !game.HasPendingEffects() && !game.IsResponseWindowOpen(),
            "The first Instant should resolve second and close the response window.");

        var failedCard = InstantCard(54012);
        PutInstantInHand(active, failedCard);
        Check(active.AddBiomass(2) && game.OpenResponseWindow(active),
            "The failed-resolution fixture should open a fresh response window.");
        var failed = new RecordingInstantEffect(failedCard, active, 3, order, shouldResolve: false);
        Check(game.PlayInstant(active, failedCard, failed) &&
            game.PassPriority(opponent) &&
            !game.PassPriority(active) &&
            failed.ResolveCount == 1 &&
            game.HasPendingEffects() &&
            game.IsResponseWindowOpen() &&
            failedCard.IsOnStack(),
            "A failed resolution should leave the effect and Instant pending rather than silently removing them.");
    }

    private static void InstantRollbackAndRejectionSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        var order = new List<int>();
        var card = InstantCard(54020, 2);
        PutInstantInHand(active, card);
        Check(active.AddBiomass(2) && game.OpenResponseWindow(active),
            "The rollback fixture should open a response window.");
        var initialHand = active.Hand.Size();
        var initialTarpits = active.Tarpits.Size();
        var effect = new RecordingInstantEffect(card, active, 20, order);

        Check(!game.PlayInstant(opponent, card, effect) &&
            active.Hand.Contains(card) &&
            active.Hand.Size() == initialHand &&
            active.Tarpits.Size() == initialTarpits &&
            active.GetCurrentBiomass() == 2 &&
            game.GetPriorityPlayer() == active &&
            game.IsResponseWindowOpen(),
            "A rejected Instant should leave priority, the response window, Biomass, Hand, and Tarpits unchanged.");

        var nonHandInstant = InstantCard(54021);
        Check(nonHandInstant.SendToTarpits() &&
            nonHandInstant.SendToStack() == false &&
            nonHandInstant.IsInTarpits(),
            "A direct SendToStack failure should leave a non-Hand card unchanged for caller rollback.");

        var outsider = new PlayerState(new Deck());
        var pending = Pending(outsider, 21, order);
        Check(!game.AddPendingEffect(pending, outsider) &&
            active.Hand.Contains(card) &&
            active.Tarpits.Size() == initialTarpits &&
            game.GetPriorityPlayer() == active &&
            game.IsResponseWindowOpen(),
            "A rejected AddPendingEffect should not mutate the existing card, Biomass, priority, or response window.");
    }
}
