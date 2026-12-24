public sealed class EmergencyCompostingInstantEffect : InstantEffect
{
    public CardInstance SelectedCard { get; }
    public EmergencyCompostingInstantEffect(CardInstance instantCard, PlayerState controller, CardInstance selectedCard) : base(instantCard, controller)
    {
        ArgumentNullException.ThrowIfNull(selectedCard);
        SelectedCard = selectedCard;
    }

    public override bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!base.CanPlay(game))
        {
            return false;
        }
        if (SelectedCard == InstantCard)
        {
            return false;
        }
        return TryGetSelectedCardSource(out _, out _);
    }

    protected override bool ResolveInstant(GameInstance game)
    {
        if (!TryGetSelectedCardSource(out Deck source, out bool selectedFromHand))
        {
            // The chosen card left the Hand and Tarpits while this Instant was pending.
            return true;
        }
        CardInstance? removedCard = source.SearchAndRemove(card => card == SelectedCard);

        if (removedCard == null)
        {
            // The chosen card is no longer in its owner's selected zone.
            return true;
        }
        if (!removedCard.SendToExile())
        {
            source.Push(removedCard);
            return false;
        }
        if (!Controller.Exile.Push(removedCard))
        {
            RestoreSelectedCard(removedCard, source, selectedFromHand);
            return false;
        }
        if (!Controller.AddBiomass(2))
        {
            Controller.Exile.Remove(removedCard);
            RestoreSelectedCard(removedCard, source, selectedFromHand);
            return false;
        }
        return true;
    }

    private bool TryGetSelectedCardSource(out Deck source, out bool selectedFromHand)
    {
        source = Controller.Hand;
        selectedFromHand = false;
        bool inHandCollection = Controller.Hand.Contains(SelectedCard);
        bool inTarpitsCollection = Controller.Tarpits.Contains(SelectedCard);
        if (inHandCollection && inTarpitsCollection)
        {
            return false;
        }
        bool isInHand = inHandCollection && SelectedCard.GetCurrentZoneName() == CardZones.Hand;
        bool isInTarpits = inTarpitsCollection && SelectedCard.IsInTarpits();
        if (isInHand == isInTarpits)
        {
            return false;
        }
        if (isInHand)
        {
            source = Controller.Hand;
            selectedFromHand = true;
            return true;
        }
        source = Controller.Tarpits;
        return true;
    }

    private bool RestoreSelectedCard(CardInstance card, Deck source, bool selectedFromHand)
    {
        bool restoredToOriginalZone;
        if (selectedFromHand)
        {
            restoredToOriginalZone = card.SendToHand();
        }
        else
        {
            restoredToOriginalZone = card.SendToTarpits();
        }
        if (!restoredToOriginalZone)
        {
            return false;
        }
        return source.Push(card);
    }
}