using Xunit;

public sealed class PlagueOfGigatitanTests
{
    [Fact]
    public void PlayingPlagueSummonsOneGigatitanInEachBiome()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance plague = PlayPlague(game, fixture.Active);

        Assert.Same(plague, game.Board.CurrentPhenomenon);
        Assert.Same(fixture.Active, game.Board.GetController(plague));
        CardInstance[] tokens = GetTokens(game);
        Assert.Equal(4, tokens.Length);
        Assert.Equal(4, tokens.Select(token => token.GetInstanceID()).Distinct().Count());
        Assert.Equal(new[] { BiomeType.Tundra, BiomeType.Wetlands, BiomeType.Plains, BiomeType.Scorched_Earth }, tokens.Select(token => token.GetCurrentBiome()).OrderBy(biome => biome));
        Assert.All(tokens, token =>
        {
            Assert.Equal("Gigatitan", token.GetCardName());
            Assert.Same(fixture.Active, game.Board.GetController(token));
            Assert.False(token.IsHatchling());
            Assert.Equal(1, token.GetMaxHealth());
            Assert.Equal(1, token.GetCurrentHealth());
            Assert.Equal(2, token.GetPrintedAttack());
            Assert.Equal(2, token.GetCurrentAttack());
            Assert.Equal(0, token.GetCurrentDefense());
            Assert.Equal(1, token.GetCurrentSize());
            Assert.Equal(0, token.GetCurrentBiomassCost());
            Assert.Equal((int)TribeType.Arthropods, token.GetTribeID());
            Assert.Equal(new[] { Traits.Carnivore, Traits.Ectotherm, Traits.Flying }, token.GetCurrentTraits());
            Assert.Empty(token.GetCurrentKeywords());
            Assert.False(token.IsTapped());
            Assert.True(token.IsSummoningSickOnTurn(game.GetTurnCount));
            Assert.False(token.CanAttackOnTurn(game.GetTurnCount));
            Assert.False(token.CanPayTapCostOnTurn(game.GetTurnCount));
        });
    }
    [Fact]
    public void PlagueReducesOpposingAttackUntilTurnEndAndLeavesTokensInPlay()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance friendly = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, fixture.Active, BiomeType.Tundra, attack: 3);
        CardInstance enemy = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, fixture.Opponent, BiomeType.Plains, attack: 4);
        CardInstance enemyWithNoAttack = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, fixture.Opponent, BiomeType.Wetlands, attack: 0);

        PlayPlague(game, fixture.Active);
        CardInstance[] tokens = GetTokens(game);

        Assert.Equal(3, friendly.GetCurrentAttack());
        Assert.Equal(3, enemy.GetCurrentAttack());
        Assert.Equal(0, enemyWithNoAttack.GetCurrentAttack());

        GameTestSetup.CloseEmptyResponseWindow(game);
        GameTestSetup.AdvanceEmptyTurns(game, game.GetTurnCount + 1);

        Assert.Equal(4, enemy.GetCurrentAttack());
        Assert.Equal(0, enemyWithNoAttack.GetCurrentAttack());
        Assert.Equal(tokens, GetTokens(game));
    }
    [Fact]
    public void PlaguePenalizesOnlyOpponentsAlreadyInPlayAtResolution()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance existingEnemy = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, fixture.Opponent, BiomeType.Plains, attack: 3);
        CardInstance prowler = AdaptationAbilityTestFixtures.CreateDinosaur(AdaptationAbilityTestFixtures.NextInstanceId(), attack: 3, keywords: new[] { Keywords.Prowler });
        GameEngineCliHarness.InHand(fixture.Opponent, prowler);
        int currentTurn = game.GetTurnCount;

        CardInstance plague = PlayPlague(game, fixture.Active);
        Assert.Same(fixture.Opponent, game.GetPriorityPlayer());
        Assert.True(game.PlayCard(fixture.Opponent, prowler, BiomeType.Plains));

        Assert.Equal(currentTurn, game.GetTurnCount);
        Assert.Same(plague, game.Board.CurrentPhenomenon);
        Assert.True(prowler.IsInPlay());
        Assert.Equal(2, existingEnemy.GetCurrentAttack());
        Assert.Equal(3, prowler.GetCurrentAttack());
    }
    [Fact]
    public void ReplacingPlagueKeepsItsExistingTokens()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance plague = PlayPlague(game, fixture.Active);
        CardInstance[] tokens = GetTokens(game);
        GameTestSetup.CloseEmptyResponseWindow(game);
        CardInstance replacement = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Effect(CardType.Phenomenon));

        Assert.True(game.PlayCard(fixture.Active, replacement, BiomeType.None));

        Assert.Same(replacement, game.Board.CurrentPhenomenon);
        Assert.Contains(plague, fixture.Active.Tarpits.GetCards());
        Assert.Equal(4, tokens.Length);
        Assert.Equal(tokens, GetTokens(game));
    }
    [Fact]
    public void UnrelatedPhenomenonDoesNotSummonGigatitan()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance phenomenon = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Effect(CardType.Phenomenon));

        Assert.True(game.PlayCard(fixture.Active, phenomenon, BiomeType.None));

        Assert.Same(phenomenon, game.Board.CurrentPhenomenon);
        Assert.Empty(GetTokens(game));
    }
    [Fact]
    public void GigatitanDeathTriggersArchimylacrisWithoutEnteringTarpits()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        GameInstance game = fixture.Game;
        CardInstance nearbyHost = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, fixture.Opponent, BiomeType.Plains);
        CardInstance attachment = AdaptationAbilityTestFixtures.Attach(game, fixture.Opponent, nearbyHost, "archimylacris-effect");
        PlayPlague(game, fixture.Active);
        CardInstance token = Assert.Single(GetTokens(game), card => card.GetCurrentBiome() == BiomeType.Plains);
        Assert.True(token.AddKeyword(Keywords.Decompose.Name, 1));
        long id = AdaptationAbilityTestFixtures.NextInstanceId();
        EffectCardData data = new("Meganeura", TestCardIDs.FromInt((int)id), 0, -1, CardType.Instant)
        {
            AbilityKeys = new[] { "meganeura-effect" },
            Traits = new[] { Traits.Swarm }
        };
        CardInstance instant = GameEngineCliHarness.InHand(fixture.Opponent, new CardInstance(data, id));
        int activeBiomass = fixture.Active.GetCurrentBiomass();
        int opponentBiomass = fixture.Opponent.GetCurrentBiomass();

        Assert.True(game.PlayMappedInstant(fixture.Opponent, instant, token));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(token.IsGone());
        Assert.Null(game.Board.GetController(token));
        Assert.DoesNotContain(token, fixture.Active.Tarpits.GetCards());
        Assert.Equal(activeBiomass, fixture.Active.GetCurrentBiomass());
        Assert.Equal(3, GetTokens(game).Length);
        Assert.Equal(attachment.GetInstanceID(), Assert.Single(game.GetPendingEffectViews()).SourceInstanceId);
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(opponentBiomass + 1, fixture.Opponent.GetCurrentBiomass());
    }
    private static CardInstance PlayPlague(GameInstance game, PlayerState player)
    {
        long id = AdaptationAbilityTestFixtures.NextInstanceId();
        EffectCardData data = new("Plague of Gigatitan", TestCardIDs.FromInt((int)id), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { BuiltInPhenomenonEffectRegistry.PlagueOfGigatitanAbilityKey }
        };
        CardInstance plague = GameEngineCliHarness.InHand(player, new CardInstance(data, id));
        Assert.True(game.PlayCard(player, plague, BiomeType.None));
        return plague;
    }
    private static CardInstance[] GetTokens(GameInstance game)
    {
        return game.Board.GetCardsInPlay().Where(card => card.IsToken()).OrderBy(card => card.GetInstanceID()).ToArray();
    }
}
