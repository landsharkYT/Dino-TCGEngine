public sealed class IntimidateEntryEffect : PendingEffect, ITargetedPendingEffect
{
    private readonly CardInstance _source;
    private readonly CardInstance _target;
    private readonly long _sourcePlayGeneration;
    private readonly long _targetPlayGeneration;
    private readonly BiomeType _entryBiome;
    private readonly int _entrySize;
    private readonly bool _hadKeenEyes;
    private readonly int _entryTurn;

    public CardInstance Target => _target;

    public IntimidateEntryEffect(CardInstance source, PlayerState controller, CardInstance target, int entryTurn) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(target);

        _source = source;
        _target = target;
        _sourcePlayGeneration = source.GetPlayGeneration();
        _targetPlayGeneration = target.GetPlayGeneration();
        _entryBiome = source.GetCurrentBiome();
        _entrySize = source.GetCurrentSize();
        _hadKeenEyes = source.HasKeyword(Keywords.KeenEyes.Name);
        _entryTurn = entryTurn;
    }
    public override string GetDisplaySummary()
    {
        return "Intimidate: the chosen smaller enemy dinosaur cannot block through your next turn.";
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
        int sourceSize = _entrySize;
        bool hasKeenEyes = _hadKeenEyes;
        if (game.Board.IsCardInPlay(_source) && _source.GetPlayGeneration() == _sourcePlayGeneration)
        {
            sourceBiome = _source.GetCurrentBiome();
            sourceSize = _source.GetCurrentSize();
            hasKeenEyes = _source.HasKeyword(Keywords.KeenEyes.Name);
        }
        else if (_source.TryGetLastInPlayCharacteristics(_sourcePlayGeneration, out BiomeType lastBiome, out int lastSize, out bool lastHadKeenEyes))
        {
            sourceBiome = lastBiome;
            sourceSize = lastSize;
            hasKeenEyes = lastHadKeenEyes;
        }

        if (_target.GetCurrentBiome() != sourceBiome ||
            _target.GetCurrentSize() >= sourceSize ||
            (_target.IsCamoActive() && !hasKeenEyes))
        {
            return true;
        }

        DinosaurCombatRules combatRules = new DinosaurCombatRules(game.Board);
        if (combatRules.IgnoresIntimidate(_target))
        {
            return true;
        }

        return _target.ExtendCannotBlockUntilTurn(_entryTurn + 1);
    }
}
