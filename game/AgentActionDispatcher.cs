internal static class AgentActionDispatcher
{
    public static bool TryApply(GameInstance game, PlayerState actor, AgentAction action)
    {
        switch (action.Type)
        {
            case AgentActionKind.KeepOpeningHand:
                return game.KeepOpeningHand(actor);
            case AgentActionKind.RedrawOpeningHand:
                return game.RedrawOpeningHand(actor);
            case AgentActionKind.PutOpeningCardOnBottom:
            {
                CardInstance? card = FindIn(actor.Hand, action.CardInstanceId);
                return card != null && game.PutOpeningCardOnBottom(actor, card);
            }
            case AgentActionKind.AdvancePhase:
                return game.GetActivePlayer() == actor && game.AdvancePhase();
            case AgentActionKind.PlaceBiomass:
            {
                CardInstance? card = FindIn(actor.Hand, action.CardInstanceId);
                return card != null && game.BiomassCard(actor, card);
            }
            case AgentActionKind.TapBiomass:
            {
                CardInstance? card = FindIn(actor.Biomass, action.CardInstanceId);
                return card != null && game.TapBiomassCard(actor, card, action.UsePhenomenonBiomassBonus);
            }
            case AgentActionKind.PlayDinosaurFromHand:
            {
                CardInstance? card = FindIn(actor.Hand, action.CardInstanceId);
                if (card == null || card.GetCardType() != CardType.Dino || !action.Biome.HasValue || !TryFindBoardTarget(game, action.TargetInstanceId, out CardInstance? target))
                {
                    return false;
                }
                bool chooseAfterEntry = EntryTargetDeclarationEffect.AppliesTo(card);
                if (chooseAfterEntry && action.TargetInstanceId.HasValue)
                {
                    return false;
                }
                return game.PlayCard(actor, card, action.Biome.Value, target);
            }
            case AgentActionKind.PlayDinosaurFromBiomass:
            {
                CardInstance? card = FindIn(actor.Biomass, action.CardInstanceId);
                if (card == null || card.GetCardType() != CardType.Dino || !action.Biome.HasValue || !TryFindBoardTarget(game, action.TargetInstanceId, out CardInstance? target))
                {
                    return false;
                }
                bool chooseAfterEntry = EntryTargetDeclarationEffect.AppliesTo(card);
                if (chooseAfterEntry && action.TargetInstanceId.HasValue)
                {
                    return false;
                }
                return game.PlayBiomassCard(actor, card, action.Biome.Value, target);
            }
            case AgentActionKind.PlayUnearthedDinosaur:
            {
                CardInstance? card = FindIn(actor.Tarpits, action.CardInstanceId);
                if (card == null || card.GetCardType() != CardType.Dino || !action.Biome.HasValue || !TryFindBoardTarget(game, action.TargetInstanceId, out CardInstance? target))
                {
                    return false;
                }
                bool chooseAfterEntry = EntryTargetDeclarationEffect.AppliesTo(card);
                if (chooseAfterEntry && action.TargetInstanceId.HasValue)
                {
                    return false;
                }
                return game.PlayUnearthed(actor, card, action.Biome.Value, target);
            }
            case AgentActionKind.PlayPhenomenon:
            {
                CardInstance? card = FindIn(actor.Hand, action.CardInstanceId);
                return card != null && card.GetCardType() == CardType.Phenomenon && game.PlayCard(actor, card, BiomeType.None);
            }
            case AgentActionKind.PlayAdaptation:
            {
                CardInstance? adaptation = FindIn(actor.Hand, action.CardInstanceId);
                CardInstance? host = FindOnBoard(game, action.TargetInstanceId);
                return adaptation != null && adaptation.GetCardType() == CardType.Adaptation && host != null && game.PlayAdaptation(actor, adaptation, host);
            }
            case AgentActionKind.MigrateDinosaur:
            {
                CardInstance? card = FindControlledOnBoard(game, actor, action.CardInstanceId);
                return card != null && action.Biome.HasValue && game.MigrateCard(actor, card, action.Biome.Value);
            }
            case AgentActionKind.DiscardCard:
            {
                CardInstance? card = FindIn(actor.Hand, action.CardInstanceId);
                return card != null && game.DiscardCard(actor, card);
            }
            case AgentActionKind.ResolveCombat:
                return game.GetActivePlayer() == actor && game.ResolveCombat();
            case AgentActionKind.DeclareAttackers:
                return DeclareAttackers(game, actor, action);
            case AgentActionKind.DeclareBlocker:
                return DeclareBlocker(game, actor, action);
            case AgentActionKind.FinishBlockerDeclaration:
                return game.GetNonActivePlayer() == actor && game.CommitProposedBlocks(actor);
            case AgentActionKind.ClearProposedBlocks:
                return game.GetNonActivePlayer() == actor && game.ClearProposedBlocks(actor);
            case AgentActionKind.OpenResponseWindow:
                return game.RequestMainPhaseResponseWindow(actor);
            case AgentActionKind.PassPriority:
                return game.GetPriorityPlayer() == actor && game.PassPriority(actor);
            case AgentActionKind.SubmitPendingCardChoice:
                return SubmitPendingChoice(game, actor, action);
            case AgentActionKind.SubmitPendingBiomeChoice:
                return SubmitPendingBiomeChoice(game, actor, action);
            case AgentActionKind.PlayInstant:
                return PlayInstant(game, actor, action);
            case AgentActionKind.UseActivatedAbility:
                return UseActivatedAbility(game, actor, action);
            default:
                return false;
        }
    }
    private static bool DeclareAttackers(GameInstance game, PlayerState actor, AgentAction action)
    {
        if (game.GetActivePlayer() != actor || action.Attackers == null)
        {
            return false;
        }
        List<CardInstance> attackers = new List<CardInstance>();
        HashSet<long> attackerIds = new HashSet<long>();
        Dictionary<CardInstance, CardInstance> devastateTargets = new Dictionary<CardInstance, CardInstance>();
        Dictionary<CardInstance, CardInstance> grapplerTargets = new Dictionary<CardInstance, CardInstance>();
        Dictionary<CardInstance, CardInstance> hunterTargets = new Dictionary<CardInstance, CardInstance>();
        foreach (AgentAttackDeclaration declaration in action.Attackers)
        {
            if (declaration == null || !attackerIds.Add(declaration.AttackerInstanceId))
            {
                return false;
            }
            CardInstance? attacker = FindControlledOnBoard(game, actor, declaration.AttackerInstanceId);
            if (attacker == null || attacker.GetCardType() != CardType.Dino)
            {
                return false;
            }
            attackers.Add(attacker);
            if (declaration.DevastateTargetInstanceId.HasValue)
            {
                CardInstance? target = FindOnBoard(game, declaration.DevastateTargetInstanceId);
                if (target == null || !game.Board.IsCurrentPhenomenon(target))
                {
                    return false;
                }
                devastateTargets.Add(attacker, target);
            }
            if (declaration.GrapplerTargetInstanceId.HasValue)
            {
                CardInstance? target = FindOnBoard(game, declaration.GrapplerTargetInstanceId);
                if (target == null)
                {
                    return false;
                }
                grapplerTargets.Add(attacker, target);
            }
            if (declaration.HunterTargetInstanceId.HasValue)
            {
                CardInstance? target = FindOnBoard(game, declaration.HunterTargetInstanceId);
                if (target == null || target.GetCardType() != CardType.Dino)
                {
                    return false;
                }
                hunterTargets.Add(attacker, target);
            }
        }
        // An empty list intentionally declares no attackers.
        return game.DeclareAttackers(actor, attackers, devastateTargets, grapplerTargets, hunterTargets);
    }
    private static bool DeclareBlocker(GameInstance game, PlayerState actor, AgentAction action)
    {
        if (game.GetNonActivePlayer() != actor)
        {
            return false;
        }
        CardInstance? attacker = FindOnBoard(game, action.AttackerInstanceId);
        CardInstance? blocker = FindControlledOnBoard(game, actor, action.BlockerInstanceId);
        if (attacker == null || blocker == null || attacker.GetCardType() != CardType.Dino || blocker.GetCardType() != CardType.Dino || !game.CombatState.Attackers.Contains(attacker))
        {
            return false;
        }
        if (!TryFindBoardTarget(game, action.GrapplerTargetInstanceId, out CardInstance? grapplerTarget))
        {
            return false;
        }
        if (action.TenontosaurusSourceInstanceIds == null)
        {
            return false;
        }
        List<CardInstance> tenontosaurusSources = new List<CardInstance>();
        HashSet<long> sourceIds = new HashSet<long>();
        foreach (long sourceId in action.TenontosaurusSourceInstanceIds)
        {
            if (!sourceIds.Add(sourceId))
            {
                return false;
            }
            CardInstance? source = FindControlledOnBoard(game, actor, sourceId);
            if (source == null || source.GetCardType() != CardType.Dino)
            {
                return false;
            }
            tenontosaurusSources.Add(source);
        }
        return game.ProposeBlock(actor, attacker, blocker, grapplerTarget, tenontosaurusSources, action.PayForTrilobite);
    }
    private static bool UseActivatedAbility(GameInstance game, PlayerState actor, AgentAction action)
    {
        if (!action.ActivatedAbility.HasValue)
        {
            return false;
        }
        CardInstance? source = FindControlledOnBoard(game, actor, action.CardInstanceId);
        if (source == null || source.GetCardType() != CardType.Dino)
        {
            return false;
        }
        switch (action.ActivatedAbility.Value)
        {
            case AgentActivatedAbilityKind.Archelon:
                return game.UseArchelon(actor, source);
            case AgentActivatedAbilityKind.Dilophosaurus:
            {
                CardInstance? target = FindOnBoard(game, action.TargetInstanceId);
                return target != null && game.UseDilophosaurus(actor, source, target);
            }
            case AgentActivatedAbilityKind.Corythosaurus:
            {
                CardInstance? target = FindOnBoard(game, action.TargetInstanceId);
                return target != null && action.Biome.HasValue && game.UseCorythosaurus(actor, source, target, action.Biome.Value);
            }
            case AgentActivatedAbilityKind.Maiasaura:
                return action.MaiasauraBenefit.HasValue && game.UseMaiasaura(actor, source, action.MaiasauraBenefit.Value);
            case AgentActivatedAbilityKind.Majungasaurus:
            {
                CardInstance? selected = FindIn(actor.Tarpits, action.SelectedCardInstanceId);
                PlayerState? opponent = game.GetNonActivePlayer();
                if (selected == null && opponent != null)
                {
                    selected = FindIn(opponent.Tarpits, action.SelectedCardInstanceId);
                }
                return selected != null && game.UseMajungasaurus(actor, source, selected);
            }
            case AgentActivatedAbilityKind.Oviraptor:
            {
                CardInstance? target = FindControlledOnBoard(game, actor, action.TargetInstanceId);
                return target != null && game.UseOviraptor(actor, source, target);
            }
            case AgentActivatedAbilityKind.Repair:
            {
                CardInstance? target = FindControlledOnBoard(game, actor, action.TargetInstanceId);
                return target != null && game.UseRepair(actor, source, target);
            }
            case AgentActivatedAbilityKind.Runner:
                return action.Biome.HasValue && game.UseRunner(actor, source, action.Biome.Value);
            case AgentActivatedAbilityKind.Scavenge:
            {
                CardInstance? target = FindIn(actor.Tarpits, action.TargetInstanceId);
                return target != null && game.UseScavenge(actor, source, target);
            }
            default:
                return false;
        }
    }
    private static bool SubmitPendingChoice(GameInstance game, PlayerState actor, AgentAction action)
    {
        PendingCardChoice? choice = game.GetPendingCardChoice(actor);
        if (choice == null)
        {
            return false;
        }
        if (!action.SelectedCardInstanceId.HasValue)
        {
            return choice.AllowsNoSelection && game.SubmitPendingCardChoice(actor, null);
        }
        CardInstance? selectedCard = choice.SelectableCards.FirstOrDefault(card => card.GetInstanceID() == action.SelectedCardInstanceId.Value);
        return selectedCard != null && game.SubmitPendingCardChoice(actor, selectedCard);
    }
    private static bool SubmitPendingBiomeChoice(GameInstance game, PlayerState actor, AgentAction action)
    {
        PendingBiomeChoice? choice = game.GetPendingBiomeChoice(actor);
        if (choice == null)
        {
            return false;
        }

        if (!action.Biome.HasValue)
        {
            return choice.AllowsNoSelection && game.SubmitPendingBiomeChoice(actor, null);
        }

        if (!choice.SelectableBiomes.Contains(action.Biome.Value))
        {
            return false;
        }

        return game.SubmitPendingBiomeChoice(actor, action.Biome.Value);
    }
    private static bool PlayInstant(GameInstance game, PlayerState actor, AgentAction action)
    {
        CardInstance? instant = FindIn(actor.Hand, action.CardInstanceId);
        if (instant == null || instant.GetCardType() != CardType.Instant || !TryFindBoardTarget(game, action.TargetInstanceId, out CardInstance? target))
        {
            return false;
        }
        CardInstance? selectedCard = null;
        if (action.SelectedCardInstanceId.HasValue)
        {
            selectedCard = FindOnBoard(game, action.SelectedCardInstanceId) ?? FindIn(actor.Hand, action.SelectedCardInstanceId) ?? FindIn(actor.Tarpits, action.SelectedCardInstanceId);
            if (selectedCard == null)
            {
                return false;
            }
        }
        IReadOnlyList<AgentMigrationChoice> choices = action.MigrationChoices;
        if (choices == null || choices.Count > 2)
        {
            return false;
        }
        List<DinosaurMigrationChoice>? migrations = null;
        if (action.MigrationChoicesProvided)
        {
            migrations = new List<DinosaurMigrationChoice>(choices.Count);
            foreach (AgentMigrationChoice choice in choices)
            {
                if (choice == null)
                {
                    return false;
                }
                CardInstance? dinosaur = FindControlledOnBoard(game, actor, choice.DinosaurInstanceId);
                if (dinosaur == null || dinosaur.GetCardType() != CardType.Dino)
                {
                    return false;
                }
                migrations.Add(new DinosaurMigrationChoice(dinosaur, choice.DestinationBiome));
            }
        }
        else if (choices.Count > 0)
        {
            return false;
        }
        return game.PlayMappedInstant(actor, instant, target, selectedCard, action.Biome, migrations);
    }
    private static CardInstance? FindIn(Deck deck, long? instanceId)
    {
        if (!instanceId.HasValue)
        {
            return null;
        }
        return deck.SearchCard(card => card.GetInstanceID() == instanceId.Value);
    }
    private static CardInstance? FindControlledOnBoard(GameInstance game, PlayerState actor, long? instanceId)
    {
        if (!instanceId.HasValue)
        {
            return null;
        }
        foreach (CardInstance card in game.Board.GetCardsControlledBy(actor))
        {
            if (card.GetInstanceID() == instanceId.Value)
            {
                return card;
            }
        }
        return null;
    }
    private static bool TryFindBoardTarget(GameInstance game, long? instanceId, out CardInstance? target)
    {
        target = null;
        if (!instanceId.HasValue)
        {
            return true;
        }
        target = FindOnBoard(game, instanceId);
        return target != null;
    }
    private static CardInstance? FindOnBoard(GameInstance game, long? instanceId)
    {
        if (!instanceId.HasValue)
        {
            return null;
        }
        CardInstance phenomenon = game.Board.CurrentPhenomenon;
        if (game.Board.IsCurrentPhenomenon(phenomenon) && phenomenon.GetInstanceID() == instanceId.Value)
        {
            return phenomenon;
        }
        foreach (CardInstance card in game.Board.GetCardsInPlay())
        {
            if (card.GetInstanceID() == instanceId.Value)
            {
                return card;
            }
        }
        return null;
    }
}
