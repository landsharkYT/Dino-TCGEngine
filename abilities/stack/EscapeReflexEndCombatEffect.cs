public sealed class EscapeReflexEndCombatEffect : PendingEffect, IBiomeChoicePendingEffect
{
    private readonly CardInstance _adaptation;
    private readonly CardInstance _host;
    private bool _choiceSubmitted;
    private BiomeType? _destination;

    public PendingBiomeChoice? PendingBiomeChoice { get; private set; }

    public EscapeReflexEndCombatEffect(CardInstance adaptation, CardInstance host, PlayerState controller) : base(adaptation, controller)
    {
        _adaptation = adaptation;
        _host = host;
    }
    public override string GetDisplaySummary()
    {
        return "Escape Reflex: optionally move its blocking dinosaur to a legal adjacent biome.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!IsStillAttached(game))
        {
            return true;
        }

        if (!_choiceSubmitted)
        {
            List<BiomeType> destinations = GetLegalDestinations(game);
            if (destinations.Count == 0)
            {
                return true;
            }

            PendingBiomeChoice = new PendingBiomeChoice("Choose a biome for Escape Reflex, or choose none.", Controller, destinations, allowsNoSelection: true);
            return false;
        }

        if (_destination != null && game.Board.CanMigrateCardByEffect(_host, _destination.Value))
        {
            game.CardEffects.MigrateCard(_host, _destination.Value);
        }

        return true;
    }
    public bool SubmitBiomeChoice(BiomeType? destination)
    {
        if (PendingBiomeChoice == null || _choiceSubmitted)
        {
            return false;
        }

        if (destination == null && !PendingBiomeChoice.AllowsNoSelection)
        {
            return false;
        }

        if (destination != null && !PendingBiomeChoice.SelectableBiomes.Contains(destination.Value))
        {
            return false;
        }

        _destination = destination;
        _choiceSubmitted = true;
        PendingBiomeChoice = null;
        return true;
    }
    private bool IsStillAttached(GameInstance game)
    {
        return game.Board.IsCardInPlay(_host) &&
               _host.IsInPlay() &&
               _host.GetAttachedCards().Contains(_adaptation) &&
               _adaptation.GetCurrentZoneName() == CardZones.Attached &&
               game.Board.GetController(_adaptation) == Controller;
    }
    private List<BiomeType> GetLegalDestinations(GameInstance game)
    {
        List<BiomeType> destinations = new();

        foreach (BiomeType biome in Enum.GetValues<BiomeType>())
        {
            if (game.Board.CanMigrateCardByEffect(_host, biome))
            {
                destinations.Add(biome);
            }
        }

        return destinations;
    }
}
