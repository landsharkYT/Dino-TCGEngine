public sealed class MaiasauraActivatedEffect : PendingEffect
{
    private readonly MaiasauraBenefit _benefit;
    private readonly BiomeType _declaredBiome;
    private readonly int _activatedOnTurn;

    public MaiasauraActivatedEffect(CardInstance source, PlayerState controller, MaiasauraBenefit benefit, int activatedOnTurn) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        _benefit = benefit;
        _declaredBiome = source.GetCurrentBiome();
        _activatedOnTurn = activatedOnTurn;
    }
    public override string GetDisplaySummary()
    {
        return $"Grant nearby friendly Herbivores {_benefit}.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (Source == null || !game.Board.IsCardInPlay(Source))
        {
            return true;
        }
        int expirationTurn = _activatedOnTurn + 2;
        foreach (CardInstance recipient in game.Board.GetCardsControlledBy(Controller))
        {
            if (recipient == Source || !game.Board.IsCardInPlay(recipient) || recipient.GetCardType() != CardType.Dino || !recipient.HasTrait(Traits.Herbivore))
            {
                continue;
            }
            BiomeType recipientBiome = recipient.GetCurrentBiome();
            if (recipientBiome != _declaredBiome && !Biome.AreAdjacent(recipientBiome, _declaredBiome))
            {
                continue;
            }
            bool applied;
            if (_benefit == MaiasauraBenefit.KeenEyes)
            {
                applied = recipient.AddTemporaryKeywordModifier(Keywords.KeenEyes, _activatedOnTurn, TemporaryStatModifierDuration.StartOfTurn, expirationTurn);
            }
            else
            {
                applied = recipient.AddTemporaryStatModifier(TemporaryStat.Defense, 1, _activatedOnTurn, TemporaryStatModifierDuration.StartOfTurn, expirationTurn);
            }
            if (!applied)
            {
                return false;
            }
        }
        return true;
    }
}
