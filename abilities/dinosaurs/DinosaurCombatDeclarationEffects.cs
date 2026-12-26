public enum DinosaurCombatDeclarationEffectKind
{
    ApatosaurusAttack,
    AmargasaurusBlock,
    KentrosaurusBlock,
    SpikedBlock,
    TylosaurusBlocked,
    DeinosuchusBlocked,
    FasolasuchusBlocked
}

public sealed class DinosaurCombatDeclarationEffect : PendingEffect
{
    private readonly DinosaurCombatDeclarationEffectKind _kind;
    private readonly CardInstance _source;
    private readonly CardInstance? _target;
    private readonly BiomeType _triggerBiome;
    private readonly CombatState? _combatState;
    private readonly int _currentTurn;
    private readonly int _damage;

    public DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind kind, CardInstance source, CardInstance? target, PlayerState controller, BiomeType triggerBiome, CombatState? combatState, int currentTurn, int damage)
        : base(source, controller)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(controller);

        _kind = kind;
        _source = source;
        _target = target;
        _triggerBiome = triggerBiome;
        _combatState = combatState;
        _currentTurn = currentTurn;
        _damage = damage;
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (_kind == DinosaurCombatDeclarationEffectKind.ApatosaurusAttack)
        {
            return ResolveApatosaurusAttack(game);
        }

        if (_kind == DinosaurCombatDeclarationEffectKind.AmargasaurusBlock)
        {
            return ResolveDamageToTarget(game, 2);
        }

        if (_kind == DinosaurCombatDeclarationEffectKind.KentrosaurusBlock)
        {
            return ResolveKentrosaurusBlock(game);
        }

        if (_kind == DinosaurCombatDeclarationEffectKind.SpikedBlock)
        {
            return ResolveDamageToTarget(game, _damage);
        }

        if (_kind == DinosaurCombatDeclarationEffectKind.TylosaurusBlocked)
        {
            return ResolveTylosaurusBlocked(game);
        }

        if (_kind == DinosaurCombatDeclarationEffectKind.DeinosuchusBlocked || _kind == DinosaurCombatDeclarationEffectKind.FasolasuchusBlocked)
        {
            return ResolveAttackModifier(game, _damage);
        }

        return false;
    }
    private bool ResolveApatosaurusAttack(GameInstance game)
    {
        List<CardInstance> dinosaurs = game.Board.GetCardsInBiome(_triggerBiome);

        foreach (CardInstance target in dinosaurs)
        {
            if (target == _source)
            {
                continue;
            }

            if (target.GetCardType() != CardType.Dino)
            {
                continue;
            }

            if (game.Board.GetController(target) == Controller)
            {
                continue;
            }

            if (!DealHealthDamage(game, target, 1))
            {
                return false;
            }
        }

        return true;
    }
    private bool ResolveDamageToTarget(GameInstance game, int damage)
    {
        if (_target == null)
        {
            return true;
        }

        return DealHealthDamage(game, _target, damage);
    }
    private bool ResolveKentrosaurusBlock(GameInstance game)
    {
        if (_target == null || !game.Board.IsCardInPlay(_target))
        {
            return true;
        }

        if (_target.HasCounter(Counters.Bleed.Name))
        {
            return true;
        }

        return _target.AddCounter(Counters.Bleed.Name, 1);
    }
    private bool ResolveTylosaurusBlocked(GameInstance game)
    {
        if (_combatState == null)
        {
            return false;
        }

        if (!_combatState.Blockers.TryGetValue(_source, out List<CardInstance>? blockers))
        {
            return true;
        }

        foreach (CardInstance blocker in blockers)
        {
            if (!game.Board.IsCardInPlay(blocker))
            {
                continue;
            }

            bool modifierAdded = blocker.AddTemporaryStatModifier(TemporaryStat.Attack, -2, _currentTurn, TemporaryStatModifierDuration.EndOfTurn, _currentTurn);

            if (!modifierAdded)
            {
                return false;
            }
        }

        return true;
    }
    private bool ResolveAttackModifier(GameInstance game, int amount)
    {
        if (!game.Board.IsCardInPlay(_source))
        {
            return true;
        }

        return _source.AddTemporaryStatModifier(TemporaryStat.Attack, amount, _currentTurn, TemporaryStatModifierDuration.EndOfTurn, _currentTurn);
    }
    private bool DealHealthDamage(GameInstance game, CardInstance target, int damage)
    {
        if (!game.Board.IsCardInPlay(target))
        {
            return true;
        }

        if (!target.ModifyCurrentHealthWithoutDeathResolution(-damage, false))
        {
            return false;
        }

        if (target.GetCurrentHealth() > 0)
        {
            return true;
        }

        return game.Board.ResolveLethalCard(target);
    }
}

