internal static partial class SmokeTests
{
    private static void PlayerSmoke()
    {
        var card = Instance(); var player = new PlayerState(new Deck(card));
        Check(player.getHealth() == 40, "Players should start with 40 health.");
        Check(player.DrawCard() && player.hand.size() == 1 && player.deck.size() == 0, "Drawing should move a card to hand.");
        Check(player.addBiomass(3) && player.spendBiomass(2) && player.GetCurrentBiomass() == 1, "Biomass should be added and spent.");
        Check(!player.spendBiomass(2), "Overspending should fail.");
        Check(player.addCardToBiomass(card) && !player.CanPlaceBiomass(), "Normal Biomass placement should be once per turn.");
    }

    private static void PlayerTurnSmoke()
    {
        var deck = new Deck(); deck.push(Instance(1)); deck.push(Instance(2)); var player = new PlayerState(deck);
        Check(player.DrawCards(2) && player.hand.size() == 2, "DrawCards should draw available cards.");
        Check(!player.DrawCards(1) && player.hand.size() == 2, "DrawCards should fail when empty.");
        Check(player.setHealth(17) && player.getHealth() == 17 && player.TakeDamage(7) && player.getHealth() == 10, "Health changes should apply.");
        Check(player.addBiomass(4) && player.ResetTurnState() && player.CanPlaceBiomass() && player.GetCurrentBiomass() == 0, "Turn reset should clear Biomass and placement state.");
        Check(!player.addBiomass(-1) && !player.spendBiomass(-1), "Negative Biomass changes should fail.");
    }
}
