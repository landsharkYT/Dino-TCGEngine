public class CardActionResolver
{
    private const string CryolophosaurusAbilityKey = "cryolophosaurus-effect";
    private const string DimetrodonAbilityKey = "dimetrodon-effect";
    private readonly GameInstance _game;
    private readonly DinosaurPlayCostCalculator _dinosaurPlayCostCalculator;

    public CardActionResolver(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
        _dinosaurPlayCostCalculator = new DinosaurPlayCostCalculator(game.Board);
    }
    public void ResolveCardEntryEffects(PlayerState player, CardInstance card, CardInstance? target)
    {
        if (player == null || card == null)
        {
            return;
        }

        CardEnteredPlayEvent entryEvent = new CardEnteredPlayEvent
        {
            Source = card,
            Controller = player,
            Biome = card.GetCurrentBiome(),
            Target = target
        };

        if (!_game.TriggeredAbilities.ResolveCardEnteredPlay(entryEvent))
        {
            throw new InvalidOperationException($"Entry effects failed after card {card.GetInstanceID()} entered play.");
        }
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
        if (!CanPlayCardNow(player, card, biome))
        {
            return false;
        }
        if (card.GetCardType() != CardType.Phenomenon && !global::Biome.IsPlayableBiome(biome))
        {
            return false;
        }
        if (!IsValidEntryTarget(player, card, biome, target))
        {
            return false;
        }
        int cost = _dinosaurPlayCostCalculator.GetEffectivePlayCost(player, card);
        if (cost < 0)
        {
            return false;
        }
        if (!player.Hand.Remove(card))
        {
            return false;
        }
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
            enteredPlay = _game.Board.AddCardToBoard(player, card, biome, _game.GetTurnCount);
        }
        if (!enteredPlay)
        {
            player.AddBiomass(cost);
            player.Hand.Push(card);
            return false;
        }
        ResolveCardEntryEffects(player, card, target);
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
        if (!CanPlayCardNow(player, card, biome))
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
        if (!IsValidEntryTarget(player, card, biome, target))
        {
            return false;
        }
        int cost = _dinosaurPlayCostCalculator.GetEffectivePlayCost(player, card);
        if (cost < 0)
        {
            return false;
        }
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
            enteredPlay = _game.Board.AddCardToBoard(player, card, biome, _game.GetTurnCount);
        }
        if (!enteredPlay)
        {
            player.AddBiomass(cost);
            player.Biomass.Push(card);
            return false;
        }
        ResolveCardEntryEffects(player, card, target);
        return true;
    }
    public bool PlayUnearthed(PlayerState player, CardInstance card, BiomeType biome, CardInstance? target = null)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.IsResponseWindowOpen() || _game.HasPendingEffects())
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
        if (!IsValidEntryTarget(player, card, biome, target))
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
        if (!_game.Board.AddCardToBoard(player, removedCard, biome, _game.GetTurnCount))
        {
            player.AddBiomass(cost);
            player.Tarpits.Push(removedCard);
            return false;
        }
        if (!removedCard.IncrementUnearthedCounter())
        {
            return false;
        }
        ResolveCardEntryEffects(player, removedCard, target);
        _game.CheckWinCondition();
        return true;
    }
    public bool MigrateCard(PlayerState player, CardInstance card, BiomeType destination)
    {
        return MigrateCardInternal(player, card, destination, zeroBaseCost: false);
    }
    internal bool MigrateForMatriarch(PlayerState player, CardInstance card, BiomeType destination)
    {
        return MigrateCardInternal(player, card, destination, zeroBaseCost: true);
    }
    private bool MigrateCardInternal(PlayerState player, CardInstance card, BiomeType destination, bool zeroBaseCost)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (!zeroBaseCost && (_game.IsResponseWindowOpen() || _game.HasPendingEffects()))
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
        bool freeBaseCost = zeroBaseCost ||
                            AdaptationPassiveEffects.HasFreeMigrationOncePerTurn(card) ||
                            _game.HasFreePelagornisMigration(card, destination);
        int cost = card.GetNormalMigrationPenalty(_game.GetTurnCount) + (freeBaseCost ? 0 : 1);
        if (cost > 0 && !player.SpendBiomass(cost))
        {
            return false;
        }
        BiomeType previousBiome = card.GetCurrentBiome();
        if (!_game.Board.MigrateCard(card, destination))
        {
            if (cost > 0)
            {
                player.AddBiomass(cost);
            }
            return false;
        }
        _game.ResolveSuccessfulDinosaurMigration(card, previousBiome, destination, wasNormalMigration: true);
        _game.CheckWinCondition();
        return true;
    }
    public bool BiomassCard(PlayerState player, CardInstance card)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.IsResponseWindowOpen() || _game.HasPendingEffects())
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
    public bool DiscardCard(PlayerState player, CardInstance card)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (_game.HasPendingEffects())
        {
            return false;
        }
        if (_game.GetCurrentPhase != GameInstance.GamePhases.Cleanup)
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
        if (player.Hand.Size() <= 9)
        {
            return false;
        }
        if (!player.Hand.Contains(card) || card.GetCurrentZoneName() != CardZones.Hand)
        {
            return false;
        }
        if (!player.Hand.Remove(card))
        {
            return false;
        }
        if (!card.SendToTarpits())
        {
            player.Hand.Push(card);
            return false;
        }
        if (!player.AddCardToTarpits(card))
        {
            card.SendToHand();
            player.Hand.Push(card);
            return false;
        }
        return true;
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
    private bool IsValidEntryTarget(PlayerState player, CardInstance card, BiomeType entryBiome, CardInstance? target)
    {
        bool hasSymbiosis = card.HasKeyword(Keywords.Symbiosis.Name);
        bool hasSwallowWhole = card.HasKeyword(Keywords.SwallowWhole.Name);
        bool hasIntimidate = card.HasKeyword(Keywords.Intimidate.Name);
        bool hasDimetrodon = HasAbilityKey(card, DimetrodonAbilityKey);
        bool hasOptionalEnemyTarget = hasSwallowWhole || hasIntimidate;
        if (hasOptionalEnemyTarget && target != null)
        {
            return false;
        }
        if (target == null)
        {
            return !hasSymbiosis && !hasDimetrodon;
        }
        if (!hasSymbiosis && !hasOptionalEnemyTarget && !hasDimetrodon)
        {
            return false;
        }
        if (card.GetCardType() != CardType.Dino || target.GetCardType() != CardType.Dino || !_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        if (hasDimetrodon)
        {
            return !hasSymbiosis && !hasOptionalEnemyTarget && _game.Board.CanChooseDimetrodonTarget(card, target, entryBiome);
        }
        if (hasSymbiosis)
        {
            return !hasOptionalEnemyTarget && _game.Board.CanChooseSymbiosisHost(player, card, target, entryBiome);
        }
        PlayerState? targetController = _game.Board.GetController(target);
        if (targetController == null || targetController == player || target.GetCurrentBiome() != entryBiome)
        {
            return false;
        }
        if (target.IsCamoActive() && !card.HasKeyword(Keywords.KeenEyes.Name))
        {
            return false;
        }
        if (hasSwallowWhole && (target.GetCurrentSize() > 2 || _game.Board.CannotBeSwallowedWhole(target)))
        {
            return false;
        }
        if (hasIntimidate && target.GetCurrentSize() >= card.GetCurrentSize())
        {
            return false;
        }
        return true;
    }
    private bool CanPlayCardNow(PlayerState player, CardInstance card, BiomeType destination)
    {
        if (player == null || card == null)
        {
            return false;
        }
        if (!_game.Board.CanPlayCardUnderCurrentPhenomenon(card))
        {
            return false;
        }
        bool canPlayDuringMain = _game.GetCurrentPhase == GameInstance.GamePhases.Main && _game.GetActivePlayer() == player && !_game.IsResponseWindowOpen() && !_game.HasPendingEffects();
        bool hasResponsePriority = _game.IsResponseWindowOpen() && _game.GetPriorityPlayer() == player;
        bool canPlayAtInstantSpeed = card.GetCardType() == CardType.Dino && hasResponsePriority &&
            (card.HasKeyword(Keywords.Prowler.Name) ||
             (HasAbilityKey(card, CryolophosaurusAbilityKey) && (destination == BiomeType.Tundra || _game.Board.HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.IceAgeAbilityKey))));
        return canPlayDuringMain || canPlayAtInstantSpeed;
    }
    private bool HasAbilityKey(CardInstance card, string abilityKey)
    {
        foreach (string currentAbilityKey in card.GetCurrentAbilityKeys())
        {
            if (string.Equals(currentAbilityKey, abilityKey, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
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
        if (!_game.Board.CanPlayCardUnderCurrentPhenomenon(adaptation))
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
