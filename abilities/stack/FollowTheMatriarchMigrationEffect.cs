public sealed class FollowTheMatriarchMigrationEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _host;
    private readonly BiomeType _previousBiome;
    private readonly BiomeType _destinationBiome;
    private CardInstance? _selectedFollower;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }

    public FollowTheMatriarchMigrationEffect(CardInstance adaptation, CardInstance host, PlayerState controller, BiomeType previousBiome, BiomeType destinationBiome) : base(adaptation, controller)
    {
        _host = host;
        _previousBiome = previousBiome;
        _destinationBiome = destinationBiome;
    }
    public override string GetDisplaySummary()
    {
        return "Follow the Matriarch: optionally migrate another Herbivore from the biome the host left.";
    }
    public override bool Resolve(GameInstance game)
    {
        if (!_choiceSubmitted)
        {
            List<CardInstance> followers = GetPotentialFollowers(game);
            if (followers.Count == 0)
            {
                return true;
            }

            PendingChoice = new PendingCardChoice("Choose another Herbivore to migrate to the Matriarch's destination, or choose none.", Controller, followers, followers, allowsNoSelection: true);
            return false;
        }

        if (_selectedFollower != null && GetPotentialFollowers(game).Contains(_selectedFollower))
        {
            game.MigrateForMatriarch(Controller, _selectedFollower, _destinationBiome);
        }
        return true;
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null || (selectedCard != null && !PendingChoice.SelectableCards.Contains(selectedCard)))
        {
            return false;
        }

        _selectedFollower = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
    private List<CardInstance> GetPotentialFollowers(GameInstance game)
    {
        List<CardInstance> followers = new();
        foreach (CardInstance candidate in game.Board.GetCardsInBiome(_previousBiome))
        {
            if (candidate != _host &&
                candidate.GetCardType() == CardType.Dino &&
                candidate.HasTrait(Traits.Herbivore) &&
                game.Board.IsCardInPlay(candidate) &&
                game.Board.GetController(candidate) == Controller)
            {
                followers.Add(candidate);
            }
        }
        return followers;
    }
}
