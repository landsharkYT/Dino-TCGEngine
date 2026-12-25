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
                output.AppendLine($"    HP {card.GetCurrentHealth()}/{card.GetMaxHealth()} | " + $"ATK {card.GetCurrentAttack()} | DEF {card.GetCurrentDefense()} | " + $"Tapped: {card.IsTapped()}");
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
