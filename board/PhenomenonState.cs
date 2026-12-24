public class PhenomenonState
{
    private readonly CardInstance _nullPhenomenon;
    public CardInstance CurrentPhenomenon { get; private set; }
    public PlayerState? Controller { get; private set; }
    public PhenomenonState()
    {
        // Sentinel Phenomenon used when no real Phenomenon is active:
        // invalid card ID, zero cost, no ability, and reserved instance ID.
        _nullPhenomenon = new CardInstance(new EffectCardData("No Phenomenon", Guid.Empty, 0, -1, CardType.Phenomenon), 0);
        CurrentPhenomenon = _nullPhenomenon;
        Controller = null;
    }

    public bool IsCurrentPhenomenon(CardInstance? card)
    {
        return card != null && card == CurrentPhenomenon && card != _nullPhenomenon && card.IsInPlay();
    }

    public bool SetCurrentPhenomenon(CardInstance phenomenon, PlayerState controller)
    {
        if (phenomenon == null || controller == null)
        {
            return false;
        }
        if (phenomenon.GetCardType() != CardType.Phenomenon)
        {
            return false;
        }
        CurrentPhenomenon = phenomenon;
        Controller = controller;
        return true;
    }

    public void ClearCurrentPhenomenon()
    {
        CurrentPhenomenon = _nullPhenomenon;
        Controller = null;
    }
}