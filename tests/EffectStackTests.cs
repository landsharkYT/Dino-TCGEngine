internal sealed class RecordingPendingEffect : PendingEffect
{
    private readonly List<int> _resolutionOrder;
    private readonly int _id;
    private readonly bool _shouldResolve;

    public RecordingPendingEffect(
        PlayerState controller,
        int id,
        List<int> resolutionOrder,
        bool shouldResolve = true)
        : base(null, controller)
    {
        _id = id;
        _resolutionOrder = resolutionOrder;
        _shouldResolve = shouldResolve;
    }

    public override bool Resolve(GameInstance game)
    {
        _resolutionOrder.Add(_id);
        return _shouldResolve;
    }
}

internal static partial class SmokeTests
{
    private static RecordingPendingEffect Pending(
        PlayerState controller,
        int id,
        List<int> order,
        bool shouldResolve = true)
    {
        return new RecordingPendingEffect(controller, id, order, shouldResolve);
    }

    private static void EffectStackSmoke()
    {
        var stack = new EffectStack();
        var player = new PlayerState(new Deck());
        var order = new List<int>();
        var first = Pending(player, 1, order);
        var second = Pending(player, 2, order);

        Check(!stack.HasPendingEffects() && stack.Count() == 0 &&
            stack.Peek() == null && stack.Pop() == null,
            "An empty effect stack should report no pending effects and return null from Peek and Pop.");

        var nullRejected = false;
        try
        {
            stack.Push(null!);
        }
        catch (ArgumentNullException)
        {
            nullRejected = true;
        }

        Check(nullRejected, "EffectStack.Push should reject null effects.");
        stack.Push(first);
        Check(stack.HasPendingEffects() && stack.Count() == 1 && stack.Peek() == first,
            "Pushing an effect should make it pending and Peek should return it without removing it.");
        stack.Push(second);
        Check(stack.Count() == 2 && stack.Peek() == second,
            "The newest effect should be at the top of the stack.");
        Check(stack.Pop() == second && stack.Count() == 1 && stack.Peek() == first,
            "Pop should return and remove the newest effect.");
        Check(stack.Pop() == first && !stack.HasPendingEffects() && stack.Count() == 0,
            "Multiple effects should be removed in last-in, first-out order.");
    }

    private static void ResponseWindowLifecycleSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        var order = new List<int>();
        var first = Pending(active, 1, order);
        var second = Pending(active, 2, order);

        Check(!game.IsResponseWindowOpen() && game.GetPriorityPlayer() == null,
            "A started game should begin without a response window or priority player.");
        Check(game.AddPendingEffect(first, active) &&
            game.HasPendingEffects() &&
            game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == opponent,
            "Adding an effect should open the response window and give priority to the opponent.");
        Check(!game.PassPriority(active) && game.GetPriorityPlayer() == opponent,
            "The wrong player should not be able to pass priority.");
        Check(game.PassPriority(opponent) &&
            game.HasPendingEffects() &&
            game.GetPriorityPlayer() == active &&
            order.Count == 0,
            "The first valid pass should transfer priority without resolving the effect.");
        Check(game.PassPriority(active) &&
            !game.HasPendingEffects() &&
            !game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == null &&
            order.SequenceEqual(new[] { 1 }),
            "The second valid pass should resolve and remove the top effect, then close the window.");

        Check(game.AddPendingEffect(first, active) &&
            game.PassPriority(opponent) &&
            game.GetPriorityPlayer() == active &&
            game.AddPendingEffect(second, active) &&
            game.GetPriorityPlayer() == opponent &&
            game.PassPriority(opponent) &&
            game.PassPriority(active) &&
            order.SequenceEqual(new[] { 1, 2 }) &&
            game.HasPendingEffects() &&
            game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == active,
            "Adding a new effect should reset consecutive passes while retaining the response window for remaining effects.");

        Check(game.PassPriority(active) &&
            game.PassPriority(opponent) &&
            !game.HasPendingEffects() &&
            !game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == null &&
            order.SequenceEqual(new[] { 1, 2, 1 }),
            "After the remaining effect resolves, the stack and priority state should be cleared.");
        Check(!game.PassPriority(active),
            "Passing priority when no response window is open should fail.");
    }

    private static void ResponseWindowResolutionOrderSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        var order = new List<int>();
        var first = Pending(active, 10, order);
        var second = Pending(opponent, 20, order);

        Check(game.AddPendingEffect(first, active) &&
            game.AddPendingEffect(second, opponent) &&
            game.GetPriorityPlayer() == active,
            "Multiple pending effects should remain stacked while the newest effect grants priority to the active player.");
        Check(game.PassPriority(active) && game.PassPriority(opponent) &&
            order.SequenceEqual(new[] { 20 }) &&
            game.HasPendingEffects() &&
            game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == active,
            "The newest effect should resolve first and leave older effects pending with priority returned to the active player.");
        Check(game.PassPriority(active) && game.PassPriority(opponent) &&
            order.SequenceEqual(new[] { 20, 10 }) &&
            !game.HasPendingEffects() &&
            !game.IsResponseWindowOpen(),
            "Remaining effects should resolve in LIFO order and close the response window when empty.");
    }

    private static void ResponseWindowValidationSmoke()
    {
        var setupGame = new GameInstance(
            new PlayerState(new Deck()),
            new PlayerState(new Deck()),
            new CardInstanceIDGenerator());
        var setupPlayer = new PlayerState(new Deck());
        var setupOrder = new List<int>();
        Check(!setupGame.AddPendingEffect(Pending(setupPlayer, 30, setupOrder), setupPlayer) &&
            !setupGame.PassPriority(setupPlayer),
            "Effects and priority passes should be rejected before the game becomes active.");

        var game = NewStartedGame(out var active, out var opponent);
        var outsider = new PlayerState(new Deck());
        var order = new List<int>();
        Check(!game.AddPendingEffect(null!, active) &&
            !game.AddPendingEffect(Pending(outsider, 31, order), outsider) &&
            !game.AddPendingEffect(Pending(active, 32, order), outsider),
            "Null effects, outsider players, and unknown players should be rejected.");

        var normalCard = Instance(53000);
        Check(normalCard.SendToHand() && active.Hand.Push(normalCard) &&
            game.GetCurrentPhase == GameInstance.GamePhases.Untap,
            "The normal-play validation card should be prepared in the active player's hand.");
        Check(!game.PlayCard(active, normalCard, BiomeType.Tundra),
            "A normal Main-phase card should not play outside Main.");

        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase() &&
            game.GetCurrentPhase == GameInstance.GamePhases.Main &&
            active.AddBiomass(2) && game.PlayCard(active, normalCard, BiomeType.Tundra),
            "A normal Main-phase card should play when no effects are pending.");

        var pendingCard = Instance(53001);
        Check(pendingCard.SendToHand() && active.Hand.Push(pendingCard) &&
            game.AddPendingEffect(Pending(active, 33, order), active) &&
            !game.PlayCard(active, pendingCard, BiomeType.Tundra) &&
            active.Hand.Contains(pendingCard),
            "Normal Main-phase card play should be blocked while an effect is pending.");

        var failed = Pending(active, 34, order, shouldResolve: false);
        Check(game.AddPendingEffect(failed, active) &&
            game.PassPriority(opponent) &&
            !game.PassPriority(active) &&
            game.HasPendingEffects() &&
            game.IsResponseWindowOpen() &&
            game.GetPriorityPlayer() == active,
            "A failed effect resolution should not silently remove the effect from the stack.");
    }
}
