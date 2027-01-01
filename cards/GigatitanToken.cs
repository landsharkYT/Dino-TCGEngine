public static class GigatitanToken
{
    public static CardInstance Create(long instanceID)
    {
        List<string> traits = new List<string> { Traits.Carnivore, Traits.Ectotherm, Traits.Flying };
        DinoCardData data = new DinoCardData("Gigatitan", Guid.Empty, 0, 1, 2, 0, 1, -1, null, (int)TribeType.Arthropods, traits, new List<KeywordType>());

        return new CardInstance(data, instanceID, isToken: true);
    }
}
