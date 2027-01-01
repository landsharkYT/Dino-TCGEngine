internal sealed record TailAutotomyOpportunity(CardInstance Host, PlayerState Controller, IReadOnlyList<CardInstance> Adaptations, long IncomingDamage);

public static class AdaptationCombatEffects
{
    public static List<PendingEffect> CreateAttackDeclarationEffects(BoardState board, CombatState combatState, IReadOnlyList<CardInstance> attackers, int currentTurn)
    {
        List<PendingEffect> effects = new List<PendingEffect>();

        foreach (CardInstance attacker in attackers)
        {
            if (!board.IsCardInPlay(attacker) || !attacker.HasTrait(Traits.Herbivore))
            {
                continue;
            }

            int herdChargeCount = AdaptationPassiveEffects.CountAttachedAbilityKey(attacker, "herd-charge-effect");
            if (herdChargeCount == 0)
            {
                continue;
            }

            PlayerState? controller = board.GetController(attacker);
            if (controller == null || !HasAnotherAttackingHerbivore(board, attackers, attacker, controller))
            {
                continue;
            }

            for (int index = 0; index < herdChargeCount; index++)
            {
                effects.Add(new HerdChargeAttackEffect(attacker, controller, combatState, currentTurn));
            }
        }

        return effects;
    }
    public static IReadOnlyList<CardInstance> CaptureBroodRaiders(CardInstance attacker, CardInstance blocker)
    {
        List<CardInstance> adaptations = new List<CardInstance>();
        if (blocker.GetCurrentSize() != 1)
        {
            return adaptations;
        }

        foreach (CardInstance adaptation in attacker.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation || adaptation.GetCurrentZoneName() != CardZones.Attached)
            {
                continue;
            }

            if (adaptation.GetCurrentAbilityKeys().Contains("brood-raider-effect", StringComparer.OrdinalIgnoreCase))
            {
                adaptations.Add(adaptation);
            }
        }

