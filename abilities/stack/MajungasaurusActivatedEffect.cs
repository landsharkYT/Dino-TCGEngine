public sealed class MajungasaurusActivatedEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _selectedCard;
    private readonly int _activatedOnTurn;

    public CardInstance Target => _selectedCard;
    public MajungasaurusActivatedEffect(CardInstance source, PlayerState controller, CardInstance selectedCard, int activatedOnTurn) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(selectedCard);
        _selectedCard = selectedCard;
        _activatedOnTurn = activatedOnTurn;
    }
    public override string GetDisplaySummary()
    {
        return "Exile the chosen dinosaur from Tarpits; heal Majungasaurus and grant +1 ATK.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (Source == null || !game.Board.IsCardInPlay(Source))
        {
            return true;
        }
        if (!_selectedCard.IsInTarpits())
        {
            return true;
        }
        PlayerState? opponent = game.GetNonActivePlayer();
        bool inOwnTarpits = Controller.Tarpits.Contains(_selectedCard);
        bool inOpponentTarpits = opponent != null && opponent.Tarpits.Contains(_selectedCard);
        if (inOwnTarpits == inOpponentTarpits)
        {
            return true;
        }
        PlayerState tarpitsOwner = Controller;
        if (inOpponentTarpits)
        {
            tarpitsOwner = opponent!;
        }
        CardInstance? removedCard = tarpitsOwner.Tarpits.SearchAndRemove(card => card == _selectedCard);
        if (removedCard == null)
        {
            return true;
        }
        if (!removedCard.SendToExile())
        {
            tarpitsOwner.Tarpits.Push(removedCard);
            return false;
        }
        if (!tarpitsOwner.Exile.Push(removedCard))
        {
            removedCard.SendToTarpits();
            tarpitsOwner.Tarpits.Push(removedCard);
            return false;
        }
        if (!Source.ModifyCurrentHealth(2, allowExceedingMax: false))
        {
            return false;
        }
        return Source.AddTemporaryStatModifier(TemporaryStat.Attack, 1, _activatedOnTurn, TemporaryStatModifierDuration.EndOfTurn, _activatedOnTurn);
    }
}
