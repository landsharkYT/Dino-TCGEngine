internal sealed class DinosaurMigrationAbilityResolver
{
    private const string HibbertopterusAbilityKey = "hibbertopterus-scouleri-effect";
    private const string IchthyovenatorAbilityKey = "ichthyovenator-effect";
    private const string MetriacanthosaurusAbilityKey = "metriacanthosaurus-effect";
    private const string NigersaurusAbilityKey = "nigersaurus-effect";
    private const string PelagornisAbilityKey = "pelagornis-effect";
    private const string SinoceratopsAbilityKey = "sinoceratops-effect";

    private readonly BoardState _board;
    private readonly Dictionary<(long InstanceID, string AbilityKey), int> _lastUsedTurnByAbility = new();

    public DinosaurMigrationAbilityResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public bool HasFreeWetlandsMigration(CardInstance dinosaur, BiomeType destination)
    {
        if (dinosaur == null || destination != BiomeType.Wetlands)
        {
            return false;
        }
        if (!_board.IsCardInPlay(dinosaur))
        {
            return false;
        }
        return HasAbilityKey(dinosaur, PelagornisAbilityKey);
    }
    public void ResolveSuccessfulMigration(CardInstance dinosaur, BiomeType previousBiome, BiomeType destinationBiome, int currentTurn)
    {
        if (dinosaur == null || currentTurn < 0 || previousBiome == destinationBiome)
        {
            return;
        }
        if (!_board.IsCardInPlay(dinosaur) || dinosaur.GetCardType() != CardType.Dino)
        {
            return;
        }
        PlayerState? controller = _board.GetController(dinosaur);
        if (controller == null)
        {
            return;
        }
        if (HasAbilityKey(dinosaur, MetriacanthosaurusAbilityKey))
        {
            AddTemporaryAttack(dinosaur, 2, currentTurn);
        }
        if (HasAbilityKey(dinosaur, NigersaurusAbilityKey) && CanUseAbilityThisTurn(dinosaur, NigersaurusAbilityKey, currentTurn))
        {
            if (controller.AddBiomass(1))
            {
                MarkAbilityUsedThisTurn(dinosaur, NigersaurusAbilityKey, currentTurn);
            }
        }
        if (HasAbilityKey(dinosaur, PelagornisAbilityKey))
        {
            AddTemporaryAttack(dinosaur, 1, currentTurn);
        }
        if (HasAbilityKey(dinosaur, SinoceratopsAbilityKey) && CanUseAbilityThisTurn(dinosaur, SinoceratopsAbilityKey, currentTurn))
        {
            if (AddTemporaryAttack(dinosaur, 1, currentTurn))
            {
                MarkAbilityUsedThisTurn(dinosaur, SinoceratopsAbilityKey, currentTurn);
            }
        }
        if (HasAbilityKey(dinosaur, HibbertopterusAbilityKey))
        {
            DamageSmallEnemiesInBiome(dinosaur, controller, destinationBiome);
        }
        if (HasAbilityKey(dinosaur, IchthyovenatorAbilityKey))
        {
            ReduceEnemyAttackInBiome(controller, destinationBiome, currentTurn);
        }
    }
    private bool AddTemporaryAttack(CardInstance dinosaur, int amount, int currentTurn)
    {
        return dinosaur.AddTemporaryStatModifier(TemporaryStat.Attack, amount, currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn);
    }
    private void DamageSmallEnemiesInBiome(CardInstance source, PlayerState sourceController, BiomeType destinationBiome)
    {
        List<CardInstance> dinosaursInBiome = _board.GetCardsInBiome(destinationBiome);
        foreach (CardInstance target in dinosaursInBiome)
        {
            if (target == source || target.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (_board.GetController(target) == sourceController)
            {
                continue;
            }
            if (target.GetCurrentSize() > 2)
            {
                continue;
            }
            if (!target.ModifyCurrentHealthWithoutDeathResolution(-1, false))
            {
                continue;
            }
            if (target.GetCurrentHealth() <= 0)
            {
                _board.ResolveLethalCard(target);
            }
        }
    }
    private void ReduceEnemyAttackInBiome(PlayerState sourceController, BiomeType destinationBiome, int currentTurn)
    {
        List<CardInstance> dinosaursInBiome = _board.GetCardsInBiome(destinationBiome);
        foreach (CardInstance target in dinosaursInBiome)
        {
            if (target.GetCardType() != CardType.Dino)
            {
                continue;
            }
            if (_board.GetController(target) == sourceController)
            {
                continue;
            }
            target.AddTemporaryStatModifier(TemporaryStat.Attack, -1, currentTurn, TemporaryStatModifierDuration.EndOfTurn, currentTurn);
        }
    }
    private bool CanUseAbilityThisTurn(CardInstance dinosaur, string abilityKey, int currentTurn)
    {
        (long InstanceID, string AbilityKey) usageKey = (dinosaur.GetInstanceID(), abilityKey);
        if (!_lastUsedTurnByAbility.TryGetValue(usageKey, out int lastUsedTurn))
        {
            return true;
        }
        return lastUsedTurn != currentTurn;
    }
    private void MarkAbilityUsedThisTurn(CardInstance dinosaur, string abilityKey, int currentTurn)
    {
        (long InstanceID, string AbilityKey) usageKey = (dinosaur.GetInstanceID(), abilityKey);
        _lastUsedTurnByAbility[usageKey] = currentTurn;
    }
    private bool HasAbilityKey(CardInstance dinosaur, string abilityKey)
    {
        foreach (string currentAbilityKey in dinosaur.GetCurrentAbilityKeys())
        {
            if (string.Equals(currentAbilityKey, abilityKey, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
