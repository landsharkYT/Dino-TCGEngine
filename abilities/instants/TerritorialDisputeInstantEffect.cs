public sealed class TerritorialDisputeInstantEffect : InstantEffect
{
    public CardInstance FirstDinosaur { get; }
    public CardInstance SecondDinosaur { get; }
    public TerritorialDisputeInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance firstDinosaur, CardInstance secondDinosaur) : base(instantCard, controller)
    {
        ArgumentNullException.ThrowIfNull(firstDinosaur);
        ArgumentNullException.ThrowIfNull(secondDinosaur);
        FirstDinosaur = firstDinosaur;
        SecondDinosaur = secondDinosaur;
    }

    public override bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!base.CanPlay(game))
        {
            return false;
        }
        return AreTargetsLegal(game);
    }

    protected override bool ResolveInstant(GameInstance game)
    {
        // The targets may have changed zones or biomes while the Instant was pending.
        if (!AreTargetsLegal(game))
        {
            return true;
        }
        // Calculate both damage amounts before changing either dinosaur's HP.
        int damageToFirst = Math.Max(0, game.Board.GetEffectiveAttack(SecondDinosaur) - game.Board.GetEffectiveDefense(FirstDinosaur));
        int damageToSecond = Math.Max(0, game.Board.GetEffectiveAttack(FirstDinosaur) - game.Board.GetEffectiveDefense(SecondDinosaur));

        // Apply both HP changes before resolving either dinosaur's lethal state.
        if (damageToFirst > 0 && !FirstDinosaur.ModifyCurrentHealthWithoutDeathResolution(-damageToFirst, false))
        {
            return false;
        }
        if (damageToSecond > 0 && !SecondDinosaur.ModifyCurrentHealthWithoutDeathResolution(-damageToSecond, false))
        {
            return false;
        }
        if (FirstDinosaur.GetCurrentHealth() <= 0 && !game.Board.ResolveLethalCard(FirstDinosaur))
        {
            return false;
        }
        if (SecondDinosaur.GetCurrentHealth() <= 0 && !game.Board.ResolveLethalCard(SecondDinosaur))
        {
            return false;
        }
        return true;
    }

    private bool AreTargetsLegal(GameInstance game)
    {
        if (FirstDinosaur == SecondDinosaur)
        {
            return false;
        }
        if (!IsLegalTarget(game, FirstDinosaur))
        {
            return false;
        }
        if (!IsLegalTarget(game, SecondDinosaur))
        {
            return false;
        }
        return FirstDinosaur.GetCurrentBiome() == SecondDinosaur.GetCurrentBiome();
    }

    private bool IsLegalTarget(GameInstance game, CardInstance dinosaur)
    {
        if (dinosaur.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!game.Board.IsCardInPlay(dinosaur) || !dinosaur.IsInPlay())
        {
            return false;
        }
        if (dinosaur.GetCurrentHealth() <= 0)
        {
            return false;
        }
        PlayerState? owner = game.Board.GetController(dinosaur);
        if (owner == null)
        {
            return false;
        }
        if (owner != Controller && dinosaur.IsCamoActive())
        {
            return false;
        }
        return true;
    }
}