public sealed class OpenRangeEndTurnEffect : PendingEffect
{
    public OpenRangeEndTurnEffect(CardInstance phenomenon, PlayerState player) : base(phenomenon, player)
    {
    }
    public override string GetDisplaySummary()
    {
        return "Open Range draws a card for attacking in at least three biomes.";
    }
    public override bool Resolve(GameInstance game)
    {
        return game.ResolveEffectDraw(Controller);
    }
}
