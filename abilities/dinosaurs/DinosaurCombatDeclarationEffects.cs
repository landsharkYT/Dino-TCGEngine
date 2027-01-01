public enum DinosaurCombatDeclarationEffectKind
{
    ApatosaurusAttack,
    AmargasaurusBlock,
    KentrosaurusBlock,
    SpikedBlock,
    TylosaurusBlocked,
    DeinosuchusBlocked,
    FasolasuchusBlocked,
    IchthyosaurusBlock,
    TenontosaurusBlock,
    TrilobiteBlock,
    StethacanthusBlock,
    EuoplocephalusBlock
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
    private readonly bool _payTrilobiteBiomass;

    public DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind kind, CardInstance source, CardInstance? target, PlayerState controller, BiomeType triggerBiome, CombatState? combatState, int currentTurn, int damage, bool payTrilobiteBiomass = false)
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
        _payTrilobiteBiomass = payTrilobiteBiomass;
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
        if (_kind == DinosaurCombatDeclarationEffectKind.IchthyosaurusBlock)
        {
            return ResolveTargetCombatStatModifier(game, TemporaryStat.Attack, _damage);
        }
        if (_kind == DinosaurCombatDeclarationEffectKind.StethacanthusBlock)
        {
            if (_target == null || !game.Board.IsCardInPlay(_target))
            {
                return true;
            }

            return _target.AddTemporaryStatModifier(TemporaryStat.Attack, -2, _currentTurn, TemporaryStatModifierDuration.EndOfTurn, _currentTurn);
        }
        if (_kind == DinosaurCombatDeclarationEffectKind.EuoplocephalusBlock)
        {
            if (_target == null || !game.Board.IsCardInPlay(_target))
            {
                return true;
            }

            int armorDamage = Math.Min(1, _target.GetCurrentDefense());
            return _target.ApplyArmorDamage(armorDamage);
        }
        if (_kind == DinosaurCombatDeclarationEffectKind.TenontosaurusBlock)
        {
            return ResolveTargetCombatStatModifier(game, TemporaryStat.Defense, _damage);
        }
        if (_kind == DinosaurCombatDeclarationEffectKind.TrilobiteBlock)
        {
            return ResolveTrilobiteBlock(game);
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
    private bool ResolveTargetCombatStatModifier(GameInstance game, TemporaryStat stat, int amount)
    {
        if (_target == null || !game.Board.IsCardInPlay(_target))
        {
            return true;
        }
        return _target.AddTemporaryStatModifier(stat, amount, _currentTurn, TemporaryStatModifierDuration.EndOfCombatPhase, null);
    }
    private bool ResolveTrilobiteBlock(GameInstance game)
    {
        if (!_payTrilobiteBiomass || !game.Board.IsCardInPlay(_source))
        {
            return true;
        }
        if (!Controller.SpendBiomass(1))
        {
            return true;
        }
        return _source.AddTemporaryStatModifier(TemporaryStat.Defense, 1, _currentTurn, TemporaryStatModifierDuration.EndOfCombatPhase, null);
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
    private const string IchthyosaurusAbilityKey = "ichthyosaurus-effect";
    private const string StethacanthusAbilityKey = "stethacanthus-effect";
    private const string EuoplocephalusAbilityKey = "euoplocephalus-effect";
    private const string TenontosaurusAbilityKey = "tenontosaurus-effect";
    private const string TrilobiteAbilityKey = "trilobite-effect";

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
    public List<PendingEffect> CreateBlockDeclarationEffects(CardInstance attacker, CardInstance blocker, bool isFirstBlocker, CombatState combatState, int currentTurn, IReadOnlyList<CardInstance>? tenontosaurusSources = null, bool payForTrilobite = false)
    {
        List<PendingEffect> effects = new List<PendingEffect>();

        PlayerState? blockerController = _board.GetController(blocker);
        PlayerState? attackerController = _board.GetController(attacker);

        if (blockerController != null && HasAbilityKey(blocker, EuoplocephalusAbilityKey))
        {
            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.EuoplocephalusBlock, blocker, attacker, blockerController, blocker.GetCurrentBiome(), null, currentTurn, 1));
        }

        if (blockerController != null && HasAbilityKey(blocker, IchthyosaurusAbilityKey) && blocker.GetCurrentBiome() == BiomeType.Wetlands && attacker.GetCurrentSize() > blocker.GetCurrentSize())
        {
            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.IchthyosaurusBlock, blocker, attacker, blockerController, blocker.GetCurrentBiome(), null, currentTurn, -1));
        }

        if (blockerController != null && HasAbilityKey(blocker, StethacanthusAbilityKey) && attacker.GetCurrentSize() >= 5)
        {
            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.StethacanthusBlock, blocker, attacker, blockerController, blocker.GetCurrentBiome(), null, currentTurn, -2));
        }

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

        if (blockerController != null && tenontosaurusSources != null)
        {
            foreach (CardInstance tenontosaurus in tenontosaurusSources)
            {
                effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.TenontosaurusBlock, tenontosaurus, blocker, blockerController, blocker.GetCurrentBiome(), null, currentTurn, 1));
            }
        }
        if (payForTrilobite && blockerController != null && HasAbilityKey(blocker, TrilobiteAbilityKey))
        {
            effects.Add(new DinosaurCombatDeclarationEffect(DinosaurCombatDeclarationEffectKind.TrilobiteBlock, blocker, null, blockerController, blocker.GetCurrentBiome(), null, currentTurn, 0, payTrilobiteBiomass: true));
        }

        return effects;
    }
    public bool CanUseTenontosaurusForBlock(CardInstance source, CardInstance blocker, PlayerState controller, int currentTurn)
    {
        if (source == null || blocker == null || controller == null || currentTurn < 0 || source == blocker)
        {
            return false;
        }
        if (!_board.IsCardInPlay(source) || !_board.IsCardInPlay(blocker) || source.GetCardType() != CardType.Dino || blocker.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!HasAbilityKey(source, TenontosaurusAbilityKey) || _board.GetController(source) != controller || _board.GetController(blocker) != controller)
        {
            return false;
        }
        if (source.GetCurrentBiome() != blocker.GetCurrentBiome() || !blocker.HasKeyword(Keywords.Herd.Name))
        {
            return false;
        }
        return source.CanUseTenontosaurusAbilityThisTurn(currentTurn);
    }
    public bool CanUseTrilobiteBlockChoice(CardInstance blocker, PlayerState controller)
    {
        if (blocker == null || controller == null || !_board.IsCardInPlay(blocker) || blocker.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!HasAbilityKey(blocker, TrilobiteAbilityKey) || _board.GetController(blocker) != controller)
        {
            return false;
        }
        return controller.GetCurrentBiomass() >= 1;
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