        return adaptations;
    }
    public static List<CardInstance> GetTailAutotomies(BoardState board, CardInstance host)
    {
        List<CardInstance> eligible = new List<CardInstance>();

        if (!board.IsCardInPlay(host))
        {
            return eligible;
        }

        foreach (CardInstance adaptation in host.GetAttachedCards())
        {
            if (adaptation.GetCardType() != CardType.Adaptation ||
                adaptation.GetCurrentZoneName() != CardZones.Attached ||
                board.GetController(adaptation) == null)
            {
                continue;
            }

            if (adaptation.GetCurrentAbilityKeys().Contains("tail-autotomy-effect", StringComparer.OrdinalIgnoreCase))
            {
                eligible.Add(adaptation);
            }
        }

        return eligible;
    }
    internal static List<TailAutotomyOpportunity> FindTailAutotomyOpportunities(BoardState board, IReadOnlyList<PreparedCombatHit> preparedHits)
    {
        Dictionary<CardInstance, long> incomingDamage = new();

        foreach (PreparedCombatHit hit in preparedHits)
        {
            if (hit.Damage <= 0 ||
                hit.Target.GetCardType() != CardType.Dino ||
                !board.IsCardInPlay(hit.Target))
            {
                continue;
            }

            incomingDamage.TryGetValue(hit.Target, out long previousDamage);
            incomingDamage[hit.Target] = previousDamage + hit.Damage;
        }

        List<TailAutotomyOpportunity> opportunities = new();

        foreach (KeyValuePair<CardInstance, long> entry in incomingDamage)
        {
            CardInstance host = entry.Key;
            if (host.GetCurrentHealth() <= 0 || entry.Value < host.GetCurrentHealth())
            {
                continue;
            }

            Dictionary<PlayerState, List<CardInstance>> adaptationsByController = new();

            foreach (CardInstance adaptation in GetTailAutotomies(board, host))
            {
                PlayerState? controller = board.GetController(adaptation);
                if (controller == null)
                {
                    continue;
                }

                if (!adaptationsByController.TryGetValue(controller, out List<CardInstance>? controlledAdaptations))
                {
                    controlledAdaptations = new List<CardInstance>();
                    adaptationsByController.Add(controller, controlledAdaptations);
                }

                controlledAdaptations.Add(adaptation);
            }

            foreach (KeyValuePair<PlayerState, List<CardInstance>> controlled in adaptationsByController)
            {
                opportunities.Add(new TailAutotomyOpportunity(host, controlled.Key, controlled.Value, entry.Value));
            }
        }

        return opportunities;
    }
    public static List<PendingEffect> CreateBroodRaiderEffects(BoardState board, CombatState combatState, CardInstance attacker, PlayerState defender, IReadOnlyList<CardInstance> capturedAdaptations)
    {
        List<PendingEffect> effects = new List<PendingEffect>();
        PlayerState? attackerController = board.GetController(attacker);
        if (attackerController == null)
        {
            return effects;
        }

        foreach (CardInstance adaptation in capturedAdaptations)
        {
            if (combatState.TriggeredBlockAbilities.Add((adaptation, "brood-raider-effect")))
            {
                effects.Add(new BroodRaiderBlockEffect(adaptation, attackerController, defender));
            }
        }

        return effects;
    }
    public static List<PendingEffect> CreateAlarmCallEffects(BoardState board, CombatState combatState, int currentTurn)
    {
        List<PendingEffect> effects = new List<PendingEffect>();

        foreach (List<CardInstance> assignedBlockers in combatState.Blockers.Values)
        {
            foreach (CardInstance host in assignedBlockers)
            {
                if (!board.IsCardInPlay(host) || combatState.IsRemovedFromCombat(host))
                {
                    continue;
                }

                PlayerState? controller = board.GetController(host);
                if (controller == null || AlarmCallBlockEffect.GetEligibleTargets(board, combatState, host, controller).Count == 0)
                {
                    continue;
                }

                foreach (CardInstance adaptation in host.GetAttachedCards())
                {
                    if (adaptation.GetCardType() != CardType.Adaptation ||
                        adaptation.GetCurrentZoneName() != CardZones.Attached ||
                        !adaptation.GetCurrentAbilityKeys().Contains("alarm-call-effect", StringComparer.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    effects.Add(new AlarmCallBlockEffect(adaptation, host, controller, combatState, currentTurn));
                }
            }
        }

        return effects;
    }
    public static List<PendingEffect> CreatePseudopulexTransferEffects(BoardState board, CombatState combatState)
    {
        List<PendingEffect> effects = new List<PendingEffect>();

        foreach (CardInstance attacker in combatState.Attackers)
        {
            if (!board.IsCardInPlay(attacker) ||
                combatState.IsRemovedFromCombat(attacker) ||
                !combatState.Blockers.TryGetValue(attacker, out List<CardInstance>? blockers))
            {
                continue;
            }

            CardInstance? destination = blockers.FirstOrDefault(blocker => board.IsCardInPlay(blocker) &&
                !combatState.IsRemovedFromCombat(blocker) && !blocker.HasKeyword(Keywords.ThickHide.Name));
            PlayerState? attackerController = board.GetController(attacker);
            if (destination == null || attackerController == null)
            {
                continue;
            }

            foreach (CardInstance adaptation in attacker.GetAttachedCards())
            {
                if (adaptation.GetCardType() != CardType.Adaptation ||
                    adaptation.GetCurrentZoneName() != CardZones.Attached ||
                    !adaptation.GetCurrentAbilityKeys().Contains("pseudopulex-effect", StringComparer.OrdinalIgnoreCase) ||
                    board.GetController(adaptation) != attackerController)
                {
                    continue;
                }

                effects.Add(new PseudopulexBlockTransferEffect(adaptation, attacker, destination, attackerController));
            }
        }

        return effects;
    }
    public static List<(CardInstance Adaptation, CardInstance Host, PlayerState Controller)> FindEscapeReflexTriggers(BoardState board, CombatState combatState)
    {
        List<(CardInstance Adaptation, CardInstance Host, PlayerState Controller)> triggers = new();

        foreach (List<CardInstance> assignedBlockers in combatState.Blockers.Values)
        {
            foreach (CardInstance host in assignedBlockers)
            {
                if (!board.IsCardInPlay(host) || !host.IsInPlay())
                {
                    continue;
                }

                foreach (CardInstance adaptation in host.GetAttachedCards())
                {
                    if (adaptation.GetCardType() != CardType.Adaptation ||
                        adaptation.GetCurrentZoneName() != CardZones.Attached ||
                        !adaptation.GetCurrentAbilityKeys().Contains("escape-reflex-effect", StringComparer.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    PlayerState? controller = board.GetController(adaptation);
                    if (controller != null)
                    {
                        triggers.Add((adaptation, host, controller));
                    }
                }
            }
        }

        return triggers;
    }
    private static bool HasAnotherAttackingHerbivore(BoardState board, IReadOnlyList<CardInstance> attackers, CardInstance host, PlayerState controller)
    {
        foreach (CardInstance other in attackers)
        {
            if (other == host || !board.IsCardInPlay(other))
            {
                continue;
            }

            if (board.GetController(other) == controller && other.HasTrait(Traits.Herbivore) && other.GetCurrentBiome() == host.GetCurrentBiome())
            {
                return true;
            }
        }

        return false;
    }
}

public sealed class HerdChargeAttackEffect : PendingEffect
{
    private readonly CardInstance _host;
    private readonly CombatState _combatState;
    private readonly int _currentTurn;

    public HerdChargeAttackEffect(CardInstance host, PlayerState controller, CombatState combatState, int currentTurn) : base(host, controller)
    {
        _host = host;
        _combatState = combatState;
        _currentTurn = currentTurn;
    }
    public override string GetDisplaySummary()
    {
        return "Attacking dinosaur gains Stampede until end of combat.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!game.Board.IsCardInPlay(_host) || !_combatState.Attackers.Contains(_host) || _combatState.IsRemovedFromCombat(_host))
        {
            return true;
        }

        return _host.AddTemporaryKeywordModifier(new KeywordType(Keywords.Stampede.Name, 1), _currentTurn, TemporaryStatModifierDuration.EndOfCombatPhase, null);
    }
}

public sealed class BroodRaiderBlockEffect : PendingEffect
{
    private readonly PlayerState _defender;

    public BroodRaiderBlockEffect(CardInstance adaptation, PlayerState controller, PlayerState defender) : base(adaptation, controller)
    {
        _defender = defender;
    }
    public override string GetDisplaySummary()
    {
        return "Brood Raider deals 1 damage to the defending player.";
    }
    public override bool Resolve(GameInstance game)
    {
        return _defender.TakeDamage(1);
    }
}

public sealed class AlarmCallBlockEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _host;
    private readonly CombatState _combatState;
    private readonly int _currentTurn;
    private CardInstance? _chosenBlocker;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }

    public AlarmCallBlockEffect(CardInstance adaptation, CardInstance host, PlayerState controller, CombatState combatState, int currentTurn) : base(adaptation, controller)
    {
        _host = host;
        _combatState = combatState;
        _currentTurn = currentTurn;
    }
    public override string GetDisplaySummary()
    {
        return "Alarm Call may give another friendly blocker +2 ATK for this combat.";
    }
    public static List<CardInstance> GetEligibleTargets(BoardState board, CombatState combatState, CardInstance host, PlayerState controller)
    {
        List<CardInstance> eligible = new List<CardInstance>();
        if (!board.IsCardInPlay(host) || combatState.IsRemovedFromCombat(host))
        {
            return eligible;
        }

        foreach (List<CardInstance> assignedBlockers in combatState.Blockers.Values)
        {
            foreach (CardInstance candidate in assignedBlockers)
            {
                if (candidate == host || eligible.Contains(candidate) || !board.IsCardInPlay(candidate) || combatState.IsRemovedFromCombat(candidate))
                {
                    continue;
                }

                if (board.GetController(candidate) != controller || candidate.GetCurrentBiome() != host.GetCurrentBiome())
                {
                    continue;
                }

                eligible.Add(candidate);
            }
        }

        return eligible;
    }
    public override bool Resolve(GameInstance game)
    {
        List<CardInstance> eligible = GetEligibleTargets(game.Board, _combatState, _host, Controller);
        if (!_choiceSubmitted)
        {
            if (eligible.Count == 0)
            {
                return true;
            }

            PendingChoice = new PendingCardChoice("Choose another friendly blocker in the same biome for +2 ATK, or choose none.", Controller, eligible, eligible, allowsNoSelection: true);
            return false;
        }

        if (_chosenBlocker == null || !eligible.Contains(_chosenBlocker))
        {
            return true;
        }

        return _chosenBlocker.AddTemporaryStatModifier(TemporaryStat.Attack, 2, _currentTurn, TemporaryStatModifierDuration.EndOfCombatPhase, null);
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

        _chosenBlocker = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
}
