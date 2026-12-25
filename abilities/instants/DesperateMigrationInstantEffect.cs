public sealed class DesperateMigrationInstantEffect : InstantEffect
{
    private const int MaximumMigrationChoices = 2;
    private readonly IReadOnlyList<DinosaurMigrationChoice> _migrationChoices;

    public DesperateMigrationInstantEffect(CardInstance instantCard, PlayerState controller, IReadOnlyList<DinosaurMigrationChoice> migrationChoices) : base(instantCard, controller)
    {
        ArgumentNullException.ThrowIfNull(migrationChoices);
        _migrationChoices = migrationChoices.ToList().AsReadOnly();
    }

    public override bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!base.CanPlay(game))
        {
            return false;
        }
        if (_migrationChoices.Count > MaximumMigrationChoices)
        {
            return false;
        }
        HashSet<CardInstance> selectedDinosaurs = new HashSet<CardInstance>();
        foreach (DinosaurMigrationChoice choice in _migrationChoices)
        {
            if (!IsChoiceLegal(game, choice))
            {
                return false;
            }
            if (!selectedDinosaurs.Add(choice.Dinosaur))
            {
                return false;
            }
        }
        return true;
    }

    protected override bool ResolveInstant(GameInstance game)
    {
        foreach (DinosaurMigrationChoice choice in _migrationChoices)
        {
            // The board may have changed while this Instant was pending.
            if (!IsChoiceLegal(game, choice))
            {
                continue;
            }
            // MigrateCard applies the existing adjacency and once-per-turn rules.
            // If a response made this move unavailable, this choice has no effect.
            game.Board.MigrateCardByEffect(choice.Dinosaur, choice.DestinationBiome);
        }
        return true;
    }

    private bool IsChoiceLegal(GameInstance game, DinosaurMigrationChoice choice)
    {
        if (choice == null)
        {
            return false;
        }
        CardInstance dinosaur = choice.Dinosaur;
        if (dinosaur.GetCardType() != CardType.Dino)
        {
            return false;
        }
        if (!game.Board.IsCardInPlay(dinosaur) || !dinosaur.IsInPlay())
        {
            return false;
        }
        if (dinosaur.GetCurrentHealth() <= 0)
        {
            return false;
        }
        if (game.Board.GetController(dinosaur) != Controller)
        {
            return false;
        }
        if (!Biome.IsPlayableBiome(choice.DestinationBiome))
        {
            return false;
        }
        return Biome.AreAdjacent(dinosaur.GetCurrentBiome(), choice.DestinationBiome);
    }
}