public sealed class DinosaurPlayCostCalculator
{
    private const string CarnotaurusAbilityKey = "carnotaurus-effect";
    private const string MegalodonAbilityKey = "megalodon-effect";

    private readonly BoardState _board;

    public DinosaurPlayCostCalculator(BoardState board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }
    public int GetEffectivePlayCost(PlayerState player, CardInstance card)
    {
        if (player == null || card == null)
        {
            return -1;
        }
        int baseCost = card.GetCurrentBiomassCost();
        if (baseCost < 0)
        {
            return -1;
        }
        if (card.GetCardType() != CardType.Dino)
        {
            return baseCost;
        }
        int discount = 0;
        int minimumCost = 0;

        if (HasAbilityKey(card, CarnotaurusAbilityKey))
        {
            discount += player.Tarpits.Size() / 2;
            minimumCost = Math.Max(minimumCost, 3);
        }
        if (HasAbilityKey(card, MegalodonAbilityKey))
        {
            discount += CountQualifyingEnemyDinosaurs(player);
            minimumCost = Math.Max(minimumCost, 5);
        }
        return Math.Min(baseCost, Math.Max(minimumCost, baseCost - discount));
    }
    private int CountQualifyingEnemyDinosaurs(PlayerState player)
    {
        int count = 0;

        foreach (CardInstance dinosaur in _board.CardsInPlay)
        {
            if (dinosaur.GetCardType() != CardType.Dino)
            {
                continue;
            }
            PlayerState? controller = _board.GetController(dinosaur);
            if (controller == null || controller == player)
            {
                continue;
            }
            bool belowMaximumHealth = dinosaur.GetCurrentHealth() < dinosaur.GetMaxHealth();
            bool isBleeding = dinosaur.HasCounter(Counters.Bleed.Name);
            if (belowMaximumHealth || isBleeding)
            {
                count++;
            }
        }
        return count;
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
