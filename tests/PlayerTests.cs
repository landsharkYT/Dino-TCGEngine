internal static partial class SmokeTests
{
    private static void PlayerSmoke()
    {
        var card = Instance(); var player = new PlayerState(new Deck(card));
        Check(player.GetHealth() == 40, "Players should start with 40 health.");
        Check(player.DrawCard() && player.Hand.Size() == 1 && player.Deck.Size() == 0, "Drawing should move a card to hand.");
        Check(player.AddBiomass(3) && player.SpendBiomass(2) && player.GetCurrentBiomass() == 1, "biomass should be added and spent.");
        Check(!player.SpendBiomass(2), "Overspending should fail.");
        Check(player.AddCardToBiomass(card) && !player.CanPlaceBiomass(), "Normal biomass placement should be once per turn.");
    }

    private static void PlayerTurnSmoke()
    {
        var Deck = new Deck(); Deck.Push(Instance(1)); Deck.Push(Instance(2)); var player = new PlayerState(Deck);
        Check(player.DrawCards(2) && player.Hand.Size() == 2, "DrawCards should draw available cards.");
        Check(!player.DrawCards(1) && player.Hand.Size() == 2, "DrawCards should fail when empty.");
        Check(player.SetHealth(17) && player.GetHealth() == 17 && player.TakeDamage(7) && player.GetHealth() == 10, "Health changes should apply.");
        Check(player.AddBiomass(4) && player.ResetTurnState() && player.CanPlaceBiomass() && player.GetCurrentBiomass() == 0, "Turn reset should clear biomass and placement state.");
        Check(!player.AddBiomass(-1) && !player.SpendBiomass(-1), "Negative biomass changes should fail.");
    }
}
