public sealed class ShedSkinEndTurnEffect : PendingEffect
{
    private readonly CardInstance _adaptation;

    public ShedSkinEndTurnEffect(CardInstance adaptation, PlayerState owner) : base(adaptation, owner)
    {
        _adaptation = adaptation;
    }
    public override string GetDisplaySummary()
    {
        return "Return Shed Skin from its owner's Tarpits to their Hand if it is still there.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!_adaptation.IsInTarpits() || !Controller.Tarpits.Contains(_adaptation))
        {
            return true;
        }

        CardInstance? removed = Controller.Tarpits.SearchAndRemove(card => card == _adaptation);
        if (removed == null)
        {
            return true;
        }
        if (!removed.SendToHand())
        {
            Controller.Tarpits.Push(removed);
            return false;
        }
        if (!Controller.Hand.Push(removed))
        {
            removed.SendToTarpits();
            Controller.Tarpits.Push(removed);
            return false;
        }
        return true;
    }
}
