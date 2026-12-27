public sealed class OpisthomyzonMigrationEffect : PendingEffect, ICardChoicePendingEffect
{
    private readonly CardInstance _opisthomyzon;
    private readonly CardInstance _host;
    private readonly BiomeType _hostPreviousBiome;
    private CardInstance? _selectedCard;
    private bool _choiceSubmitted;

    public PendingCardChoice? PendingChoice { get; private set; }
    public OpisthomyzonMigrationEffect(CardInstance opisthomyzon, CardInstance host, BiomeType hostPreviousBiome, PlayerState controller) : base(opisthomyzon, controller)
    {
        ArgumentNullException.ThrowIfNull(opisthomyzon);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(controller);

        _opisthomyzon = opisthomyzon;
        _host = host;
        _hostPreviousBiome = hostPreviousBiome;
        List<CardInstance> choice = new List<CardInstance> { opisthomyzon };
        PendingChoice = new PendingCardChoice("Move Opisthomyzon to Wetlands for 0 Biomass, or choose none.", controller, choice, choice, allowsNoSelection: true);
    }
    public bool SubmitCardChoice(CardInstance? selectedCard)
    {
        if (PendingChoice == null)
        {
            return false;
        }
        if (selectedCard != null && selectedCard != _opisthomyzon)
        {
            return false;
        }
        _selectedCard = selectedCard;
        _choiceSubmitted = true;
        PendingChoice = null;
        return true;
    }
    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (!_choiceSubmitted)
        {
            return false;
        }
        if (_selectedCard == null)
        {
            return true;
        }
        if (!game.Board.IsCardInPlay(_opisthomyzon) || !game.Board.IsCardInPlay(_host))
        {
            return true;
        }
        if (game.Board.GetSymbiosisHost(_opisthomyzon) != _host)
        {
            return true;
        }
        if (game.Board.GetController(_opisthomyzon) != Controller || game.Board.GetController(_host) != Controller)
        {
            return true;
        }
        if (_opisthomyzon.GetCurrentBiome() != _hostPreviousBiome || _host.GetCurrentBiome() != BiomeType.Wetlands)
        {
            return true;
        }
        game.CardEffects.MigrateCard(_opisthomyzon, BiomeType.Wetlands);
        return true;
    }
}
