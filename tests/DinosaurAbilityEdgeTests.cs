using Xunit;

public sealed class DinosaurAbilityEdgeTests
{
    [Fact]
    public void TwoTundraYutyrannusAurasStackAndInactiveSourcesStopContributing()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        PlayerState opponent = new PlayerState(new Deck());
        CardInstance first = Place(board, owner, BiomeType.Tundra, abilities: new[] { "yutyrannus-effect" });
        CardInstance second = Place(board, owner, BiomeType.Tundra, abilities: new[] { "yutyrannus-effect" });
        CardInstance outside = Place(board, owner, BiomeType.Plains, abilities: new[] { "yutyrannus-effect" });
        CardInstance ally = Place(board, owner, BiomeType.Wetlands);
        CardInstance enemy = Place(board, opponent, BiomeType.Tundra);

        Assert.Equal(4, board.GetEffectiveDefense(ally));
        Assert.Equal(4, board.GetEffectiveDefense(first));
        Assert.Equal(4, board.GetEffectiveDefense(outside));
        Assert.Equal(2, board.GetEffectiveDefense(enemy));
        Assert.Equal(5, board.GetEffectiveAttack(first));
        Assert.Equal(3, board.GetEffectiveAttack(outside));

        Assert.True(board.MigrateCardByEffect(first, BiomeType.Wetlands));
        Assert.Equal(3, board.GetEffectiveDefense(ally));
        Assert.Equal(3, board.GetEffectiveAttack(first));
        Assert.True(board.SendCardToTarpits(second));
        Assert.Equal(2, board.GetEffectiveDefense(ally));
        Assert.Equal(2, board.GetEffectiveDefense(outside));
    }
    [Fact]
    public void CamarasaurusBonusTracksItsHerdCompanionAndRequiresItsAbilityKey()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance source = Place(board, owner, BiomeType.Tundra, abilities: new[] { "camarasaurus-effect" });
        CardInstance noKey = Place(board, owner, BiomeType.Tundra);
        CardInstance herd = Place(board, owner, BiomeType.Tundra, keywords: new[] { Keywords.Herd });

        Assert.Equal(3, board.GetEffectiveDefense(source));
        Assert.Equal(2, board.GetEffectiveDefense(noKey));
        Assert.True(board.MigrateCardByEffect(herd, BiomeType.Wetlands));
        Assert.Equal(2, board.GetEffectiveDefense(source));
        Assert.True(board.MigrateCardByEffect(herd, BiomeType.Tundra));
        Assert.Equal(3, board.GetEffectiveDefense(source));
        Assert.True(board.SendCardToTarpits(source));
        Assert.Equal(2, board.GetEffectiveDefense(source));
        Assert.Equal(2, board.GetEffectiveDefense(noKey));
    }
    [Fact]
    public void ParasaurolophusAuraUpdatesWhenItsSourceMigratesOrLeavesPlay()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance source = Place(board, owner, BiomeType.Tundra, abilities: new[] { "parasaurolophus-effect" }, keywords: new[] { Keywords.Herd });
        Place(board, owner, BiomeType.Tundra, keywords: new[] { Keywords.Herd });
        CardInstance herbivore = Place(board, owner, BiomeType.Wetlands, traits: new[] { Traits.Herbivore });
        CardInstance noDiet = Place(board, owner, BiomeType.Wetlands);

        Assert.Equal(3, board.GetEffectiveDefense(herbivore));
        Assert.Equal(2, board.GetEffectiveDefense(noDiet));
        Assert.True(board.MigrateCardByEffect(source, BiomeType.Wetlands));
        Assert.Equal(2, board.GetEffectiveDefense(herbivore));
        Assert.True(board.MigrateCardByEffect(source, BiomeType.Tundra));
        Assert.Equal(3, board.GetEffectiveDefense(herbivore));
        Assert.True(board.SendCardToTarpits(source));
        Assert.Equal(2, board.GetEffectiveDefense(herbivore));
    }
    [Fact]
    public void RejectedMigrationDoesNotTriggerAttackBiomassOrDestinationDamage()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance source = Place(game.Board, active, BiomeType.Tundra,
            abilities: new[] { "metriacanthosaurus-effect",
                "nigersaurus-effect", "hibbertopterus-scouleri-effect" });
        CardInstance enemy = Place(game.Board, opponent, BiomeType.Wetlands);
        Assert.True(active.AddBiomass(2));
        int before = active.GetCurrentBiomass();

        Assert.False(game.CardEffects.MigrateCard(source, BiomeType.Scorched_Earth));
        Assert.False(game.MigrateCard(active, source, BiomeType.Plains));

        Assert.Equal(BiomeType.Tundra, source.GetCurrentBiome());
        Assert.Equal(3, source.GetCurrentAttack());
        Assert.Equal(before, active.GetCurrentBiomass());
        Assert.Equal(5, enemy.GetCurrentHealth());
    }
    [Fact]
    public void DesperateMigrationRunsEachSuccessfulDinosaurAbilityOnce()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance source = Place(game.Board, active, BiomeType.Tundra,
            abilities: new[] { "metriacanthosaurus-effect",
                "nigersaurus-effect", "hibbertopterus-scouleri-effect",
                "ichthyovenator-effect" });
        CardInstance enemy = Place(game.Board, opponent, BiomeType.Wetlands);
        CardInstance instant = AddInstant(active, "Desperate Migration", "desperate-migration-effect", 2);
        Assert.True(active.AddBiomass(5));

        Assert.True(game.OpenResponseWindow(active));
        Assert.True(game.PlayMappedInstant(active, instant,
            migrationChoices: new[]
            {
                new DinosaurMigrationChoice(source, BiomeType.Wetlands)
            }));
        Assert.Equal(3, source.GetCurrentAttack());
        Assert.Equal(5, enemy.GetCurrentHealth());
        Assert.Equal(3, active.GetCurrentBiomass());

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(BiomeType.Wetlands, source.GetCurrentBiome());
        Assert.Equal(5, source.GetCurrentAttack());
        Assert.Equal(4, enemy.GetCurrentHealth());
        Assert.Equal(2, enemy.GetCurrentAttack());
        Assert.Equal(4, active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.PassPriority(active));
        Assert.Equal(5, source.GetCurrentAttack());
        Assert.Equal(4, enemy.GetCurrentHealth());
        Assert.Equal(4, active.GetCurrentBiomass());
    }
    [Fact]
    public void EvasiveMigrationBenefitsTheMovedOpponentsController()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState caster, out PlayerState movedController);
        CardInstance moved = Place(game.Board, movedController, BiomeType.Tundra, abilities: new[] { "nigersaurus-effect", "ichthyovenator-effect" });
        CardInstance casterDinosaur = Place(game.Board, caster, BiomeType.Wetlands);
        CardInstance movedAlly = Place(game.Board, movedController, BiomeType.Wetlands);
        CardInstance reinforce = AddInstant(movedController, "Reinforce", "reinforce-effect", 2);
        CardInstance evasive = AddInstant(caster, "Evasive Maneuver", "evasive-maneuver-effect", 2);
        Assert.True(moved.ApplyArmorDamage(1));
        Assert.True(movedController.AddBiomass(2));
        Assert.True(caster.AddBiomass(2));

        Assert.True(game.OpenResponseWindow(movedController));
        Assert.True(game.PlayMappedInstant(movedController, reinforce, moved));
        Assert.Same(caster, game.GetPriorityPlayer());
        Assert.True(game.PlayMappedInstant(caster, evasive, moved, selectedBiome: BiomeType.Wetlands));

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(BiomeType.Wetlands, moved.GetCurrentBiome());
        Assert.Equal(1, movedController.GetCurrentBiomass());
        Assert.Equal(0, caster.GetCurrentBiomass());
        Assert.Equal(2, casterDinosaur.GetCurrentAttack());
        Assert.Equal(3, movedAlly.GetCurrentAttack());
        Assert.True(game.HasPendingEffects());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(CardZones.Tarpits, reinforce.GetCurrentZoneName());
        Assert.Equal(2, moved.GetCurrentDefense());
        Assert.Equal(1, movedController.GetCurrentBiomass());
        Assert.Equal(2, casterDinosaur.GetCurrentAttack());
    }
    [Fact]
    public void PelagornisFreeWetlandsMoveConsumesItsNormalMigration()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance pelagornis = Place(game.Board, active, BiomeType.Tundra, abilities: new[] { "pelagornis-effect" });
        Assert.True(active.AddBiomass(1));

        Assert.True(game.MigrateCard(active, pelagornis, BiomeType.Wetlands));
        Assert.Equal(1, active.GetCurrentBiomass());
        Assert.Equal(4, pelagornis.GetCurrentAttack());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.MigrateCard(active, pelagornis, BiomeType.Tundra));
        Assert.Equal(1, active.GetCurrentBiomass());
        Assert.Equal(BiomeType.Wetlands, pelagornis.GetCurrentBiome());
        Assert.Equal(4, pelagornis.GetCurrentAttack());
    }
    [Fact]
    public void PelagornisEffectAndRunnerMovesDoNotDiscountLaterLandMigration()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _, startingTurn: 2);
        CardInstance effectMover = Place(game.Board, active, BiomeType.Tundra, abilities: new[] { "pelagornis-effect" });
        CardInstance runner = Place(game.Board, active, BiomeType.Plains, abilities: new[] { "pelagornis-effect" }, keywords: new[] { Keywords.Runner });
        Assert.False(runner.IsTapped());
        Assert.True(active.AddBiomass(2));

        Assert.True(game.CardEffects.MigrateCard(effectMover, BiomeType.Wetlands));
        Assert.True(game.UseRunner(active, runner, BiomeType.Wetlands));
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(2, active.GetCurrentBiomass());
        Assert.True(game.MigrateCard(active, effectMover, BiomeType.Plains));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.MigrateCard(active, runner, BiomeType.Plains));
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(5, effectMover.GetCurrentAttack());
        Assert.Equal(5, runner.GetCurrentAttack());
    }
    [Fact]
    public void HibbertopterusLethalMigrationDamageAllowsRegeneration()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance source = Place(game.Board, active, BiomeType.Tundra, abilities: new[] { "hibbertopterus-scouleri-effect" });
        CardInstance target = Place(game.Board, opponent, BiomeType.Wetlands, keywords: new[] { Keywords.Regeneration });
        Assert.False(target.IsTapped());
        Assert.True(target.ModifyCurrentHealthWithoutDeathResolution(-4, false));
        Assert.True(opponent.AddBiomass(2));

        Assert.True(game.CardEffects.MigrateCard(source, BiomeType.Wetlands));

        Assert.True(game.Board.IsCardInPlay(target));
        Assert.Equal(CardZones.InPlay, target.GetCurrentZoneName());
        Assert.Equal(5, target.GetCurrentHealth());
        Assert.True(target.IsTapped());
        Assert.Equal(0, opponent.GetCurrentBiomass());
        Assert.Empty(opponent.Tarpits.GetCards());
    }
    [Fact]
    public void HibbertopterusMigrationDamageDoesNotTriggerDeathThroes()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance source = Place(game.Board, active, BiomeType.Tundra, abilities: new[] { "hibbertopterus-scouleri-effect" });
        CardInstance target = Place(game.Board, opponent, BiomeType.Wetlands, keywords: new[] { Keywords.DeathThroes });
        Assert.True(target.ModifyCurrentHealthWithoutDeathResolution(-4, false));

        Assert.True(game.CardEffects.MigrateCard(source, BiomeType.Wetlands));

        Assert.Equal(CardZones.Tarpits, target.GetCurrentZoneName());
        Assert.Null(game.Board.GetController(target));
        Assert.False(game.Board.IsCardInPlay(target));
        Assert.Contains(target, opponent.Tarpits.GetCards());
        Assert.Equal(5, source.GetCurrentHealth());
        Assert.True(game.Board.IsCardInPlay(source));
    }
    [Fact]
    public void IchthyovenatorPenaltiesStackOnRepeatedMovesAndExpireAtCleanup()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance source = Place(game.Board, active, BiomeType.Tundra, abilities: new[] { "ichthyovenator-effect" });
        CardInstance enemy = Place(game.Board, opponent, BiomeType.Wetlands);

        Assert.True(game.CardEffects.MigrateCard(source, BiomeType.Wetlands));
        Assert.Equal(2, enemy.GetCurrentAttack());
        Assert.True(game.CardEffects.MigrateCard(source, BiomeType.Plains));
        Assert.True(game.CardEffects.MigrateCard(source, BiomeType.Wetlands));
        Assert.Equal(1, enemy.GetCurrentAttack());

        FinishTurn(game, active);
        Assert.Equal(3, enemy.GetCurrentAttack());
    }
    [Fact]
    public void MigrationAttackBonusAndPenaltyChangeLaterCombatDamage()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance attacker = Place(game.Board, active, BiomeType.Tundra,
            abilities: new[] { "metriacanthosaurus-effect",
                "ichthyovenator-effect" }, keywords: new[] { Keywords.Haste });
        CardInstance blocker = Place(game.Board, opponent, BiomeType.Wetlands, keywords: new[] { Keywords.Haste });
        Assert.True(game.CardEffects.MigrateCard(attacker, BiomeType.Wetlands));
        Assert.Equal(5, game.Board.GetEffectiveAttack(attacker));
        Assert.Equal(2, game.Board.GetEffectiveAttack(blocker));

        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>
        {
            attacker
        }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(opponent, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());

        Assert.Equal(2, blocker.GetCurrentHealth());
        Assert.Equal(5, attacker.GetCurrentHealth());
        Assert.Equal(40, opponent.GetHealth());
    }
    private static CardInstance Place(BoardState board, PlayerState controller, BiomeType biome, string[]? abilities = null, string[]? traits = null, KeywordType[]? keywords = null)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Ability edge dinosaur", TestCardIDs.FromInt((int)id), 0, 5, 3, 2, 2, -1, "ability-edge-dinosaur", (int)TribeType.Tyrannosaurs, traits?.ToList() ?? new List<string>(), keywords?.ToList() ?? new List<KeywordType>())
        {
            AbilityKeys = abilities ?? Array.Empty<string>()
        };
        CardInstance card = new CardInstance(data, id);
        Assert.True(board.AddCardToBoard(controller, card, biome, 1));
        return card;
    }
    private static CardInstance AddInstant(PlayerState owner, string name, string abilityKey, int cost)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(name, TestCardIDs.FromInt((int)id), cost, -1, CardType.Instant)
        {
            AbilityKeys = new[] { abilityKey }
        };
        CardInstance card = new CardInstance(data, id);
        Assert.True(card.SendToHand());
        Assert.True(owner.Hand.Push(card));
        return card;
    }
    private static void FinishTurn(GameInstance game, PlayerState active)
    {
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
    }
}
