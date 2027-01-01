public sealed class HaidomyrmexMigrationEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _migratingDinosaur;

    public CardInstance Target => _migratingDinosaur;
    bool ITargetedPendingEffect.HasDeclaredTarget => false;
    public HaidomyrmexMigrationEffect(CardInstance adaptation, CardInstance migratingDinosaur, PlayerState adaptationOwner) : base(adaptation, adaptationOwner)
    {
        ArgumentNullException.ThrowIfNull(migratingDinosaur);
        _migratingDinosaur = migratingDinosaur;
    }
    public override string GetDisplaySummary()
    {
        return "Haidomyrmex: the dinosaur that migrated into its host's biome loses 1 HP.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (!game.Board.IsCardInPlay(_migratingDinosaur))
        {
            return true;
        }

        if (!_migratingDinosaur.ModifyCurrentHealthWithoutDeathResolution(-1, false))
        {
            return false;
        }

        if (_migratingDinosaur.GetCurrentHealth() <= 0)
        {
            return game.Board.ResolveLethalCard(_migratingDinosaur);
        }

        return true;
    }
}
