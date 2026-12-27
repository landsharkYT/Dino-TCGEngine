public enum MaiasauraBenefit
{
    KeenEyes,
    Defense
}

public class ActivatedAbilityResolver
{
    private const string ArchelonAbilityKey = "archelon-effect";
    private const string DilophosaurusAbilityKey = "dilophosaurus-effect";
    private const string CorythosaurusAbilityKey = "corythosaurus-effect";
    private const string MaiasauraAbilityKey = "maiasaura-effect";
    private const string MajungasaurusAbilityKey = "majungasaurus-effect";
    private const string OviraptorAbilityKey = "oviraptor-effect";
    private readonly GameInstance _game;
    private readonly Dictionary<(long InstanceID, string AbilityKey), int> _lastUsedTurnByAbility = new Dictionary<(long InstanceID, string AbilityKey), int>();

    public ActivatedAbilityResolver(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;
    }
    public bool CanUseDinosaurAbility(PlayerState player, CardInstance source)
    {
        if (_game.GetCurrentGameStatus != GameInstance.GameStatus.active)
        {
            return false;
        }
        if (player == null || source == null)
        {
            return false;
        }
        if (!_game.ControlsCard(player, source))
        {
            return false;
        }
        if (!source.CanActOnTurn(_game.GetTurnCount))
        {
            return false;
        }
        if (_game.IsResponseWindowOpen())
        {
            return _game.GetPriorityPlayer() == player && (source.HasKeyword(Keywords.Haste.Name) || source.HasKeyword(Keywords.Prowler.Name));
        }
        return _game.GetCurrentPhase == GameInstance.GamePhases.Main && _game.GetActivePlayer() == player && !_game.HasPendingEffects();
    }
    public bool UseRepair(PlayerState player, CardInstance source, CardInstance target)
    {
        if (target == null)
        {
            return false;
        }
        if (!CanUseDinosaurAbility(player, source))
        {
            return false;
        }
        if (_game.Board.GetController(target) != player)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(source) || !_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        int repairLevel = source.GetKeywordLevel(Keywords.Repair.Name);
        if (repairLevel <= 0)
        {
            return false;
        }
        if (source.GetCurrentBiome() != target.GetCurrentBiome())
        {
            return false;
        }
        return _game.CardEffects.RepairArmor(target, repairLevel);
    }
    public bool UseRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        if (!CanUseDinosaurAbility(player, card))
        {
            return false;
        }
        BiomeType previousBiome = card.GetCurrentBiome();
        if (!_game.Board.MigrateWithRunner(player, card, destination))
        {
            return false;
        }
        _game.ResolveSuccessfulDinosaurMigration(card, previousBiome, destination);
        _game.CombatResolver.UpdateBeachedCombatRemoval(_game.CombatState);
        _game.CheckWinCondition();
        return true;
    }
    public bool UseScavenge(PlayerState player, CardInstance source, CardInstance target)
    {
        if (!CanUseDinosaurAbility(player, source))
        {
            return false;
        }
        if (target == null)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(source))
        {
            return false;
        }
        if (!source.HasKeyword(Keywords.Scavenge.Name))
        {
            return false;
        }
        if (source.HasUsedScavengeThisTurn())
        {
            return false;
        }
        // Remove the selected card from the player's Tarpits.
        CardInstance? removedCard = player.Tarpits.SearchAndRemove(card => card == target);
        if (removedCard == null)
        {
            return false;
        }
        if (!removedCard.SendToExile())
        {
            player.Tarpits.Push(removedCard);
            return false;
        }
        if (!source.Scavenge())
        {
            removedCard.SendToTarpits();
            player.Tarpits.Push(removedCard);
            return false;
        }
        player.Exile.Push(removedCard);
        return true;
    }
    public bool UseArchelon(PlayerState player, CardInstance source)
    {
        if (!CanUseMainPhaseDinosaurAbility(player, source))
        {
            return false;
        }
        if (source.GetCardType() != CardType.Dino || !HasAbilityKey(source, ArchelonAbilityKey))
        {
            return false;
        }
        int currentTurn = _game.GetTurnCount;
        if (!CanUseAbilityThisTurn(source, ArchelonAbilityKey, currentTurn))
        {
            return false;
        }
        if (!player.SpendBiomass(2))
        {
            return false;
        }
        if (!source.AddTemporaryStatModifier(TemporaryStat.Defense, 2, currentTurn, TemporaryStatModifierDuration.StartOfTurn, currentTurn + 2))
        {
            player.AddBiomass(2);
            return false;
        }
        MarkAbilityUsedThisTurn(source, ArchelonAbilityKey, currentTurn);
        return true;
    }
    public bool UseOviraptor(PlayerState player, CardInstance source, CardInstance target)
    {
        if (target == null || !CanUseMainPhaseDinosaurAbility(player, source))
        {
            return false;
        }
        if (source.GetCardType() != CardType.Dino || !HasAbilityKey(source, OviraptorAbilityKey))
        {
            return false;
        }
        int currentTurn = _game.GetTurnCount;
        if (!CanUseAbilityThisTurn(source, OviraptorAbilityKey, currentTurn))
        {
            return false;
        }
        if (target == source || !_game.Board.IsCardInPlay(target) || target.GetCardType() != CardType.Dino || _game.Board.GetController(target) != player || target.GetCurrentBiome() != source.GetCurrentBiome())
        {
            return false;
        }
        int boneCollectorBonus = _game.Board.GetBoneCollectorBonus(source);
        int expirationTurn = currentTurn + 2;
        if (boneCollectorBonus > 0 && !target.AddTemporaryStatModifier(TemporaryStat.Defense, boneCollectorBonus, currentTurn, TemporaryStatModifierDuration.StartOfTurn, expirationTurn, TemporaryStatModifierOperation.Add, source.GetInstanceID()))
        {
            return false;
        }
        if (!source.AddTemporaryKeywordModifier(Keywords.BoneCollector.Name, 0, currentTurn, TemporaryStatModifierDuration.StartOfTurn, expirationTurn))
        {
            if (boneCollectorBonus > 0)
            {
                target.RemoveTemporaryStatModifiersAppliedBy(source.GetInstanceID());
            }
            return false;
        }
        MarkAbilityUsedThisTurn(source, OviraptorAbilityKey, currentTurn);
        return true;
    }
    public bool UseDilophosaurus(PlayerState player, CardInstance source, CardInstance target)
    {
        if (target == null || !CanUseMainPhaseDinosaurAbility(player, source))
        {
            return false;
        }
        if (source.GetCardType() != CardType.Dino || !HasAbilityKey(source, DilophosaurusAbilityKey))
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(target) || target.GetCardType() != CardType.Dino || source.GetCurrentBiome() != target.GetCurrentBiome())
        {
            return false;
        }
        PlayerState? targetController = _game.Board.GetController(target);
        if (targetController == null)
        {
            return false;
        }
        if (targetController != player && !_game.Board.CanTargetCard(source, target))
        {
            return false;
        }
        if (!source.TapCard())
        {
            return false;
        }
        if (!player.SpendBiomass(2))
        {
            source.UntapCard();
            return false;
        }
        if (target.HasKeyword(Keywords.Immune.Name))
        {
            return true;
        }
        if (!target.AddCounter(Counters.Poison.Name, 1))
        {
            source.UntapCard();
            player.AddBiomass(2);
            return false;
        }
        if (target.IsInTarpits())
        {
            return _game.Board.CollectCardsSentToTarpits();
        }
        return true;
    }
    public bool UseCorythosaurus(PlayerState player, CardInstance source, CardInstance target, BiomeType destination)
    {
        if (target == null || !CanUseMainPhaseDinosaurAbility(player, source))
        {
            return false;
        }
        if (source.GetCardType() != CardType.Dino || !HasAbilityKey(source, CorythosaurusAbilityKey))
        {
            return false;
        }
        int currentTurn = _game.GetTurnCount;
        if (!CanUseAbilityThisTurn(source, CorythosaurusAbilityKey, currentTurn))
        {
            return false;
        }
        if (target == source || !_game.Board.IsCardInPlay(target) || target.GetCardType() != CardType.Dino || _game.Board.GetController(target) != player || !target.HasTrait(Traits.Herbivore))
        {
            return false;
        }
        BiomeType previousBiome = target.GetCurrentBiome();
        if (!Biome.AreAdjacent(previousBiome, destination) || !source.TapCard())
        {
            return false;
        }
        if (!_game.Board.MigrateCardByEffect(target, destination))
        {
            source.UntapCard();
            return false;
        }
        _game.ResolveSuccessfulDinosaurMigration(target, previousBiome, destination);
        MarkAbilityUsedThisTurn(source, CorythosaurusAbilityKey, currentTurn);
        return true;
    }
    public bool UseMaiasaura(PlayerState player, CardInstance source, MaiasauraBenefit benefit)
    {
        if (!CanUseMainPhaseDinosaurAbility(player, source))
        {
            return false;
        }
        if (source.GetCardType() != CardType.Dino || !HasAbilityKey(source, MaiasauraAbilityKey))
        {
            return false;
        }
        if (!Enum.IsDefined(typeof(MaiasauraBenefit), benefit) || !source.TapCard())
        {
            return false;
        }
        int currentTurn = _game.GetTurnCount;
        int expirationTurn = currentTurn + 2;
        foreach (CardInstance recipient in _game.Board.GetCardsControlledBy(player))
        {
            if (!IsMaiasauraRecipient(source, recipient))
            {
                continue;
            }
            bool grantApplied;
            if (benefit == MaiasauraBenefit.KeenEyes)
            {
                grantApplied = recipient.AddTemporaryKeywordModifier(Keywords.KeenEyes, currentTurn, TemporaryStatModifierDuration.StartOfTurn, expirationTurn);
            }
            else
            {
                grantApplied = recipient.AddTemporaryStatModifier(TemporaryStat.Defense, 1, currentTurn, TemporaryStatModifierDuration.StartOfTurn, expirationTurn);
            }
            if (!grantApplied)
            {
                return false;
            }
        }
        return true;
    }
    public bool UseMajungasaurus(PlayerState player, CardInstance source, CardInstance selectedTarpitsCard)
    {
        if (selectedTarpitsCard == null || !CanUseMainPhaseDinosaurAbility(player, source))
        {
            return false;
        }
        if (source.GetCardType() != CardType.Dino || !HasAbilityKey(source, MajungasaurusAbilityKey))
        {
            return false;
        }
        int currentTurn = _game.GetTurnCount;
        if (!CanUseAbilityThisTurn(source, MajungasaurusAbilityKey, currentTurn))
        {
            return false;
        }
        if (selectedTarpitsCard.GetCardType() != CardType.Dino || !selectedTarpitsCard.IsInTarpits())
        {
            return false;
        }
        PlayerState? opponent = _game.GetNonActivePlayer();
        bool selectedFromOwnTarpits = player.Tarpits.Contains(selectedTarpitsCard);
        bool selectedFromOpponentTarpits = opponent != null && opponent.Tarpits.Contains(selectedTarpitsCard);
        if (selectedFromOwnTarpits == selectedFromOpponentTarpits)
        {
            return false;
        }
        PlayerState? tarpitsOwner = opponent;
        if (selectedFromOwnTarpits)
        {
            tarpitsOwner = player;
        }
        if (tarpitsOwner == null)
        {
            return false;
        }
        CardInstance? removedCard = tarpitsOwner.Tarpits.SearchAndRemove(card => card == selectedTarpitsCard);
        if (removedCard == null)
        {
            return false;
        }
        if (!removedCard.SendToExile())
        {
            tarpitsOwner.Tarpits.Push(removedCard);
            return false;
        }
        if (!tarpitsOwner.Exile.Push(removedCard))
        {
            removedCard.SendToTarpits();
            tarpitsOwner.Tarpits.Push(removedCard);
            return false;
        }
        if (!source.ModifyCurrentHealth(2, allowExceedingMax: false))
        {
            return false;
        }
        if (!source.AddTemporaryStatModifier(TemporaryStat.Attack, 1, currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn))
        {
            return false;
        }
        MarkAbilityUsedThisTurn(source, MajungasaurusAbilityKey, currentTurn);
        return true;
    }
    private bool IsMaiasauraRecipient(CardInstance source, CardInstance candidate)
    {
        if (candidate == source || !_game.Board.IsCardInPlay(candidate) || candidate.GetCardType() != CardType.Dino || !candidate.HasTrait(Traits.Herbivore))
        {
            return false;
        }
        BiomeType sourceBiome = source.GetCurrentBiome();
        BiomeType candidateBiome = candidate.GetCurrentBiome();
        return candidateBiome == sourceBiome || Biome.AreAdjacent(candidateBiome, sourceBiome);
    }
    private bool CanUseMainPhaseDinosaurAbility(PlayerState player, CardInstance source)
    {
        if (player == null || source == null)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(source) || _game.IsResponseWindowOpen())
        {
            return false;
        }
        return CanUseDinosaurAbility(player, source);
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
    private bool CanUseAbilityThisTurn(CardInstance card, string abilityKey, int currentTurn)
    {
        (long InstanceID, string AbilityKey) usageKey = (card.GetInstanceID(), abilityKey);
        if (!_lastUsedTurnByAbility.TryGetValue(usageKey, out int lastUsedTurn))
        {
            return true;
        }
        return lastUsedTurn != currentTurn;
    }
    private void MarkAbilityUsedThisTurn(CardInstance card, string abilityKey, int currentTurn)
    {
        _lastUsedTurnByAbility[(card.GetInstanceID(), abilityKey)] = currentTurn;
    }
}
