internal static partial class SmokeTests
{
    private static bool EffectPlaceInBiomass(PlayerState player, CardInstance card)
    {
        if (!player.Hand.Contains(card) || !card.SendToBiomass())
        {
            return false;
        }
        player.Biomass.Push(card);
        return true;
    }

    private static CardInstance ZeroCostDoubleBiomass(long id)
    {
        return new CardInstance(
            new DinoCardData(
                "Zero Cost Double Biomass",
                TestCardIDs.FromInt(1),
                0,
                5,
                3,
                2,
                2,
                7,
                "species-12",
                (int)TribeType.Tyrannosaurs,
                new List<string>(),
                new List<KeywordType> { Keywords.DoubleBiomass }),
            id);
    }

    private static void BiomassEffectPlacementSmoke()
    {
        var player = new PlayerState(new Deck());
        var effectPlaced = BiomassDinosaur(32100, doubleBiomass: true);
        var normal = BiomassDinosaur(32101);

        Check(PutInHand(player, effectPlaced) &&
            EffectPlaceInBiomass(player, effectPlaced) &&
            effectPlaced.IsFaceUp() &&
            player.CanPlaceBiomass() &&
            PutInHand(player, normal) &&
            player.AddCardToBiomass(normal) &&
            player.Biomass.Contains(effectPlaced) &&
            player.Biomass.Contains(normal),
            "Effect placement should preserve Double Biomass face-up and not consume normal placement.");
    }

    private static void BiomassKeywordMutationSmoke()
    {
        var doublePlayer = new PlayerState(new Deck());
        var doubleCard = BiomassDinosaur(32102, doubleBiomass: true);
        Check(PutInHand(doublePlayer, doubleCard) &&
            EffectPlaceInBiomass(doublePlayer, doubleCard) &&
            doubleCard.RemoveKeyword(Keywords.DoubleBiomass.Name, 1) &&
            doubleCard.GetBiomassProduction() == 0 &&
            !doublePlayer.CanPlayFromBiomass(doubleCard) &&
            doubleCard.AddKeyword(Keywords.DoubleBiomass.Name, 1) &&
            doubleCard.GetBiomassProduction() == 2 &&
            doublePlayer.CanPlayFromBiomass(doubleCard),
            "Removing and restoring Double Biomass should update production and replay eligibility.");

        var normalPlayer = new PlayerState(new Deck());
        var normalCard = BiomassDinosaur(32103);
        Check(PutInHand(normalPlayer, normalCard) &&
            normalPlayer.AddCardToBiomass(normalCard) &&
            !normalCard.IsFaceUp() &&
            normalCard.AddKeyword(Keywords.DoubleBiomass.Name, 1) &&
            !normalCard.IsFaceUp() &&
            normalCard.GetBiomassProduction() == 1 &&
            !normalPlayer.CanPlayFromBiomass(normalCard),
            "Adding Double Biomass should not flip an existing face-down Biomass card.");
    }

    private static void BiomassMixedPaymentSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var funding = BiomassDinosaur(32104);
        var target = BiomassDinosaur(32105, doubleBiomass: true);

        Check(PutInHand(player, funding) &&
            PutInHand(player, target) &&
            EffectPlaceInBiomass(player, funding) &&
            EffectPlaceInBiomass(player, target) &&
            player.TapBiomassCard(funding) &&
            player.AddBiomass(1) &&
            player.GetCurrentBiomass() == 2 &&
            game.PlayBiomassCard(player, target, BiomeType.Tundra) &&
            player.GetCurrentBiomass() == 0 &&
            funding.IsTapped() &&
            target.GetCurrentZoneName() == CardZones.InPlay,
            "A Double Biomass replay should combine existing Biomass with a tapped row producer.");

        var failedGame = NewStartedGame(out var failedPlayer, out _);
        AdvanceToMain(failedGame);
        var failedFunding = BiomassDinosaur(32106);
        var failedTarget = BiomassDinosaur(32107, doubleBiomass: true, aquatic: true);
        Check(PutInHand(failedPlayer, failedFunding) &&
            PutInHand(failedPlayer, failedTarget) &&
            EffectPlaceInBiomass(failedPlayer, failedFunding) &&
            EffectPlaceInBiomass(failedPlayer, failedTarget) &&
            failedPlayer.TapBiomassCard(failedFunding) &&
            failedPlayer.AddBiomass(1) &&
            !failedGame.PlayBiomassCard(failedPlayer, failedTarget, BiomeType.Tundra) &&
            failedPlayer.GetCurrentBiomass() == 2 &&
            failedFunding.IsTapped() &&
            failedPlayer.Biomass.Contains(failedTarget) &&
            failedTarget.GetCurrentZoneName() == CardZones.Biomass,
            "A failed replay should refund its numeric payment and restore the rejected card to the row.");
    }

    private static void BiomassLeavingRowSmoke()
    {
        var player = new PlayerState(new Deck());
        var exileCard = BiomassDinosaur(32108, doubleBiomass: true);
        var tarpitsCard = BiomassDinosaur(32109, doubleBiomass: true);
        var handCard = BiomassDinosaur(32110, doubleBiomass: true);

        Check(PutInHand(player, exileCard) &&
            PutInHand(player, tarpitsCard) &&
            PutInHand(player, handCard) &&
            EffectPlaceInBiomass(player, exileCard) &&
            EffectPlaceInBiomass(player, tarpitsCard) &&
            EffectPlaceInBiomass(player, handCard) &&
            player.Biomass.Remove(exileCard) &&
            exileCard.SendToExile() &&
            player.Biomass.Remove(tarpitsCard) &&
            tarpitsCard.SendToTarpits() &&
            player.Biomass.Remove(handCard) &&
            handCard.SendToHand() &&
            !player.TapBiomassCard(exileCard) &&
            !player.TapBiomassCard(tarpitsCard) &&
            !player.TapBiomassCard(handCard) &&
            player.Biomass.Size() == 0,
            "A Double Biomass card leaving the row should stop producing and cannot be replayed from its new zone.");
    }

    private static void BiomassTurnBoundarySmoke()
    {
        var player = new PlayerState(new Deck());
        var card = BiomassDinosaur(32111, doubleBiomass: true);
        Check(PutInHand(player, card) &&
            player.AddCardToBiomass(card) &&
            player.TapBiomassCard(card) &&
            player.GetCurrentBiomass() == 2 &&
            player.ResetTurnState() &&
            player.GetCurrentBiomass() == 0 &&
            player.UntapBiomassCards() &&
            !card.IsTapped(),
            "Generated Biomass should expire at the turn boundary while the row card untaps.");
    }

    private static void BiomassZeroCostReplaySmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var card = ZeroCostDoubleBiomass(32112);
        Check(PutInHand(player, card) &&
            EffectPlaceInBiomass(player, card) &&
            game.PlayBiomassCard(player, card, BiomeType.Tundra) &&
            player.GetCurrentBiomass() == 0 &&
            card.GetCurrentZoneName() == CardZones.InPlay,
            "A zero-cost Double Biomass card should replay without payment when otherwise eligible.");
    }
}
