public sealed class BorealopeltaUpkeepEffect : PendingEffect
{
    private const string BorealopeltaAbilityKey = "borealopelta-effect";
    private readonly CardInstance _dinosaur;

    public BorealopeltaUpkeepEffect(CardInstance dinosaur, PlayerState controller) : base(dinosaur, controller)
    {
        ArgumentNullException.ThrowIfNull(dinosaur);
        ArgumentNullException.ThrowIfNull(controller);

        _dinosaur = dinosaur;
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (!game.Board.IsCardInPlay(_dinosaur))
        {
            return true;
        }
        if (game.Board.GetController(_dinosaur) != Controller)
        {
            return true;
        }
        if (!_dinosaur.GetCurrentAbilityKeys().Contains(BorealopeltaAbilityKey, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }
        if (_dinosaur.DidAttackSinceLastTurn() || !_dinosaur.HasKeyword(Keywords.Camo.Name))
        {
            return true;
        }
        return _dinosaur.RegainCamo();
    }
}
