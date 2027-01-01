public sealed class BuriedStratumInstantEffect : InstantEffect
{
    public BuriedStratumInstantEffect(CardInstance instantCard, PlayerState controller) : base(instantCard, controller)
    {
    }
    protected override bool ResolveInstant(GameInstance game)
    {
        PlayerState? opponent = game.GetOpponent(Controller);
        if (opponent == null)
        {
            return false;
        }

        int cardsToMill = opponent.Tarpits.Size() >= 12 ? 9 : 5;
        return opponent.TryMillTopCardsToTarpits(cardsToMill, out _);
    }
}
