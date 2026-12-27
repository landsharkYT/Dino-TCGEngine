internal sealed class DinosaurLinkResolver
{
    private const string DimetrodonAbilityKey = "dimetrodon-effect";

    private readonly BoardState _board;
    private readonly Dictionary<CardInstance, CardInstance> _dimetrodonTargets = new Dictionary<CardInstance, CardInstance>();

    public DinosaurLinkResolver(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public bool CanChooseDimetrodonTarget(CardInstance dimetrodon, CardInstance target, BiomeType entryBiome)
    {
        if (dimetrodon == null || target == null || dimetrodon == target)
        {
            return false;
        }
        if (!HasAbilityKey(dimetrodon, DimetrodonAbilityKey))
        {
            return false;
        }
        if (dimetrodon.GetCardType() != CardType.Dino || target.GetCardType() != CardType.Dino)
        {
            return false;
        }
        return _board.IsCardInPlay(target) && target.GetCurrentBiome() == entryBiome;
    }
    public bool AssignDimetrodon(CardInstance dimetrodon, CardInstance target)
    {
        if (dimetrodon == null || !_board.IsCardInPlay(dimetrodon))
        {
            return false;
        }
        if (!CanChooseDimetrodonTarget(dimetrodon, target, dimetrodon.GetCurrentBiome()))
        {
            return false;
        }
        if (!target.AddOngoingTraitGrant(dimetrodon.GetInstanceID(), Traits.Ectotherm))
        {
            return false;
        }
        if (GetDimetrodonTarget(dimetrodon) == target)
        {
            return true;
        }
        ClearDimetrodonAssignment(dimetrodon);
        _dimetrodonTargets[dimetrodon] = target;
        return true;
    }
    public CardInstance? GetDimetrodonTarget(CardInstance dimetrodon)
    {
        if (dimetrodon == null)
        {
            return null;
        }
        _dimetrodonTargets.TryGetValue(dimetrodon, out CardInstance? target);
        return target;
    }
    public IReadOnlyList<CardInstance> InvalidateLinksForMigration(CardInstance migratedCard)
    {
        if (migratedCard == null)
        {
            return Array.Empty<CardInstance>();
        }
        List<CardInstance> dimetrodonsNeedingChoice = new List<CardInstance>();
        foreach (KeyValuePair<CardInstance, CardInstance> assignment in _dimetrodonTargets.ToList())
        {
            CardInstance dimetrodon = assignment.Key;
            CardInstance target = assignment.Value;
            if (dimetrodon != migratedCard && target != migratedCard)
            {
                continue;
            }
            ClearDimetrodonAssignment(dimetrodon);
            if (_board.IsCardInPlay(dimetrodon))
            {
                dimetrodonsNeedingChoice.Add(dimetrodon);
            }
        }
        return dimetrodonsNeedingChoice;
    }
    public IReadOnlyList<CardInstance> InvalidateLinksForLeavingPlay(CardInstance leavingCard)
    {
        if (leavingCard == null)
        {
            return Array.Empty<CardInstance>();
        }
        List<CardInstance> dimetrodonsNeedingChoice = new List<CardInstance>();
        foreach (KeyValuePair<CardInstance, CardInstance> assignment in _dimetrodonTargets.ToList())
        {
            CardInstance dimetrodon = assignment.Key;
            CardInstance target = assignment.Value;
            if (dimetrodon != leavingCard && target != leavingCard)
            {
                continue;
            }
            ClearDimetrodonAssignment(dimetrodon);
            if (dimetrodon != leavingCard && _board.IsCardInPlay(dimetrodon))
            {
                dimetrodonsNeedingChoice.Add(dimetrodon);
            }
        }
        return dimetrodonsNeedingChoice;
    }
    public IReadOnlyList<CardInstance> GetValidDimetrodonTargets(CardInstance dimetrodon)
    {
        if (dimetrodon == null || !_board.IsCardInPlay(dimetrodon))
        {
            return Array.Empty<CardInstance>();
        }
        return _board.GetCardsInBiome(dimetrodon.GetCurrentBiome())
            .Where(card => card != dimetrodon && card.GetCardType() == CardType.Dino)
            .ToList()
            .AsReadOnly();
    }
    private void ClearDimetrodonAssignment(CardInstance dimetrodon)
    {
        if (!_dimetrodonTargets.Remove(dimetrodon, out CardInstance? oldTarget))
        {
            return;
        }
        oldTarget.RemoveOngoingTraitGrant(dimetrodon.GetInstanceID(), Traits.Ectotherm);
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
}
