using System.Text;

internal sealed class GameStatePrinter
{
    public string RenderPlayerView(GameInstance game, PlayerState viewingPlayer, PlayerState playerOne, PlayerState playerTwo, string handHeading = "Your hand:")
    {
        StringBuilder output = new StringBuilder();
        output.AppendLine();
        output.AppendLine($"Turn {game.GetTurnCount} | {GetPlayerName(viewingPlayer, playerOne, playerTwo)} | {game.GetCurrentPhase}");
        output.AppendLine("Player status and zone counts:");
        AppendPlayerSummary(output, playerOne, viewingPlayer == playerOne, playerOne, playerTwo);
        AppendPlayerSummary(output, playerTwo, viewingPlayer == playerTwo, playerOne, playerTwo);
        if (game.IsCombatStartPending())
        {
            output.AppendLine("Main is ending. Combat begins when this response window closes.");
        }
        AppendPendingEffectStack(output, game);
        foreach (PublicCardReveal reveal in game.GetPublicCardReveals())
        {
            output.AppendLine($"Revealed on turn {reveal.Turn}: Player {reveal.PlayerNumber} showed ID {reveal.InstanceID} | {reveal.CardName}");
        }
        output.AppendLine("Your Biomass row:");
        foreach (CardInstance card in viewingPlayer.Biomass.GetCards())
        {
            string tapStatus = "untapped";
            if (card.IsTapped())
            {
                tapStatus = "tapped";
            }
            string faceStatus = "face-down";
            bool isFaceUp = card.IsFaceUp();
            if (isFaceUp)
            {
                faceStatus = "face-up";
            }
            output.AppendLine($"  ID {card.GetInstanceID()} | production {card.GetBiomassProduction()} | {tapStatus} | {faceStatus}");
            if (isFaceUp)
            {
                AppendRulesText(output, card, "    ");
            }
        }
        PlayerState opponent;
        if (viewingPlayer == playerOne)
        {
            opponent = playerTwo;
        }
        else
        {
            opponent = playerOne;
        }
        output.AppendLine("Opponent's face-up Biomass cards:");
        bool foundFaceUpBiomassCard = false;
        foreach (CardInstance card in opponent.Biomass.GetCards())
        {
            if (!card.IsFaceUp())
            {
                continue;
            }
            foundFaceUpBiomassCard = true;
            string tapStatus = "untapped";
            if (card.IsTapped())
            {
                tapStatus = "tapped";
            }
            output.AppendLine($"  ID {card.GetInstanceID()} | {card.GetCardName()} | production {card.GetBiomassProduction()} | {tapStatus}");
            AppendRulesText(output, card, "    ");
        }
        if (!foundFaceUpBiomassCard)
        {
            output.AppendLine("  none");
        }
        output.AppendLine("Cards in play:");
        CardInstance phenomenon = game.Board.CurrentPhenomenon;
        if (game.Board.IsCurrentPhenomenon(phenomenon))
        {
            output.AppendLine($"  Phenomenon | ID {phenomenon.GetInstanceID()} | {phenomenon.GetCardName()}");
            AppendRulesText(output, phenomenon, "    ");
        }
        else if (game.Board.CardsInPlay.Count == 0)
        {
            output.AppendLine("  (none)");
        }
        foreach (CardInstance card in game.Board.CardsInPlay)
        {
            PlayerState? controller = game.Board.GetController(card);
            if (controller == null)
            {
                continue;
            }
            output.AppendLine($"  {GetPlayerName(controller, playerOne, playerTwo)} | " + $"ID {card.GetInstanceID()} | {card.GetCardName()} | " + $"{card.GetCurrentBiome()}");
            AppendRulesText(output, card, "    ");
            if (card.GetCardType() == CardType.Dino)
            {
                output.AppendLine($"    HP {card.GetCurrentHealth()}/{card.GetMaxHealth()} | ATK {game.Board.GetEffectiveAttack(card)} | DEF {game.Board.GetEffectiveDefense(card)} | Tapped: {card.IsTapped()}");
                output.AppendLine($"    Size: {card.GetCurrentSize()}");
                IReadOnlyList<string> traits = card.GetCurrentTraits();
                output.AppendLine("    Active traits:");
                if (traits.Count == 0)
                {
                    output.AppendLine("      none");
                }
                else
                {
                    foreach (string trait in traits)
                    {
                        output.AppendLine($"      {trait}");
                    }
                }
                IReadOnlyList<KeywordType> keywords = card.GetCurrentKeywords();
                output.AppendLine("    Active keywords:");
                if (keywords.Count == 0)
                {
                    output.AppendLine("      none");
                }
                else
                {
                    foreach (KeywordType keyword in keywords)
                    {
                        output.AppendLine($"      {keyword.Name}: {keyword.Level}");
                    }
                }
                IReadOnlyList<CounterType> counters = card.GetCurrentCounters();
                if (counters.Count == 0)
                {
                    output.AppendLine("    Counters: none");
                }
                else
                {
                    output.AppendLine("    Counters:");
                    foreach (CounterType counter in counters)
                    {
                        output.AppendLine($"      {counter.Name}: {counter.Amount}");
                    }
                }
                AppendDinosaurStatusAndModifiers(output, game, card);
                IReadOnlyList<CardInstance> attachedCards = card.GetAttachedCards();
                if (attachedCards.Count == 0)
                {
                    output.AppendLine("    Attached cards: none");
                }
                else
                {
                    output.AppendLine("    Attached cards:");
                    foreach (CardInstance attachedCard in attachedCards)
                    {
                        output.AppendLine($"      ID {attachedCard.GetInstanceID()} | {attachedCard.GetCardName()}");
                        AppendRulesText(output, attachedCard, "        ");
                    }
                }
            }
        }
        if (game.GetCurrentPhase == GameInstance.GamePhases.Combat)
        {
            output.AppendLine("Combat:");
            output.AppendLine($"  Step: {game.CombatState.Step}");
            if (game.CombatState.Attackers.Count == 0)
            {
                output.AppendLine("  Attackers: none");
            }
            foreach (CardInstance attacker in game.CombatState.Attackers)
            {
                output.AppendLine($"  Attacker ID {attacker.GetInstanceID()} | {attacker.GetCardName()} | {attacker.GetCurrentBiome()}");
                if (game.CombatState.IsRemovedFromCombat(attacker))
                {
                    output.AppendLine("    Removed from combat");
                }
                if (game.CombatState.PunctureAttackers.Contains(attacker))
                {
                    output.AppendLine("    Puncture is active");
                }
                if (game.CombatState.HunterTargets.TryGetValue(attacker, out CardInstance? hunterTarget))
                {
                    output.AppendLine($"    Hunter target: ID {hunterTarget.GetInstanceID()} | {hunterTarget.GetCardName()}");
                }
                foreach (ProposedBlock proposal in game.CombatState.ProposedBlocks)
                {
                    if (proposal.Attacker == attacker)
                    {
                        output.AppendLine($"    Proposed blocker: ID {proposal.Blocker.GetInstanceID()} | {proposal.Blocker.GetCardName()}");
                    }
                }
                if (!game.CombatState.Blockers.TryGetValue(attacker, out List<CardInstance>? blockers) || blockers.Count == 0)
                {
                    output.AppendLine("    Blockers: none assigned");
                    continue;
                }
                output.AppendLine("    Assigned blockers:");
                foreach (CardInstance blocker in blockers)
                {
                    string blockerStatus = "";
                    if (!blocker.IsInPlay())
                    {
                        blockerStatus = " | out of play";
                    }
                    else if (game.CombatState.IsRemovedFromCombat(blocker))
                    {
                        blockerStatus = " | removed from combat";
                    }
                    output.AppendLine($"      ID {blocker.GetInstanceID()} | {blocker.GetCardName()}{blockerStatus}");
                }
            }
        }
        output.AppendLine(handHeading);
        foreach (CardInstance card in viewingPlayer.Hand.GetCards())
        {
            output.AppendLine($"  ID {card.GetInstanceID()} | {card.GetCardName()}");
            AppendRulesText(output, card, "    ");
        }
        output.AppendLine("Your Tarpits:");
        if (viewingPlayer.Tarpits.Size() == 0)
        {
            output.AppendLine("  (empty)");
        }
        foreach (CardInstance card in viewingPlayer.Tarpits.GetCards())
        {
            output.AppendLine($"  ID {card.GetInstanceID()} | {card.GetCardName()}");
        }
        output.AppendLine("Opponent's Tarpits:");
        if (opponent.Tarpits.Size() == 0)
        {
            output.AppendLine("  (empty)");
        }
        foreach (CardInstance card in opponent.Tarpits.GetCards())
        {
            output.AppendLine($"  ID {card.GetInstanceID()} | {card.GetCardName()}");
            AppendRulesText(output, card, "    ");
        }
        return output.ToString();
    }
    private void AppendDinosaurStatusAndModifiers(StringBuilder output, GameInstance game, CardInstance card)
    {
        List<string> statuses = new List<string>();
        int currentTurn = game.GetTurnCount;
        if (game.Board.IsBeached(card))
        {
            statuses.Add("Beached");
        }
        if (card.HasKeyword(Keywords.Camo.Name) && card.IsCamoBroken())
        {
            statuses.Add("Camo is broken");
        }
        bool canAct = card.CanActOnTurn(currentTurn);
        int cannotActUntilTurn = card.GetCannotActUntilTurn();
        if (!canAct)
        {
            statuses.Add($"Cannot use activated abilities through turn {cannotActUntilTurn}");
        }
        if (card.IsSummoningSickOnTurn(currentTurn))
        {
            statuses.Add("Summoning sickness: can block, cannot attack or pay tap costs this turn");
        }
        int cannotAttackUntilTurn = Math.Max(cannotActUntilTurn, card.GetCannotAttackUntilTurn());
        if (currentTurn <= cannotAttackUntilTurn)
        {
            statuses.Add($"Cannot attack through turn {cannotAttackUntilTurn}");
        }
        if (!card.CanBlockOnTurn(currentTurn))
        {
            int cannotBlockUntilTurn = Math.Max(cannotActUntilTurn, card.GetCannotBlockUntilTurn());
            statuses.Add($"Cannot block through turn {cannotBlockUntilTurn}");
        }
        if (card.IsMigrationRestrictedByGrapple())
        {
            statuses.Add("Grappled: cannot migrate");
        }
        if (card.IsHealingRestrictedByGrapple())
        {
            statuses.Add("Grappled: cannot be healed");
        }
        int armorDamage = card.GetCurrentArmorDamage();
        if (armorDamage > 0)
        {
            statuses.Add($"Armor damage: {armorDamage}");
        }
        if (statuses.Count == 0)
        {
            output.AppendLine("    Status: none");
        }
        else
        {
            output.AppendLine("    Status:");
            foreach (string status in statuses)
            {
                output.AppendLine($"      {status}");
            }
        }
        AppendTemporaryStatModifiers(output, card);
        AppendTemporaryKeywordModifiers(output, card);
        AppendOngoingModifiersAndGrants(output, card);
    }
    private void AppendTemporaryStatModifiers(StringBuilder output, CardInstance card)
    {
        IReadOnlyList<TemporaryStatModifier> modifiers = card.GetTemporaryStatModifiers();
        output.AppendLine("    Temporary stat modifiers:");
        if (modifiers.Count == 0)
        {
            output.AppendLine("      none");
            return;
        }
        foreach (TemporaryStatModifier modifier in modifiers)
        {
            string change;
            if (modifier.Operation == TemporaryStatModifierOperation.Set)
            {
                change = $"{modifier.Stat} set to {modifier.Amount}";
            }
            else if (modifier.Amount > 0)
            {
                change = $"{modifier.Stat} +{modifier.Amount}";
            }
            else
            {
                change = $"{modifier.Stat} {modifier.Amount}";
            }
            output.AppendLine($"      {change} | {FormatModifierExpiration(modifier.Duration, modifier.ExpiresAfterTurn)}");
            if (modifier.SourceInstanceID.HasValue)
            {
                output.AppendLine($"        Source instance ID: {modifier.SourceInstanceID.Value}");
            }
        }
    }
    private void AppendTemporaryKeywordModifiers(StringBuilder output, CardInstance card)
    {
        IReadOnlyList<TemporaryKeywordModifier> modifiers = card.GetTemporaryKeywordModifiers();
        output.AppendLine("    Temporary keyword changes:");
        if (modifiers.Count == 0)
        {
            output.AppendLine("      none");
            return;
        }
        foreach (TemporaryKeywordModifier modifier in modifiers)
        {
            string change;
            if (modifier.Level == 0)
            {
                change = $"{modifier.KeywordName} suppressed";
            }
            else
            {
                change = $"{modifier.KeywordName} level {modifier.Level}";
            }
            output.AppendLine($"      {change} | {FormatModifierExpiration(modifier.Duration, modifier.ExpiresAfterTurn)}");
        }
    }
    private void AppendOngoingModifiersAndGrants(StringBuilder output, CardInstance card)
    {
        IReadOnlyList<OngoingStatModifier> statModifiers = card.GetOngoingStatModifiers();
        IReadOnlyList<OngoingTraitGrant> traitGrants = card.GetOngoingTraitGrants();
        IReadOnlyList<OngoingKeywordGrant> keywordGrants = card.GetOngoingKeywordGrants();
        output.AppendLine("    Ongoing modifiers and grants:");
        if (statModifiers.Count == 0 && traitGrants.Count == 0 && keywordGrants.Count == 0)
        {
            output.AppendLine("      none");
            return;
        }
        foreach (OngoingStatModifier modifier in statModifiers)
        {
            string amount = modifier.Amount.ToString();
            if (modifier.Amount > 0)
            {
                amount = $"+{modifier.Amount}";
            }
            output.AppendLine($"      {modifier.Stat} {amount} | source instance ID: {modifier.SourceInstanceID}");
        }
        foreach (OngoingTraitGrant grant in traitGrants)
        {
            output.AppendLine($"      Trait granted: {grant.TraitName} | source instance ID: {grant.SourceInstanceID}");
        }
        foreach (OngoingKeywordGrant grant in keywordGrants)
        {
            output.AppendLine($"      Keyword granted: {grant.Keyword.Name} level {grant.Keyword.Level} | source instance ID: {grant.SourceInstanceID}");
        }
    }
    private string FormatModifierExpiration(TemporaryStatModifierDuration duration, int? expiresAfterTurn)
    {
        if (duration == TemporaryStatModifierDuration.EndOfCombatPhase)
        {
            return "expires at end of combat";
        }
        if (!expiresAfterTurn.HasValue)
        {
            return duration.ToString();
        }
        if (duration == TemporaryStatModifierDuration.EndOfTurn)
        {
            return $"expires at end of turn {expiresAfterTurn.Value}";
        }
        if (duration == TemporaryStatModifierDuration.StartOfTurn)
        {
            return $"expires at start of turn {expiresAfterTurn.Value}";
        }
        return duration.ToString();
    }
    private void AppendPendingEffectStack(StringBuilder output, GameInstance game)
    {
        if (!game.IsResponseWindowOpen())
        {
            return;
        }
        IReadOnlyList<PendingEffectView> pendingEffects = game.GetPendingEffectViews();
        output.AppendLine("Pending effects (top resolves next):");
        if (pendingEffects.Count == 0)
        {
            output.AppendLine("  (empty)");
            return;
        }
        foreach (PendingEffectView effect in pendingEffects)
        {
            output.AppendLine($"  Stack position {effect.StackPosition}");
            output.AppendLine($"    Summary: {effect.Summary}");
            output.AppendLine($"    Controller: {effect.Controller}");
            output.AppendLine($"    Source: {effect.SourceName}");
            if (effect.SourceInstanceId.HasValue)
            {
                output.AppendLine($"    Source instance ID: {effect.SourceInstanceId.Value}");
            }
            if (effect.TargetInstanceId.HasValue)
            {
                output.AppendLine($"    Target: {effect.TargetName}");
                output.AppendLine($"    Target instance ID: {effect.TargetInstanceId.Value}");
            }
            if (!string.IsNullOrWhiteSpace(effect.SourceRulesText))
            {
                output.AppendLine($"    Source rules: {effect.SourceRulesText}");
            }
        }
    }
    private void AppendRulesText(StringBuilder output, CardInstance card, string indentation)
    {
        string rulesText = card.GetRulesText();
        if (string.IsNullOrWhiteSpace(rulesText))
        {
            return;
        }
        output.AppendLine($"{indentation}Rules: {rulesText}");
    }
    private void AppendPlayerSummary(StringBuilder output, PlayerState player, bool isViewingPlayer, PlayerState playerOne, PlayerState playerTwo)
    {
        string perspective = "Opponent";
        if (isViewingPlayer)
        {
            perspective = "You";
        }
        output.AppendLine($"  {perspective} ({GetPlayerName(player, playerOne, playerTwo)}):");
        output.AppendLine($"    Health: {player.GetHealth()}");
        output.AppendLine($"    Current Biomass: {player.GetCurrentBiomass()}");
        output.AppendLine($"    Hand cards: {player.Hand.Size()}");
        output.AppendLine($"    Deck cards: {player.Deck.Size()}");
        output.AppendLine($"    Biomass row cards: {player.Biomass.Size()}");
        output.AppendLine($"    Tarpits cards: {player.Tarpits.Size()}");
        output.AppendLine($"    Exile cards: {player.Exile.Size()}");
    }
    internal string GetPlayerName(PlayerState player, PlayerState playerOne, PlayerState playerTwo)
    {
        if (player == playerOne)
        {
            return "Player 1";
        }
        if (player == playerTwo)
        {
            return "Player 2";
        }
        return "Unknown player";
    }
}
