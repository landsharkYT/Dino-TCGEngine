public sealed class EntryTargetDeclarationEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _source;
    private readonly BiomeType _entryBiome;
    private readonly long _sourcePlayGeneration;
    private readonly int _entrySize;
    private readonly bool _entryHadKeenEyes;
    private readonly List<string> _abilities = new();

    private int _nextAbilityIndex;
    private CardInstance? _swallowTarget;
    private CardInstance? _intimidateTarget;

    public PendingCardChoice? PendingChoice { get; private set; }
    public bool HasPendingChoice => PendingChoice != null;
    public EntryTargetDeclarationEffect(GameInstance game, CardInstance source, PlayerState controller, BiomeType entryBiome) : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);

        _source = source;
        _entryBiome = entryBiome;
        _sourcePlayGeneration = source.GetPlayGeneration();
        _entrySize = source.GetCurrentSize();
        _entryHadKeenEyes = source.HasKeyword(Keywords.KeenEyes.Name);

        if (source.HasKeyword(Keywords.SwallowWhole.Name))
        {
            _abilities.Add(Keywords.SwallowWhole.Name);
        }
        if (source.HasKeyword(Keywords.Intimidate.Name))
        {
            _abilities.Add(Keywords.Intimidate.Name);
        }

        PrepareNextChoice(game);
    }
    public static bool AppliesTo(CardInstance card)
    {
        return card != null && (card.HasKeyword(Keywords.SwallowWhole.Name) || card.HasKeyword(Keywords.Intimidate.Name));
    }
    public override string GetDisplaySummary()
    {
        return "Choose targets for this dinosaur's optional entry abilities.";
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null)
        {
            return false;
        }
        if (selectedCard != null && !PendingChoice.SelectableCards.Contains(selectedCard))
        {
            return false;
        }

        string ability = _abilities[_nextAbilityIndex];
        if (ability == Keywords.SwallowWhole.Name)
        {
            _swallowTarget = selectedCard;
        }
        else if (ability == Keywords.Intimidate.Name)
        {
            _intimidateTarget = selectedCard;
        }

        _nextAbilityIndex++;
        PendingChoice = null;
        return true;
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (PendingChoice != null)
        {
            return false;
        }

        PrepareNextChoice(game);
        if (PendingChoice != null)
        {
            return false;
        }

        List<PendingEffect> effects = new();

        if (_swallowTarget != null && GetEligibleTargets(game, Keywords.SwallowWhole.Name).Contains(_swallowTarget))
        {
            effects.Add(new SwallowWholeEntryEffect(_source, Controller, _swallowTarget));
        }

        if (_intimidateTarget != null && GetEligibleTargets(game, Keywords.Intimidate.Name).Contains(_intimidateTarget))
        {
            effects.Add(new IntimidateEntryEffect(_source, Controller, _intimidateTarget, game.GetTurnCount));
        }

        if (effects.Count > 0 && !game.AddTriggeredEffects(effects))
        {
            return false;
        }

        game.TriggeredAbilities.QueuePurussaurusEntryTriggers(_source, Controller, _entryBiome);

        return true;
    }
    private void PrepareNextChoice(GameInstance game)
    {
        while (_nextAbilityIndex < _abilities.Count)
        {
            string ability = _abilities[_nextAbilityIndex];
            List<CardInstance> targets = GetEligibleTargets(game, ability);

            if (targets.Count == 0)
            {
                _nextAbilityIndex++;
                continue;
            }

            string prompt = "Choose a target for Swallow Whole, or choose none.";
            if (ability == Keywords.Intimidate.Name)
            {
                prompt = "Choose a target for Intimidate, or choose none.";
            }

            PendingChoice = new PendingCardChoice(prompt, Controller, targets, targets, allowsNoSelection: true);
            return;
        }
    }
    private List<CardInstance> GetEligibleTargets(GameInstance game, string ability)
    {
        BiomeType sourceBiome = _entryBiome;
        int sourceSize = _entrySize;
        bool hasKeenEyes = _entryHadKeenEyes;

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

        List<CardInstance> targets = new();
        foreach (CardInstance candidate in game.Board.GetCardsInBiome(sourceBiome))
        {
            if (candidate == _source || candidate.GetCardType() != CardType.Dino || !game.Board.IsCardInPlay(candidate))
            {
                continue;
            }

            PlayerState? targetController = game.Board.GetController(candidate);
            if (targetController == null || targetController == Controller || (candidate.IsCamoActive() && !hasKeenEyes))
            {
                continue;
            }

            if (ability == Keywords.SwallowWhole.Name)
            {
                if (candidate.GetCurrentSize() > 2 || game.Board.CannotBeSwallowedWhole(candidate))
                {
                    continue;
                }
            }
            else if (ability == Keywords.Intimidate.Name)
            {
                if (candidate.GetCurrentSize() >= sourceSize)
                {
                    continue;
                }
            }

            targets.Add(candidate);
        }

        return targets;
    }
}
