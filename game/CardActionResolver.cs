public class CardActionResolver
{
    private readonly GameInstance _game;

    public CardActionResolver(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
    }

    public void ResolveCardEntryEffects(PlayerState player, CardInstance card, CardInstance? target, int currentTurn)
    {
        if(player == null || card == null)
        {
            return;
        }
        CardEnteredPlayEvent entryEvent = new CardEnteredPlayEvent{Source = card, Controller = player, Biome = card.GetCurrentBiome(), Target = target}; // object initializer shorthand.
        _game.TriggeredAbilities.ResolveCardEnteredPlay(entryEvent);
    }

    public bool PlayCard(PlayerState player, CardInstance card, BiomeType biome, CardInstance? target = null)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (player == null || card == null)
        {
            return false;
        }
        if (!CanPlayCardNow(player, card))
        {
            return false;
        }
        if (card.GetCardType() != CardType.Phenomenon && !global::Biome.IsPlayableBiome(biome))
        {
            return false;
        }
        if (card.HasKeyword(Keywords.Symbiosis.Name) && target != null && !_game.Board.CanChooseSymbiosisHost(player, card, target, biome))
        {
            return false;
        }
        if (!player.Hand.Remove(card))
        {
            return false;
        }
        int cost = card.GetCurrentBiomassCost();
        if (!player.SpendBiomass(cost))
        {
            player.Hand.Push(card);
            return false;
        }
        bool enteredPlay;
        if (card.GetCardType() == CardType.Phenomenon)
        {
            enteredPlay = _game.Board.AddPhenomenonToBoard(player, card);
        }
        else
        {
            enteredPlay = _game.Board.AddCardToBoard(player, card, biome);
        }
        if (!enteredPlay)
        {
            player.AddBiomass(cost);
            player.Hand.Push(card);
            return false;
        }
        ResolveCardEntryEffects(player, card, target, _game.GetTurnCount);
        return true;
    }

    public bool PlayBiomassCard(PlayerState player, CardInstance card, BiomeType biome, CardInstance? target = null)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (player == null || card == null)
        {
            return false;
        }
        if (!CanPlayCardNow(player, card))
        {
            return false;
        }
        if (!global::Biome.IsPlayableBiome(biome))
        {
            return false;
        }
        if (!player.CanPlayFromBiomass(card))
        {
            return false;
        }
        if (card.HasKeyword(Keywords.Symbiosis.Name) && target != null && !_game.Board.CanChooseSymbiosisHost(player, card, target, biome))
        {
            return false;
        }
        int cost = card.GetCurrentBiomassCost();
        if (!player.Biomass.Remove(card))
        {
            return false;
        }

        if (!player.SpendBiomass(cost))
        {
            player.Biomass.Push(card);
            return false;
        }
        bool enteredPlay;
        if (card.GetCardType() == CardType.Phenomenon)
        {
            enteredPlay = _game.Board.AddPhenomenonToBoard(player, card);
        }
        else
        {
            enteredPlay = _game.Board.AddCardToBoard(player, card, biome);
        }
        if (!enteredPlay)
        {
            player.AddBiomass(cost);
            player.Biomass.Push(card);
            return false;
        }
        ResolveCardEntryEffects(player, card, target,  _game.GetTurnCount);
        return true;
    }


    public bool PlayUnearthed(PlayerState player, CardInstance card, BiomeType biome)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.HasPendingEffects())
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Main)
        {
            return false;
        }
        if (player == null || card == null)
        {
            return false;
        }
        if (_game.GetActivePlayer() != player)
        {
            return false;
        }
        if (!global::Biome.IsPlayableBiome(biome))
        {
            return false;
        }
        if (card.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!card.HasKeyword(Keywords.Unearthed.Name))
        {
            return false;
        }
        int cost = card.GetUnearthedPlayCost();
        if (cost < 0)
        {
            return false;
        }
        CardInstance? removedCard = player.Tarpits.SearchAndRemove(existingCard => existingCard == card);
        if (removedCard == null)
        {
            return false;
        }
        if (!player.SpendBiomass(cost))
        {
            player.Tarpits.Push(removedCard);
            return false;
        }
        if (!_game.Board.AddCardToBoard(player, removedCard, biome))
        {
            player.AddBiomass(cost);
            player.Tarpits.Push(removedCard);
            return false;
        }
        if (!removedCard.IncrementUnearthedCounter())
        {
            return false;
        }
        _game.CheckWinCondition();
        return true;
    }

    public bool MigrateCard(PlayerState player, CardInstance card, BiomeType destination)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.HasPendingEffects())
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Main)
        {
            return false;
        }
        if (player == null || card == null)
        {
            return false;
        }
        if (_game.GetActivePlayer() != player)
        {
            return false;
        }
        if (!_game.ControlsCard(player, card))
        {
            return false;
        }
        if (_game.Board.IsBeached(card))
        {
            return false;
        }
        bool freeMigration = AdaptationPassiveEffects.HasFreeMigrationOncePerTurn(card);
        if (!freeMigration && !player.SpendBiomass(1))
        {
            return false;
        }
        if (!_game.Board.MigrateCard(card, destination))
        {
            if (!freeMigration)
            {
                player.AddBiomass(1);
            }
            return false;
        }
        _game.CheckWinCondition();
        return true;
    }

    public bool BiomassCard(PlayerState player, CardInstance card)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.HasPendingEffects())
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Main)
        {
            return false;
        }
        if (player == null || card == null)
        {
            return false;
        }
        if (_game.GetActivePlayer() != player)
        {
            return false;
        }
        return player.AddCardToBiomass(card);
    }

    public bool TapBiomassCard(PlayerState player, CardInstance card, bool usePhenomenonBiomassBonus = false)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (player == null || card == null)
        {
            return false;
        }
        if (_game.IsResponseWindowOpen())
        {
            if (_game.GetPriorityPlayer() != player)
            {
                return false;
            }
        }
        else
        {
            if (_game.GetCurrentPhase != GameInstance.GamePhases.Main)
            {
                return false;
            }
            if (_game.GetActivePlayer() != player)
            {
                return false;
            }
        }
        if (usePhenomenonBiomassBonus && !_game.Board.CanUsePhenomenonBiomassBonus(player))
        {
            return false;
        }
        return player.TapBiomassCard(card, usePhenomenonBiomassBonus);
    }

    private bool CanPlayCardNow(PlayerState player, CardInstance card)
    {
        if (player == null || card == null)
        {
            return false;
        }
        bool canPlayDuringMain = _game.GetCurrentPhase == GameInstance.GamePhases.Main && _game.GetActivePlayer() == player && !_game.HasPendingEffects();
        bool canPlayProwlerAtInstantSpeed = card.GetCardType() == CardType.Dino && card.HasKeyword(Keywords.Prowler.Name) && _game.IsResponseWindowOpen() && _game.GetPriorityPlayer() == player;
        return canPlayDuringMain || canPlayProwlerAtInstantSpeed;
    }

    public bool PlayAdaptation(PlayerState player, CardInstance adaptation, CardInstance host)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (player == null || adaptation == null || host == null)
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Main || _game.GetActivePlayer() != player)
        {
            return false;
        }
        if (_game.HasPendingEffects() || _game.IsResponseWindowOpen())
        {
            return false;
        }
        if (host.GetCurrentHealth() <= 0 || !_game.Board.CanAttachAdaptation(player, host, adaptation))
        {
            return false;
        }
        int cost = adaptation.GetCurrentBiomassCost();
        if (cost < 0)
        {
            return false;
        }
        AdaptationAttachmentEffect effect = new AdaptationAttachmentEffect(adaptation, player, host);
        if (!player.Hand.Remove(adaptation))
        {
            return false;
        }
        if (!player.SpendBiomass(cost))
        {
            player.Hand.Push(adaptation);
            return false;
        }
        if (!adaptation.SendToStack())
        {
            player.AddBiomass(cost);
            player.Hand.Push(adaptation);
            return false;
        }
        if (!_game.AddPendingEffect(effect, player))
        {
            adaptation.SendToHand();
            player.Hand.Push(adaptation);
            player.AddBiomass(cost);
            return false;
        }
        return true;
    }
}