public sealed class OverpopulationInstantEffect : InstantEffect
{
    public OverpopulationInstantEffect(CardInstance instantCard, PlayerState controller) : base(instantCard, controller){}
    protected override bool ResolveInstant(GameInstance game)
    {
        PlayerState? activePlayer = game.GetPlayerState;
        PlayerState? otherPlayer = game.GetNonActivePlayer();
        if (activePlayer == null || otherPlayer == null)
        {
            return false;
        }
        List<(CardInstance Host, int Count)> hostsWithAdaptations = new();
        int totalAdaptations = 0;
        foreach (CardInstance host in game.Board.GetCardsInPlay())
        {
            if (host.GetCardType() != CardType.Dino)
            {
                continue;
            }
            int hostAdaptationCount = 0;
            foreach (CardInstance attachedCard in host.GetAttachedCards())
            {
                if (attachedCard.GetCardType() == CardType.Adaptation)
                {
                    hostAdaptationCount++;
                }
            }
            if (hostAdaptationCount == 0)
            {
                continue;
            }
            hostsWithAdaptations.Add((host, hostAdaptationCount));
            totalAdaptations += hostAdaptationCount;
        }
        foreach (var hostEntry in hostsWithAdaptations)
        {
            if (!game.Board.CanDestroyAttachedAdaptations(hostEntry.Host))
            {
                return false;
            }

            foreach (CardInstance attachedCard in hostEntry.Host.GetAttachedCards())
            {
                if (attachedCard.GetCardType() != CardType.Adaptation)
                {
                    continue;
                }

                PlayerState? owner = game.Board.GetController(attachedCard);

                if (owner != activePlayer && owner != otherPlayer)
                {
                    return false;
                }
            }
        }
        foreach (var hostEntry in hostsWithAdaptations)
        {
            if (!game.Board.DestroyAttachedAdaptations(hostEntry.Host))
            {
                return false;
            }
        }
        if (!activePlayer.TakeDamage(totalAdaptations))
        {
            return false;
        }
        if (!otherPlayer.TakeDamage(totalAdaptations))
        {
            return false;
        }
        return true;
    }
}
