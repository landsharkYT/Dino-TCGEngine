public static class Hatchling
{
    public static CardInstance Create(CardInstance parent, long instanceID)
    {
        ArgumentNullException.ThrowIfNull(parent);
        if (!parent.IsInPlay())
        {
            throw new InvalidOperationException("A Hatchling parent must be in play");
        }
        // Collect the parent's diet traits so the Hatchling inherits only its diet, not its other traits.
        List<string> dietTraits = parent.GetCurrentTraits().Where(trait => trait == Traits.Carnivore || trait == Traits.Herbivore || trait == Traits.Omnivore).ToList();
        if(dietTraits.Count != 1)
        {
            throw new InvalidOperationException("A Hatchling parent must have exactly one diet trait");
        }
        // Create the Hatchling's synthetic card data: 1 HP, 1 ATK, 0 DEF, Size 1, no cost, no ability, no species, and only the inherited diet.
        DinoCardData hatchlingData = new DinoCardData("Hatchling", Guid.Empty, 0, 1, 1, 0, 1, -1, null, -1, dietTraits, new List<KeywordType>());
        return new CardInstance(hatchlingData, instanceID, true);
    }
}