public sealed class ArchelonActivatedEffect : PendingEffect
{
    private readonly int _activatedOnTurn;

    public ArchelonActivatedEffect(CardInstance source, PlayerState controller, int activatedOnTurn) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        _activatedOnTurn = activatedOnTurn;
    }
    public override string GetDisplaySummary()
    {
        return "Archelon gains +2 DEF until its controller's next turn.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (Source == null || !game.Board.IsCardInPlay(Source))
        {
            return true;
        }
        return Source.AddTemporaryStatModifier(TemporaryStat.Defense, 2, _activatedOnTurn, TemporaryStatModifierDuration.StartOfTurn, _activatedOnTurn + 2);
    }
}
