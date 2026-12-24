public sealed class MarrowExtractionInstantEffect : TargetedInstantEffect
{
    public CardInstance SelectedCard { get; }

    public MarrowExtractionInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance target, CardInstance selectedCard) : base(instantCard, controller, target)
    {
        ArgumentNullException.ThrowIfNull(selectedCard);
        SelectedCard = selectedCard;
    }

    public override bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!base.CanPlay(game))
        {
            return false;
        }
        return IsSelectedCardInTarpits();
    }

    protected override bool IsTargetLegal(GameInstance game, CardInstance target)
    {
        return TryGetLegalLivingDinosaurController(game, target, out _);
    }

    protected override bool ResolveAgainstTarget(GameInstance game, CardInstance target)
    {
        // The selected card may have left the Tarpits while this Instant was pending.
        if (!IsSelectedCardInTarpits())
        {
            return true;
        }
        CardInstance? removedCard = Controller.Tarpits.SearchAndRemove(card => card == SelectedCard);
        if (removedCard == null)
        {
            return true;
        }
        if (!removedCard.SendToExile())
        {
            Controller.Tarpits.Push(removedCard);
            return false;
        }
        if (!Controller.Exile.Push(removedCard))
        {
            removedCard.SendToTarpits();
            Controller.Tarpits.Push(removedCard);
            return false;
        }
        return game.CardEffects.HealCard(target, 4);
    }

    private bool IsSelectedCardInTarpits()
    {
        return Controller.Tarpits.Contains(SelectedCard) && SelectedCard.IsInTarpits();
    }
}