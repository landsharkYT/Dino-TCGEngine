using System;
using System.Collections.Generic;
using System.Linq;

internal static class AgentObservationBuilder
{
    public static AgentObservation Build(GameInstance game, PlayerState viewer, PlayerState playerOne, PlayerState playerTwo, AgentDecisionKind decision)
    {
        AgentPlayerId viewerId = GetPlayerId(viewer, playerOne, playerTwo);
        PlayerState opponent = GetOpponent(viewer, playerOne, playerTwo);
        AgentPlayerId? activePlayerId = GetPlayerIdOrNull(game.GetActivePlayer(), playerOne, playerTwo);
        AgentPlayerId? priorityPlayerId = GetPlayerIdOrNull(game.GetPriorityPlayer(), playerOne, playerTwo);
        DinosaurPlayCostCalculator costCalculator = new DinosaurPlayCostCalculator(game.Board);
        AgentPlayerObservation you = BuildPlayer(game, viewer, viewerId, true, playerOne, playerTwo, costCalculator);
        AgentPlayerObservation opponentObservation = BuildPlayer(game, opponent, GetPlayerId(opponent, playerOne, playerTwo), false, playerOne, playerTwo, costCalculator);
        CardInstance? phenomenon = game.Board.CurrentPhenomenon;
        if (!game.Board.IsCurrentPhenomenon(phenomenon))
        {
            phenomenon = null;
        }
        return new AgentObservation
        {
            Viewer = viewerId,
            Decision = decision,
            GameStatus = game.GetCurrentGameStatus,
            TurnNumber = game.GetTurnCount,
            Phase = game.GetCurrentPhase,
            CombatStep = game.CombatState.Step,
            ActivePlayer = activePlayerId,
            PriorityPlayer = priorityPlayerId,
            ResponseWindowOpen = game.IsResponseWindowOpen(),
            CombatStartPending = game.IsCombatStartPending(),
            CurrentPhenomenonInstanceId = phenomenon?.GetInstanceID(),
            You = you,
            Opponent = opponentObservation,
            CardsInPlay = BuildCardsInPlay(game, phenomenon, playerOne, playerTwo, costCalculator),
            Combat = BuildCombatObservation(game.CombatState),
            PendingEffects = BuildPendingEffects(game.GetPendingEffectViews()),
            PublicCardReveals = game.GetPublicCardReveals(),
            PendingCardChoice = BuildPendingChoice(game, viewer),
            PendingBiomeChoice = BuildPendingBiomeChoice(game, viewer)
        };
    }
    private static AgentPlayerObservation BuildPlayer(GameInstance game, PlayerState player, AgentPlayerId playerId, bool isViewer, PlayerState playerOne, PlayerState playerTwo, DinosaurPlayCostCalculator costCalculator)
    {
        List<AgentCardObservation> handCards = new List<AgentCardObservation>();
        if (isViewer)
        {
            foreach (CardInstance card in player.Hand.GetCards())
            {
                handCards.Add(BuildCard(game, card, player, playerOne, playerTwo, costCalculator));
            }
        }
        List<AgentCardObservation> biomassCards = new List<AgentCardObservation>();
        foreach (CardInstance card in player.Biomass.GetCards())
        {
            if (!isViewer && !card.IsFaceUp())
            {
                continue;
            }
            biomassCards.Add(BuildCard(game, card, player, playerOne, playerTwo, costCalculator));
        }
        List<AgentCardObservation> tarpitsCards = new List<AgentCardObservation>();
        foreach (CardInstance card in player.Tarpits.GetCards())
        {
            tarpitsCards.Add(BuildCard(game, card, player, playerOne, playerTwo, costCalculator));
        }
        bool phenomenonBiomassBonusUsed = player.HasUsedPhenomenonBiomassBonusThisTurn();
        return new AgentPlayerObservation
        {
            Player = playerId,
            Health = player.GetHealth(),
            CurrentBiomass = player.GetCurrentBiomass(),
            PhenomenonBiomassBonusUsedThisTurn = phenomenonBiomassBonusUsed,
            PhenomenonBiomassBonusAvailableThisTurn = !phenomenonBiomassBonusUsed && game.Board.CanUsePhenomenonBiomassBonus(player),
            HandCount = player.Hand.Size(),
            DeckCount = player.Deck.Size(),
            BiomassCount = player.Biomass.Size(),
            TarpitsCount = player.Tarpits.Size(),
            ExileCount = player.Exile.Size(),
            HandCards = handCards.AsReadOnly(),
            BiomassCards = biomassCards.AsReadOnly(),
            TarpitsCards = tarpitsCards.AsReadOnly()
        };
    }
    private static IReadOnlyList<AgentCardObservation> BuildCardsInPlay(GameInstance game, CardInstance? phenomenon, PlayerState playerOne, PlayerState playerTwo, DinosaurPlayCostCalculator costCalculator)
    {
        List<AgentCardObservation> cards = new List<AgentCardObservation>();
        if (phenomenon != null)
        {
            cards.Add(BuildCard(game, phenomenon, game.Board.GetController(phenomenon), playerOne, playerTwo, costCalculator));
        }
        foreach (CardInstance card in game.Board.GetCardsInPlay())
        {
            PlayerState? controller = game.Board.GetController(card);
            cards.Add(BuildCard(game, card, controller, playerOne, playerTwo, costCalculator));
        }
        return cards.AsReadOnly();
    }
    private static AgentCardObservation BuildCard(GameInstance game, CardInstance card, PlayerState? controller, PlayerState playerOne, PlayerState playerTwo, DinosaurPlayCostCalculator costCalculator)
    {
        bool isDinosaur = card.GetCardType() == CardType.Dino;
        int currentTurn = game.GetTurnCount;
        int currentBiomassCost = card.GetCurrentBiomassCost();
        if (controller != null)
        {
            currentBiomassCost = costCalculator.GetEffectivePlayCost(controller, card);
        }
        int? currentHealth = null;
        int? maximumHealth = null;
        int? currentAttack = null;
        int? currentDefense = null;
        int? currentSize = null;
        int? armorDamage = null;
        int? unearthedPlayCost = null;
        int? tribeId = null;
        string? speciesKey = null;
        BiomeType? biome = null;
        bool? isBeached = null;
        bool? isCamoBroken = null;
        bool? canUseActivatedAbilities = null;
        bool? canAttack = null;
        bool? canPayTapCost = null;
        bool? canBlock = null;
        if (isDinosaur)
        {
            currentHealth = card.GetCurrentHealth();
            maximumHealth = card.GetMaxHealth();
            currentAttack = game.Board.GetEffectiveAttack(card);
            currentDefense = game.Board.GetEffectiveDefense(card);
            currentSize = card.GetCurrentSize();
            armorDamage = card.GetCurrentArmorDamage();
            biome = card.GetCurrentBiome();
            tribeId = card.GetTribeID();
            speciesKey = card.GetSpeciesKey();
            isBeached = game.Board.IsBeached(card);
            isCamoBroken = card.IsCamoBroken();
            canUseActivatedAbilities = card.CanActOnTurn(currentTurn);
            canAttack = card.CanActOnTurn(currentTurn) && card.CanAttackOnTurn(currentTurn);
            canPayTapCost = card.CanPayTapCostOnTurn(currentTurn);
            canBlock = card.CanBlockOnTurn(currentTurn);
            if (card.HasKeyword(Keywords.Unearthed.Name))
            {
                unearthedPlayCost = card.GetUnearthedPlayCost();
            }
        }
        bool? isFaceUp = null;
        int? biomassProduction = null;
        if (card.IsInBiomass())
        {
            isFaceUp = card.IsFaceUp();
            biomassProduction = card.GetBiomassProduction();
        }
        List<AgentKeywordObservation> activeKeywords = card.GetCurrentKeywords().Select(keyword => new AgentKeywordObservation(keyword.Name, keyword.Level)).ToList();
        List<AgentCounterObservation> counters = card.GetCurrentCounters().Select(counter => new AgentCounterObservation(counter.Name, counter.Amount)).ToList();
        List<AgentCardSummary> attachedCards = new List<AgentCardSummary>();
        foreach (CardInstance attachedCard in card.GetAttachedCards())
        {
            attachedCards.Add(new AgentCardSummary(attachedCard.GetInstanceID(), attachedCard.GetCardName(), attachedCard.GetCardType(), attachedCard.GetRulesText()));
        }
        return new AgentCardObservation
        {
            InstanceId = card.GetInstanceID(),
            Controller = GetPlayerIdOrNull(controller, playerOne, playerTwo),
            Name = card.GetCardName(),
            CardType = card.GetCardType(),
            RulesText = card.GetRulesText(),
            AbilityKeys = card.GetCurrentAbilityKeys().ToList().AsReadOnly(),
            Zone = card.GetCurrentZoneName(),
            Biome = biome,
            PrintedBiomassCost = card.GetPrintedBiomassCost(),
            CurrentBiomassCost = currentBiomassCost,
            UnearthedPlayCost = unearthedPlayCost,
            CurrentHealth = currentHealth,
            MaximumHealth = maximumHealth,
            CurrentAttack = currentAttack,
            CurrentDefense = currentDefense,
            CurrentSize = currentSize,
            ArmorDamage = armorDamage,
            IsTapped = card.IsTapped(),
            IsFaceUp = isFaceUp,
            BiomassProduction = biomassProduction,
            SpeciesKey = speciesKey,
            TribeId = tribeId,
            IsBeached = isBeached,
            IsCamoBroken = isCamoBroken,
            CanUseActivatedAbilitiesThisTurn = canUseActivatedAbilities,
            CanAttackThisTurn = canAttack,
            CanPayTapCostThisTurn = canPayTapCost,
            CanBlockThisTurn = canBlock,
            ActiveTraits = card.GetCurrentTraits(),
            ActiveKeywords = activeKeywords.AsReadOnly(),
            Counters = counters.AsReadOnly(),
            AttachedCards = attachedCards.AsReadOnly(),
            Statuses = BuildStatuses(game, card, isDinosaur),
            Modifiers = BuildModifiers(card)
        };
    }
    private static IReadOnlyList<AgentStatusObservation> BuildStatuses(GameInstance game, CardInstance card, bool isDinosaur)
    {
        if (!isDinosaur)
        {
            return Array.Empty<AgentStatusObservation>();
        }
        List<AgentStatusObservation> statuses = new List<AgentStatusObservation>();
        int currentTurn = game.GetTurnCount;
        if (game.Board.IsBeached(card))
        {
            statuses.Add(new AgentStatusObservation("beached", "This dinosaur is Beached.", null));
        }
        if (card.HasKeyword(Keywords.Camo.Name) && card.IsCamoBroken())
        {
            statuses.Add(new AgentStatusObservation("camo-broken", "This dinosaur's Camo is broken.", null));
        }
        if (!card.CanActOnTurn(currentTurn))
        {
            statuses.Add(new AgentStatusObservation("cannot-activate", "This dinosaur cannot use activated abilities yet.", card.GetCannotActUntilTurn()));
        }
        if (card.IsSummoningSickOnTurn(currentTurn))
        {
            statuses.Add(new AgentStatusObservation("summoning-sickness", "This dinosaur can block, but cannot attack or pay tap costs this turn.", currentTurn));
        }
        int cannotAttackUntilTurn = Math.Max(card.GetCannotActUntilTurn(), card.GetCannotAttackUntilTurn());
        if (currentTurn <= cannotAttackUntilTurn)
        {
            statuses.Add(new AgentStatusObservation("cannot-attack", "This dinosaur cannot attack yet.", cannotAttackUntilTurn));
        }
        if (!card.CanBlockOnTurn(currentTurn))
        {
            int untilTurn = Math.Max(card.GetCannotActUntilTurn(), card.GetCannotBlockUntilTurn());
            statuses.Add(new AgentStatusObservation("cannot-block", "This dinosaur cannot block yet.", untilTurn));
        }
        if (card.IsMigrationRestrictedByGrapple())
        {
            statuses.Add(new AgentStatusObservation("grappled-cannot-migrate", "This dinosaur cannot migrate because it is Grappled.", null));
        }
        if (card.IsHealingRestrictedByGrapple())
        {
            statuses.Add(new AgentStatusObservation("grappled-cannot-heal", "This dinosaur cannot be healed because it is Grappled.", null));
        }
        return statuses.AsReadOnly();
    }
    private static IReadOnlyList<AgentModifierObservation> BuildModifiers(CardInstance card)
    {
        List<AgentModifierObservation> modifiers = new List<AgentModifierObservation>();
        foreach (TemporaryStatModifier modifier in card.GetTemporaryStatModifiers())
        {
            modifiers.Add(new AgentModifierObservation("temporary-stat", modifier.Stat.ToString(), modifier.Amount, modifier.SourceInstanceID, modifier.Duration.ToString(), modifier.ExpiresAfterTurn));
        }
        foreach (TemporaryKeywordModifier modifier in card.GetTemporaryKeywordModifiers())
        {
            modifiers.Add(new AgentModifierObservation("temporary-keyword", modifier.KeywordName, modifier.Level, null, modifier.Duration.ToString(), modifier.ExpiresAfterTurn));
        }
        foreach (OngoingStatModifier modifier in card.GetOngoingStatModifiers())
        {
            modifiers.Add(new AgentModifierObservation("ongoing-stat", modifier.Stat.ToString(), modifier.Amount, modifier.SourceInstanceID, null, null));
        }
        foreach (OngoingTraitGrant grant in card.GetOngoingTraitGrants())
        {
            modifiers.Add(new AgentModifierObservation("ongoing-trait-grant", grant.TraitName, null, grant.SourceInstanceID, null, null));
        }
        foreach (OngoingKeywordGrant grant in card.GetOngoingKeywordGrants())
        {
            modifiers.Add(new AgentModifierObservation("ongoing-keyword-grant", grant.Keyword.Name, grant.Keyword.Level, grant.SourceInstanceID, null, null));
        }
        return modifiers.AsReadOnly();
    }
    private static AgentCombatObservation? BuildCombatObservation(CombatState combatState)
    {
        if (combatState.Step == GameInstance.CombatStep.None)
        {
            return null;
        }
        List<AgentAttackerObservation> attackers = new List<AgentAttackerObservation>();
        foreach (CardInstance attacker in combatState.Attackers)
        {
            List<long> blockerIds = new List<long>();
            if (combatState.Blockers.TryGetValue(attacker, out List<CardInstance>? assignedBlockers))
            {
                foreach (CardInstance blocker in assignedBlockers)
                {
                    blockerIds.Add(blocker.GetInstanceID());
                }
            }
            List<AgentDamageAssignmentObservation> damageAssignments = new List<AgentDamageAssignmentObservation>();
            if (combatState.LockedDamageAssignments.TryGetValue(attacker, out List<CombatDamageAssignment>? assignments))
            {
                foreach (CombatDamageAssignment assignment in assignments)
                {
                    damageAssignments.Add(new AgentDamageAssignmentObservation(assignment.Source.GetInstanceID(), assignment.Target.GetInstanceID(), assignment.TotalDamage));
                }
            }
            long? hunterTargetId = null;
            if (combatState.HunterTargets.TryGetValue(attacker, out CardInstance? hunterTarget))
            {
                hunterTargetId = hunterTarget.GetInstanceID();
            }
            List<long> proposedBlockerIds = new List<long>();
            foreach (ProposedBlock proposal in combatState.ProposedBlocks)
            {
                if (proposal.Attacker == attacker)
                {
                    proposedBlockerIds.Add(proposal.Blocker.GetInstanceID());
                }
            }
            attackers.Add(new AgentAttackerObservation
            {
                AttackerInstanceId = attacker.GetInstanceID(),
                RemovedFromCombat = combatState.IsRemovedFromCombat(attacker),
                PunctureActive = combatState.PunctureAttackers.Contains(attacker),
                HunterTargetInstanceId = hunterTargetId,
                AssignedBlockerInstanceIds = blockerIds.AsReadOnly(),
                ProposedBlockerInstanceIds = proposedBlockerIds.AsReadOnly(),
                LockedDamageAssignments = damageAssignments.AsReadOnly()
            });
        }
        return new AgentCombatObservation
        {
            Step = combatState.Step,
            Attackers = attackers.AsReadOnly()
        };
    }
    private static IReadOnlyList<AgentPendingEffectObservation> BuildPendingEffects(IReadOnlyList<PendingEffectView> effects)
    {
        List<AgentPendingEffectObservation> observations = new List<AgentPendingEffectObservation>();
        foreach (PendingEffectView effect in effects)
        {
            AgentPlayerId? controller = null;
            if (effect.Controller == "Player 1")
            {
                controller = AgentPlayerId.PlayerOne;
            }
            else if (effect.Controller == "Player 2")
            {
                controller = AgentPlayerId.PlayerTwo;
            }
            observations.Add(new AgentPendingEffectObservation
            {
                StackPosition = effect.StackPosition,
                Controller = controller,
                SourceInstanceId = effect.SourceInstanceId,
                SourceName = effect.SourceName,
                SourceRulesText = effect.SourceRulesText,
                TargetInstanceId = effect.TargetInstanceId,
                TargetName = effect.TargetName,
                Summary = effect.Summary
            });
        }
        return observations.AsReadOnly();
    }
    private static AgentPendingChoiceObservation? BuildPendingChoice(GameInstance game, PlayerState viewer)
    {
        PendingCardChoice? choice = game.GetPendingCardChoice(viewer);
        if (choice == null)
        {
            return null;
        }
        HashSet<CardInstance> selectableCards = new HashSet<CardInstance>(choice.SelectableCards);
        List<AgentChoiceCardObservation> cards = new List<AgentChoiceCardObservation>();
        foreach (CardInstance card in choice.VisibleCards)
        {
            cards.Add(new AgentChoiceCardObservation(card.GetInstanceID(), card.GetCardName(), card.GetRulesText(), selectableCards.Contains(card)));
        }
        return new AgentPendingChoiceObservation
        {
            Prompt = choice.Prompt,
            AllowsNoSelection = choice.AllowsNoSelection,
            Cards = cards.AsReadOnly()
        };
    }
    private static AgentPendingBiomeChoiceObservation? BuildPendingBiomeChoice(GameInstance game, PlayerState viewer)
    {
        PendingBiomeChoice? choice = game.GetPendingBiomeChoice(viewer);
        if (choice == null)
        {
            return null;
        }

        return new AgentPendingBiomeChoiceObservation
        {
            Prompt = choice.Prompt,
            AllowsNoSelection = choice.AllowsNoSelection,
            SelectableBiomes = choice.SelectableBiomes.ToList().AsReadOnly()
        };
    }
    private static AgentPlayerId GetPlayerId(PlayerState player, PlayerState playerOne, PlayerState playerTwo)
    {
        if (player == playerOne)
        {
            return AgentPlayerId.PlayerOne;
        }
        if (player == playerTwo)
        {
            return AgentPlayerId.PlayerTwo;
        }
        throw new ArgumentException("The player does not belong to this game.", nameof(player));
    }
    private static AgentPlayerId? GetPlayerIdOrNull(PlayerState? player, PlayerState playerOne, PlayerState playerTwo)
    {
        if (player == null)
        {
            return null;
        }
        return GetPlayerId(player, playerOne, playerTwo);
    }
    private static PlayerState GetOpponent(PlayerState viewer, PlayerState playerOne, PlayerState playerTwo)
    {
        if (viewer == playerOne)
        {
            return playerTwo;
        }
        if (viewer == playerTwo)
        {
            return playerOne;
        }
        throw new ArgumentException("The viewer does not belong to this game.", nameof(viewer));
    }
}
