public sealed class MeteorShowerInstantEffect : InstantEffect
{
    public MeteorShowerInstantEffect(CardInstance instantCard, PlayerState controller) : base(instantCard, controller){}

    protected override bool ResolveInstant(GameInstance game)
    {
        List<CardInstance> dinosaursToRemove = new List<CardInstance>();
        foreach (CardInstance card in game.Board.GetCardsInPlay())
        {
            if (card.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (card.GetCurrentSize() < 8)
            {
                continue;
            }
            dinosaursToRemove.Add(card);
        }
        foreach (CardInstance dinosaur in dinosaursToRemove)
        {
            // Earlier removals may have caused this dinosaur to leave play too.
            if (!game.Board.IsCardInPlay(dinosaur))
            {
                continue;
            }
            if (!game.Board.SendCardToTarpits(dinosaur))
            {
                return false;
            }
        }
        return true;
    }
}