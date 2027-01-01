public sealed class SwallowWholeEntryEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _source;
    private readonly CardInstance _target;
    private readonly long _sourcePlayGeneration;
    private readonly long _targetPlayGeneration;
    private readonly BiomeType _entryBiome;
    private readonly bool _hadKeenEyes;

    public CardInstance Target => _target;

    public SwallowWholeEntryEffect(CardInstance source, PlayerState controller, CardInstance target) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(target);

        _source = source;
        _target = target;
        _sourcePlayGeneration = source.GetPlayGeneration();
        _targetPlayGeneration = target.GetPlayGeneration();
        _entryBiome = source.GetCurrentBiome();
        _hadKeenEyes = source.HasKeyword(Keywords.KeenEyes.Name);
    }
    public override string GetDisplaySummary()
    {
        return "Swallow Whole: send the chosen Size 2 or smaller enemy dinosaur to the Tarpits.";
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (_target.GetPlayGeneration() != _targetPlayGeneration)
        {
            return true;
        }

        if (!game.Board.IsCardInPlay(_target) || _target.GetCardType() != CardType.Dino)
        {
            return true;
        }

        PlayerState? targetController = game.Board.GetController(_target);
        if (targetController == null || targetController == Controller)
        {
            return true;
        }

        BiomeType sourceBiome = _entryBiome;
        bool hasKeenEyes = _hadKeenEyes;
        if (game.Board.IsCardInPlay(_source) && _source.GetPlayGeneration() == _sourcePlayGeneration)
        {
            sourceBiome = _source.GetCurrentBiome();
            hasKeenEyes = _source.HasKeyword(Keywords.KeenEyes.Name);
        }
        else if (_source.TryGetLastInPlayCharacteristics(_sourcePlayGeneration, out BiomeType lastBiome, out _, out bool lastHadKeenEyes))
        {
            sourceBiome = lastBiome;
            hasKeenEyes = lastHadKeenEyes;
        }

        if (_target.GetCurrentBiome() != sourceBiome ||
            _target.GetCurrentSize() > 2 ||
            game.Board.CannotBeSwallowedWhole(_target) ||
            (_target.IsCamoActive() && !hasKeenEyes))
        {
            return true;
        }

        return game.Board.SendCardToTarpits(_target);
    }
}