public sealed class DinosaurCombatDeclarationAbilityResolver
{
    private const string ApatosaurusAbilityKey = "apatosaurus-effect";
    private const string AmargasaurusAbilityKey = "amargasaurus-effect";
    private const string KentrosaurusAbilityKey = "kentrosaurus-effect";
    private const string SauropeltaAbilityKey = "sauropelta-effect";
    private const string TylosaurusAbilityKey = "tylosaurus-effect";
    private const string DeinosuchusAbilityKey = "deinosuchus-effect";
    private const string FasolasuchusAbilityKey = "fasolasuchus-effect";

    private readonly BoardState _board;

    public DinosaurCombatDeclarationAbilityResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public List<PendingEffect> CreateAttackDeclarationEffects(IReadOnlyList<CardInstance> attackers)
    {
        List<PendingEffect> effects = new List<PendingEffect>();

        foreach (CardInstance attacker in attackers)
        {
            if (!_board.IsCardInPlay(attacker))
            {
                continue;
            }

            if (!HasAbilityKey(attacker, ApatosaurusAbilityKey))
            {
                continue;
            }

            PlayerState? controller = _board.GetController(attacker);
            if (controller == null)
            {
                continue;
            }

            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.ApatosaurusAttack, attacker, null, controller, attacker.GetCurrentBiome(), null, 0, 1));
        }

        return effects;
    }
    public List<PendingEffect> CreateBlockDeclarationEffects(CardInstance attacker, CardInstance blocker, bool isFirstBlocker, CombatState combatState, int currentTurn)
    {
        List<PendingEffect> effects = new List<PendingEffect>();

        PlayerState? blockerController = _board.GetController(blocker);
        PlayerState? attackerController = _board.GetController(attacker);

        if (blockerController != null && HasAbilityKey(blocker, AmargasaurusAbilityKey) && attacker.HasTrait(Traits.Flying))
        {
            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.AmargasaurusBlock, blocker, attacker, blockerController, blocker.GetCurrentBiome(), null, currentTurn, 2));
        }

        if (blockerController != null && HasAbilityKey(blocker, KentrosaurusAbilityKey))
        {
            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.KentrosaurusBlock, blocker, attacker, blockerController, blocker.GetCurrentBiome(), null, currentTurn, 0));
        }

        if (blockerController != null && blocker.HasKeyword(Keywords.Spiked.Name))
        {
            int spikedDamage = 2;

            if (HasAbilityKey(blocker, SauropeltaAbilityKey) && attacker.GetCurrentSize() <= 3)
            {
                spikedDamage += 1;
            }

            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.SpikedBlock, blocker, attacker, blockerController, blocker.GetCurrentBiome(), null, currentTurn, spikedDamage));
        }

        if (attackerController != null &&
            HasAbilityKey(attacker, DeinosuchusAbilityKey) &&
            !blocker.HasTrait(Traits.Aquatic) &&
            blocker.GetCurrentSize() >= 6 &&
            combatState.TriggeredBlockAbilities.Add((attacker, DeinosuchusAbilityKey)))
        {
            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.DeinosuchusBlocked, attacker, null, attackerController, attacker.GetCurrentBiome(), combatState, currentTurn, 2));
        }

        if (attackerController != null &&
            HasAbilityKey(attacker, FasolasuchusAbilityKey) &&
            blocker.HasTrait(Traits.Herbivore) &&
            combatState.TriggeredBlockAbilities.Add((attacker, FasolasuchusAbilityKey)))
        {
            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.FasolasuchusBlocked, attacker, null, attackerController, attacker.GetCurrentBiome(), combatState, currentTurn, 2));
        }

        if (isFirstBlocker && attackerController != null && HasAbilityKey(attacker, TylosaurusAbilityKey))
        {
            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.TylosaurusBlocked, attacker, null, attackerController, attacker.GetCurrentBiome(), combatState, currentTurn, 0));
        }

        return effects;
    }
    private bool HasAbilityKey(CardInstance dinosaur, string abilityKey)
    {
        foreach (string currentAbilityKey in dinosaur.GetCurrentAbilityKeys())
        {
            if (string.Equals(currentAbilityKey, abilityKey, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
