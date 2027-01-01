using Xunit;

public sealed class GorgonopsCombatTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CombatKillOffersAChoiceAfterBothHitPasses(bool doubleStrike)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance gorgonops = AddCombatant(game, active, "gorgonops-effect", 5, 4);
        CardInstance blocker = AddCombatant(game, defender, null, 4, 0);
        CardInstance eligible = AddTarpitsDinosaur(active, 2);
        CardInstance highCost = AddTarpitsDinosaur(active, 3);
        AddTarpitsDinosaur(defender, 1);
        if (doubleStrike)
        {
            Assert.True(gorgonops.AddKeyword(Keywords.DoubleStrike.Name, 1));
        }
        DeclareBlockedAttack(game, active, defender, gorgonops, blocker);
        Assert.Null(game.GetPendingCardChoice(active));

        Assert.True(game.ResolveCombat());

        Assert.True(defender.Tarpits.Contains(blocker));
        Assert.Equal(GameInstance.CombatStep.None, game.CombatState.Step);
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(eligible, Assert.Single(choice.SelectableCards));
        Assert.False(game.SubmitPendingCardChoice(active, highCost));
        Assert.True(game.SubmitPendingCardChoice(active, eligible));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(active.Tarpits.Contains(eligible));
        Assert.True(active.Hand.Contains(eligible));
        Assert.Equal(CardZones.Hand, eligible.GetCurrentZoneName());
    }
    [Theory]
    [InlineData(5, false, true)]
    [InlineData(4, true, true)]
    [InlineData(4, false, false)]
    public void NoChoiceWhenTheTargetSurvivesOrTheControllerHasNoEligibleCard(int blockerHealth, bool regeneration, bool hasEligibleCard)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance gorgonops = AddCombatant(game, active, "gorgonops-effect", 5, 4);
        CardInstance blocker = AddCombatant(game, defender, null, blockerHealth, 0);
        AddTarpitsDinosaur(active, 3);
        AddTarpitsDinosaur(defender, 2);
        if (hasEligibleCard)
        {
            AddTarpitsDinosaur(active, 2);
        }
        if (regeneration)
        {
            Assert.True(blocker.AddKeyword(Keywords.Regeneration.Name, 1));
            Assert.True(defender.AddBiomass(2));
        }
        DeclareBlockedAttack(game, active, defender, gorgonops, blocker);

        Assert.True(game.ResolveCombat());

        Assert.Equal(blockerHealth > 4 || regeneration, game.Board.IsCardInPlay(blocker));
        Assert.Null(game.GetPendingCardChoice(active));
        Assert.False(game.IsResponseWindowOpen());
    }
    [Fact]
    public void LethalDamageToAFriendlyDinosaurDoesNotTriggerGorgonops()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out _);
        CardInstance gorgonops = AddCombatant(game, active, "gorgonops-effect", 5, 4);
        CardInstance friendlyDinosaur = AddCombatant(game, active, null, 4, 0);
        AddTarpitsDinosaur(active, 2);
        List<(CardInstance source, CardInstance target, int damage)> damage = new List<(CardInstance, CardInstance, int)> { (gorgonops, friendlyDinosaur, 4) };

        Assert.Empty(game.CombatResolver.ApplyPendingCombatDamage(damage, game.CombatState));
        Assert.True(active.Tarpits.Contains(friendlyDinosaur));
    }
    [Fact]
    public void BothGorgonopsTriggerOnSimultaneousKillsAndTheDefenderChoosesFirst()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddCombatant(game, active, "gorgonops-effect", 5, 5);
        CardInstance blocker = AddCombatant(game, defender, "gorgonops-effect", 5, 5);
        CardInstance attackerSelection = AddTarpitsDinosaur(active, 2);
        CardInstance defenderSelection = AddTarpitsDinosaur(defender, 0);
        DeclareBlockedAttack(game, active, defender, attacker, blocker);

        Assert.True(game.ResolveCombat());

        Assert.True(active.Tarpits.Contains(attacker));
        Assert.True(defender.Tarpits.Contains(blocker));
        Assert.Null(game.GetPendingCardChoice(active));
        PendingCardChoice defenderChoice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(defender));
        Assert.Same(defenderSelection, Assert.Single(defenderChoice.SelectableCards));
        Assert.True(game.SubmitPendingCardChoice(defender, defenderSelection));
        Assert.True(defender.Hand.Contains(defenderSelection));
        PendingCardChoice attackerChoice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active));
        Assert.Same(attackerSelection, Assert.Single(attackerChoice.SelectableCards));
        Assert.True(game.SubmitPendingCardChoice(active, null));
        Assert.True(active.Tarpits.Contains(attackerSelection));
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    [Fact]
    public void GorgonopsQueuesBehindAChoiceOpenedByTheSameDeath()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance gorgonops = AddCombatant(game, active, "gorgonops-effect", 5, 4);
        CardInstance blocker = AddCombatant(game, defender, null, 4, 0);
        CardInstance dimetrodon = AddCombatant(game, defender, "dimetrodon-effect", 5, 0);
        Assert.True(game.Board.AssignDimetrodon(dimetrodon, blocker));
        CardInstance eligible = AddTarpitsDinosaur(active, 2);
        DeclareBlockedAttack(game, active, defender, gorgonops, blocker);

        Assert.True(game.ResolveCombat());

        Assert.Null(game.GetPendingCardChoice(active));
        PendingCardChoice reassignment = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(defender));
        Assert.Same(gorgonops, Assert.Single(reassignment.SelectableCards));
        Assert.True(game.SubmitPendingCardChoice(defender, null));
        Assert.True(game.SubmitPendingCardChoice(active, eligible));
        Assert.True(active.Hand.Contains(eligible));
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    private static void DeclareBlockedAttack(GameInstance game, PlayerState active, PlayerState defender, CardInstance attacker, CardInstance blocker)
    {
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
    }
    private static CardInstance AddCombatant(GameInstance game, PlayerState player, string? abilityKey, int health, int attack)
    {
        CardInstance dinosaur = CreateDinosaur(4, health, attack, abilityKey);
        Assert.True(game.Board.AddCardToBoard(player, dinosaur, BiomeType.Plains, game.GetTurnCount));
        return dinosaur;
    }
    private static CardInstance AddTarpitsDinosaur(PlayerState player, int cost)
    {
        CardInstance dinosaur = CreateDinosaur(cost, 5, 0, null);
        Assert.True(dinosaur.SendToTarpits());
        Assert.True(player.AddCardToTarpits(dinosaur));
        return dinosaur;
    }
    private static CardInstance CreateDinosaur(int cost, int health, int attack, string? abilityKey)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Combat test dinosaur", TestCardIDs.FromInt((int)id), cost, health, attack, 0, 5, -1, null, (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType> { Keywords.Haste });
        if (abilityKey != null)
        {
            data = data with { AbilityKeys = new[] { abilityKey } };
        }
        return new CardInstance(data, id);
    }
}
