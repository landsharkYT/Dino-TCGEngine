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
        if (target == null || !CanUseDinosaurAbility(player, source))
        {
            return false;
        }
        if (target.GetCardType() != CardType.Dino || _game.Board.GetController(target) != player)
        {
            return false;
        }
        if (!_game.Board.IsCardInPlay(source) || !_game.Board.IsCardInPlay(target))
        {
            return false;
        }
        int repairLevel = source.GetKeywordLevel(Keywords.Repair.Name);
        if (repairLevel <= 0 || source.GetCurrentBiome() != target.GetCurrentBiome())
        {
            return false;
        }
        RepairActivatedEffect effect = new RepairActivatedEffect(source, player, target, repairLevel);
        return _game.AddPendingEffect(effect, player);
    }
    public bool UseRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        if (!CanUseDinosaurAbility(player, card) || !_game.Board.CanMigrateWithRunner(player, card, destination))
        {
            return false;
        }
        if (!card.CanPayTapCostOnTurn(_game.GetTurnCount))
        {
            return false;
        }
        if (!card.BeginRunnerActivation(destination))
        {
            return false;
        }
        RunnerActivatedEffect effect = new RunnerActivatedEffect(card, player, destination);
        if (!_game.AddPendingEffect(effect, player))
        {
            card.CancelRunnerActivation();
            return false;
        }
        return true;
    }
    public bool UseScavenge(PlayerState player, CardInstance source, CardInstance target)
    {
        if (target == null || !CanUseMainPhaseDinosaurAbility(player, source))
        {
            return false;
        }
        if (!player.Tarpits.Contains(target) || !target.IsInTarpits() || target.IsHatchling())
        {
            return false;
        }
        if (!source.BeginScavengeActivation())
        {
            return false;
        }
        CardInstance? removedCard = player.Tarpits.SearchAndRemove(card => card == target);
        if (removedCard == null)
        {
            source.CancelScavengeActivation();
            return false;
        }
        if (!removedCard.SendToExile())
        {
            player.Tarpits.Push(removedCard);
            source.CancelScavengeActivation();
            return false;
        }
        if (!player.Exile.Push(removedCard))
        {
            removedCard.SendToTarpits();
            player.Tarpits.Push(removedCard);
            source.CancelScavengeActivation();
            return false;
        }
        ScavengeActivatedEffect effect = new ScavengeActivatedEffect(source, player);
        if (!_game.AddPendingEffect(effect, player))
        {
            player.Exile.Remove(removedCard);
            removedCard.SendToTarpits();
            player.Tarpits.Push(removedCard);
            source.CancelScavengeActivation();
            return false;
        }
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
        ArchelonActivatedEffect effect = new ArchelonActivatedEffect(source, player, currentTurn);
        if (!_game.AddPendingEffect(effect, player))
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
        int bonus = _game.Board.GetBoneCollectorBonus(source);
        OviraptorActivatedEffect effect = new OviraptorActivatedEffect(source, player, target, bonus, currentTurn);
        if (!_game.AddPendingEffect(effect, player))
        {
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
        if (!source.CanPayTapCostOnTurn(_game.GetTurnCount) || !source.TapCard())
        {
            return false;
        }
        if (!player.SpendBiomass(2))
        {
            source.UntapCard();
            return false;
        }
        DilophosaurusActivatedEffect effect = new DilophosaurusActivatedEffect(source, player, target);
        if (!_game.AddPendingEffect(effect, player))
        {
            player.AddBiomass(2);
            source.UntapCard();
            return false;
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
        if (!Biome.AreAdjacent(target.GetCurrentBiome(), destination) || !_game.Board.CanMigrateIntoBiome(target, destination))
        {
            return false;
        }
        if (!source.CanPayTapCostOnTurn(_game.GetTurnCount) || !source.TapCard())
        {
            return false;
        }
        CorythosaurusActivatedEffect effect = new CorythosaurusActivatedEffect(source, player, target, destination);
        if (!_game.AddPendingEffect(effect, player))
        {
            source.UntapCard();
            return false;
        }
        MarkAbilityUsedThisTurn(source, CorythosaurusAbilityKey, currentTurn);
        return true;
    }
    public bool UseMaiasaura(PlayerState player, CardInstance source, MaiasauraBenefit benefit)
    {
        if (!CanUseMainPhaseDinosaurAbility(player, source))
        {
            return false;
        }
        if (source.GetCardType() != CardType.Dino || !HasAbilityKey(source, MaiasauraAbilityKey) || !Enum.IsDefined(typeof(MaiasauraBenefit), benefit))
        {
            return false;
        }
        if (!source.CanPayTapCostOnTurn(_game.GetTurnCount) || !source.TapCard())
        {
            return false;
        }
        MaiasauraActivatedEffect effect = new MaiasauraActivatedEffect(source, player, benefit, _game.GetTurnCount);
        if (!_game.AddPendingEffect(effect, player))
        {
            source.UntapCard();
            return false;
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
        bool inOwnTarpits = player.Tarpits.Contains(selectedTarpitsCard);
        bool inOpponentTarpits = opponent != null && opponent.Tarpits.Contains(selectedTarpitsCard);
        if (inOwnTarpits == inOpponentTarpits)
        {
            return false;
        }
        MajungasaurusActivatedEffect effect = new MajungasaurusActivatedEffect(source, player, selectedTarpitsCard, currentTurn);
        if (!_game.AddPendingEffect(effect, player))
        {
            return false;
        }
        MarkAbilityUsedThisTurn(source, MajungasaurusAbilityKey, currentTurn);
        return true;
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
