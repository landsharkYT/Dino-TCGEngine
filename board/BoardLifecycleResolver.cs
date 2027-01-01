public class BoardLifecycleResolver
{
    private readonly BoardState _board;

    public BoardLifecycleResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public bool AddCardToBoard(PlayerState player, CardInstance card, BiomeType biome, int currentTurn)
    {
        if (currentTurn < 1)
        {
            return false;
        }
        if (player == null || card == null)
        {
            return false;
        }
        if (card.IsGone())
        {
            return false;
        }
        if (!Biome.IsPlayableBiome(biome))
        {
            return false;
        }
        if (card.HasTrait(Traits.Aquatic) && !_board.GetBiomeEnvironment(biome).AllowsAquaticEntry)
        {
            return false;
        }
        if (_board.CardsInPlay.Contains(card))
        {
            return false;
        }
        if (!card.DinoEnterPlay(biome, currentTurn))
        {
            return false;
        }
        if (!_board.AddCardToPlay(card))
        {
            return false;
        }
        _board.SetController(card, player);
        if (!_board.ApplyCurrentPhenomenonToDinosaur(card))
        {
            return false;
        }
        return true;
    }
    public bool MigrateCard(CardInstance card, BiomeType destination)
    {
        if (card == null || !_board.IsCardInPlay(card))
        {
            return false;
        }
        if (!_board.CanMigrateIntoBiome(card, destination))
        {
            return false;
        }
        if (_board.IsBeached(card))
        {
            return false;
        }
        if (!CanAquaticEnterBiome(card, destination))
        {
            return false;
        }
        bool migrationSucceeded;
        bool waterspoutAllowsAnyBiome = card.HasTrait(Traits.Aquatic) &&
        _board.HasCurrentPhenomenonAbility(BuiltInPhenomenonEffectRegistry.WaterspoutAbilityKey);
        if (waterspoutAllowsAnyBiome)
        {
            migrationSucceeded = card.MigrateWithWaterspout(destination);
        }
        else
        {
            migrationSucceeded = card.Migrate(destination);
        }
        if (!migrationSucceeded)
        {
            return false;
        }
        return RefreshCurrentPhenomenonModifiers(card);
    }
    public bool CanMigrateCardByEffect(CardInstance card, BiomeType destination)
    {
        if (card == null || !_board.IsCardInPlay(card) || !card.IsInPlay())
        {
            return false;
        }
        if (card.GetCardType() != CardType.Dino || card.GetCurrentHealth() <= 0)
        {
            return false;
        }
        if (!Biome.IsPlayableBiome(destination) || !Biome.AreAdjacent(card.GetCurrentBiome(), destination) || card.IsMigrationRestrictedByGrapple())
        {
            return false;
        }
        if (!_board.CanMigrateIntoBiome(card, destination))
        {
            return false;
        }
        if (_board.IsBeached(card) && destination != BiomeType.Wetlands)
        {
            return false;
        }
        return CanAquaticEnterBiome(card, destination);
    }
    public bool MigrateCardByEffect(CardInstance card, BiomeType destination)
    {
        if (!CanMigrateCardByEffect(card, destination))
        {
            return false;
        }
        if (!card.MigrateByEffect(destination))
        {
            return false;
        }
        return RefreshCurrentPhenomenonModifiers(card);
    }
    public bool CanMoveWetlandsDinosaurToLandByEffect(CardInstance card, BiomeType destination)
    {
        if (card == null || !_board.IsCardInPlay(card))
        {
            return false;
        }

        if (card.GetCardType() != CardType.Dino || card.GetCurrentHealth() <= 0)
        {
            return false;
        }

        if (card.GetCurrentBiome() != BiomeType.Wetlands)
        {
            return false;
        }

        if (destination != BiomeType.Tundra && destination != BiomeType.Plains)
        {
            return false;
        }

        if (card.IsMigrationRestrictedByGrapple())
        {
            return false;
        }

        return _board.CanMigrateIntoBiome(card, destination);
    }
    public bool MoveWetlandsDinosaurToLandByEffect(CardInstance card, BiomeType destination)
    {
        if (!CanMoveWetlandsDinosaurToLandByEffect(card, destination))
        {
            return false;
        }

        if (!card.MigrateByEffect(destination))
        {
            return false;
        }

        return RefreshCurrentPhenomenonModifiers(card);
    }
    public bool MoveBeachedAquaticToWetlands(CardInstance card)
    {
        if (card == null || !_board.IsBeached(card))
        {
            return false;
        }
        if (!_board.CanMigrateIntoBiome(card, BiomeType.Wetlands) || !CanAquaticEnterBiome(card, BiomeType.Wetlands))
        {
            return false;
        }
        if (!card.MigrateDirectlyToWetlandsByEffect())
        {
            return false;
        }
        return RefreshCurrentPhenomenonModifiers(card);
    }
    internal bool CanMigrateWithRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        if (player == null || card == null)
        {
            return false;
        }
        if (!_board.IsCardInPlay(card) || _board.GetController(card) != player || !card.CanStartRunner(destination))
        {
            return false;
        }
        if (!_board.CanMigrateIntoBiome(card, destination))
        {
            return false;
        }
        if (_board.IsBeached(card) && destination != BiomeType.Wetlands)
        {
            return false;
        }
        return CanAquaticEnterBiome(card, destination);
    }
    internal bool MigrateWithRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        if (!CanMigrateWithRunner(player, card, destination))
        {
            return false;
        }
        if (!card.MigrateWithRunner(destination))
        {
            return false;
        }
        return RefreshCurrentPhenomenonModifiers(card);
    }
    public bool ResolveUpkeep(PlayerState player)
    {
        if (player == null)
        {
            return false;
        }
        bool resolvedAnyCard = false;
        foreach (CardInstance card in _board.CardsInPlay.ToList())
        {
            if (_board.GetController(card) != player)
            {
                continue;
            }
            if (card.IsInTarpits())
            {
                continue;
            }
            resolvedAnyCard = true;
            card.UpkeepCounterChecks();

            if (card.GetCurrentHealth() <= 0)
            {
                _board.ResolveLethalCard(card);
            }
        }
        return resolvedAnyCard;
    }
    public bool ResolveUntap(PlayerState player)
    {
        if (player == null)
        {
            return false;
        }
        foreach (CardInstance card in _board.CardsInPlay)
        {
            if (_board.GetController(card) == player)
            {
                card.ResetForTurn();
            }
        }
        return true;
    }
    public bool ResolveFeeder(PlayerState player)
    {
        if (player == null)
        {
            return false;
        }
        bool resolvedAnyFeeder = false;
        foreach (CardInstance card in _board.CardsInPlay.ToList())
        {
            if (_board.GetController(card) != player)
            {
                continue;
            }
            if (AdaptationPassiveEffects.CountAttachedAbilityKey(card, "mazothairos-effect") > 0)
            {
                continue;
            }
            if (!card.CanTriggerFeeder())
            {
                continue;
            }
            int biomassProduced = 1 + AdaptationPassiveEffects.GetBombusFeederBonus(card);
            player.AddBiomass(biomassProduced);
            resolvedAnyFeeder = true;
        }
        return resolvedAnyFeeder;
    }
    public bool RemoveCardFromBoard(CardInstance card)
    {
        if (card == null)
        {
            return false;
        }
        if (!_board.CardsInPlay.Contains(card))
        {
            return false;
        }
        card.RememberLastInPlayCharacteristics();
        if (!_board.DestroyAttachedAdaptations(card, hostDied: card.IsInTarpits()))
        {
            return false;
        }
        _board.ResolveSymbiosisHostLeaving(card);
        if (!_board.RemoveCurrentPhenomenonFromDinosaur(card))
        {
            return false;
        }
        foreach (CardInstance recipient in _board.GetCardsInPlay())
        {
            if (recipient == card)
            {
                continue;
            }
            if (!recipient.RemoveTemporaryStatModifiersAppliedBy(card.GetInstanceID()))
            {
                return false;
            }
        }
        if (!_board.RemoveCardFromPlay(card))
        {
            return false;
        }
        IReadOnlyList<CardInstance> dimetrodons = _board.InvalidateDimetrodonLinksForLeavingPlay(card);
        _board.RequestDimetrodonReassignment(dimetrodons);
        _board.RemoveController(card);
        if (card.IsToken() && !card.IsGone())
        {
            return card.SendToVoid();
        }
        return true;
    }
    public bool SendCardToTarpits(CardInstance card)
    {
        if (card == null ||
            !_board.CardsInPlay.Contains(card))
        {
            return false;
        }
        card.RememberLastInPlayCharacteristics();
        if (card.IsToken())
        {
            List<PendingEffect> tokenDeathEffects = AdaptationDeathEffects.CaptureArchimylacrisBiomassEffects(_board, card, card.GetCurrentBiome());

            if (!_board.DestroyAttachedAdaptations(card, hostDied: true))
            {
                return false;
            }
            if (!card.SendToVoid())
            {
                return false;
            }

            if (!RemoveCardFromBoard(card))
            {
                return false;
            }

            _board.QueueArchimylacrisEffects(tokenDeathEffects);
            return true;
        }
        List<PendingEffect> archimylacrisEffects = AdaptationDeathEffects.CaptureArchimylacrisBiomassEffects(_board, card, card.GetCurrentBiome());
        PlayerState? controller = _board.GetController(card);
        if (!_board.DestroyAttachedAdaptations(card, hostDied: true))
        {
            return false;
        }
        if (!card.SendToTarpits())
        {
            return false;
        }
        if (!RemoveCardFromBoard(card))
        {
            return false;
        }
        _board.QueueArchimylacrisEffects(archimylacrisEffects);
        if (controller != null)
        {
            _ = controller.AddCardToTarpits(card);
        }
        _board.ResolveDecompose(card, controller);
        return true;
    }
    public bool CollectCardsSentToTarpits()
    {
        IReadOnlyList<CardInstance> boardCards = _board.GetCardsInPlay();
        Dictionary<CardInstance, List<PendingEffect>> archimylacrisEffectsByCard = new();

        foreach (CardInstance card in boardCards)
        {
            if (!card.IsInTarpits() ||
                !card.TryGetLastInPlayCharacteristics(card.GetPlayGeneration(), out BiomeType deathBiome, out _, out _))
            {
                continue;
            }

            archimylacrisEffectsByCard[card] = AdaptationDeathEffects.CaptureArchimylacrisBiomassEffects(_board, card, deathBiome);
        }

        foreach (CardInstance card in boardCards)
        {
            if (!card.IsInTarpits())
            {
                continue;
            }
            PlayerState? controller = _board.GetController(card);
            if (!_board.RemoveCardFromBoard(card))
            {
                continue;
            }
            if (archimylacrisEffectsByCard.TryGetValue(card, out List<PendingEffect>? archimylacrisEffects))
            {
                _board.QueueArchimylacrisEffects(archimylacrisEffects);
            }
            if (controller == null)
            {
                continue;
            }
            controller.AddCardToTarpits(card);
            _board.ResolveDecompose(card, controller);
        }
        return true;
    }
    private bool CanAquaticEnterBiome(CardInstance card, BiomeType destination)
    {
        if (!card.HasTrait(Traits.Aquatic))
        {
            return true;
        }
        return _board.GetBiomeEnvironment(destination).AllowsAquaticEntry;
    }
    private bool RefreshCurrentPhenomenonModifiers(CardInstance card)
    {
        if (!_board.RemoveCurrentPhenomenonFromDinosaur(card))
        {
            return false;
        }
        return _board.ApplyCurrentPhenomenonToDinosaur(card);
    }
}
