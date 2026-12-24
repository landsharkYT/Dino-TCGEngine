public sealed class CardSpecificAbilityResolver
{
    private readonly GameInstance _game;
    private readonly Dictionary<string, ICardAbilityHandler> _handlers;

    public CardSpecificAbilityResolver(GameInstance game, IReadOnlyList<ICardAbilityHandler> handlers)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(handlers);
        _game = game;
        _handlers = new Dictionary<string, ICardAbilityHandler>( StringComparer.OrdinalIgnoreCase);
        foreach (ICardAbilityHandler handler in handlers)
        {
            if (handler == null || string.IsNullOrWhiteSpace(handler.AbilityKey))
            {
                throw new ArgumentException("Ability handlers require a non-empty ability key.");
            }
            if (!_handlers.TryAdd(handler.AbilityKey.Trim(), handler))
            {
                throw new ArgumentException($"Duplicate ability handler: {handler.AbilityKey}");
            }
        }
    }
    public bool Resolve(AbilityEvent abilityEvent)
    {
        if (abilityEvent == null || abilityEvent.Source == null || abilityEvent.Controller == null)
        {
            return false;
        }
        bool resolvedAnyAbility = false;
        HashSet<string> resolvedkeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string abilityKey in abilityEvent.Source.GetCurrentAbilityKeys())
        {
            if (!resolvedkeys.Add(abilityKey))
            {
                continue;
            }
            if (!_handlers.TryGetValue(abilityKey, out ICardAbilityHandler? handler))
            {
                continue;
            }
            if (handler.Resolve(_game, abilityEvent))
            {
                resolvedAnyAbility = true;
            }
        }
        return resolvedAnyAbility;
    }
}