public interface ICardAbilityHandler
{
    string AbilityKey { get; }

    bool Resolve(GameInstance game, AbilityEvent abilityEvent);
}