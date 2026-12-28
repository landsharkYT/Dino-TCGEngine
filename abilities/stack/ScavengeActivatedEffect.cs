public sealed class ScavengeActivatedEffect : PendingEffect
{
    public ScavengeActivatedEffect(CardInstance source, PlayerState controller) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
    }
    public override string GetDisplaySummary()
    {
        return "Restore the Scavenge dinosaur to maximum HP.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (Source == null || !game.Board.IsCardInPlay(Source))
        {
            return true;
        }
        int healthToRestore = Source.GetMaxHealth() - Source.GetCurrentHealth();
        if (healthToRestore <= 0)
        {
            return true;
        }
        return Source.ModifyCurrentHealth(healthToRestore, allowExceedingMax: false);
    }
}
