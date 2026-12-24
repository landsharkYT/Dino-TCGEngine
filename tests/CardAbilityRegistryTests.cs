using Xunit;

public sealed class CardAbilityRegistryTests
{
    private static readonly Guid CardID = TestCardIDs.FromInt(62001);

    private static CardAbilityMapping Mapping(Guid cardID, params string[] abilityKeys)
    {
        return new CardAbilityMapping
        {
            CardID = cardID,
            AbilityKeys = abilityKeys
        };
    }

    [Fact]
    public void EmptyCardGuidIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(Guid.Empty, "repair") }));
    }

    [Fact]
    public void DuplicateCardMappingIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new CardAbilityRegistry(
            new[] { "repair" },
            new[]
            {
                Mapping(CardID, "repair"),
                Mapping(CardID, "repair")
            }));
    }

    [Fact]
    public void EmptyAbilityKeyIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(CardID, " ") }));
    }

    [Fact]
    public void UnregisteredAbilityIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(CardID, "runner") }));
    }

    [Fact]
    public void DuplicateAbilityOnOneCardIsRejectedCaseInsensitively()
    {
        Assert.Throws<ArgumentException>(() => new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(CardID, "repair", "REPAIR") }));
    }

    [Fact]
    public void RegisteredAbilitiesCanBeLookedUpByCardGuid()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair", "runner" },
            new[] { Mapping(CardID, "repair", "runner") });

        Assert.True(registry.TryGetAbilities(CardID, out var abilities));
        Assert.Equal(new[] { "repair", "runner" }, abilities);
    }

    [Fact]
    public void UnknownCardReturnsNoAbilities()
    {
        var registry = new CardAbilityRegistry(
            new[] { "repair" },
            new[] { Mapping(CardID, "repair") });

        Assert.False(registry.TryGetAbilities(TestCardIDs.FromInt(62002), out var abilities));
        Assert.Empty(abilities);
        Assert.False(registry.HasAbility(TestCardIDs.FromInt(62002), "repair"));
    }

    [Fact]
    public void AbilityLookupIsCaseInsensitive()
    {
        var registry = new CardAbilityRegistry(
            new[] { "Repair" },
            new[] { Mapping(CardID, "repair") });

        Assert.True(registry.HasAbility(CardID, "REPAIR"));
        Assert.True(registry.HasAbility(CardID, " Repair "));
    }
}
