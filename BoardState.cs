using System.Net.Sockets;

public class BoardState
{
    public List<CardInstance> cardsInPlay = new List<CardInstance>();
    private Dictionary<long, PlayerState> cardControllers = new Dictionary<long, PlayerState>();

    public CardInstance currentPhenomenon;

    private CardInstance NullPhenomenon = new CardInstance(new EffectCardData("No Phenomenon", -1, 0, -1, CardType.Phenomenon), 0);

    public BoardState()
    {
        currentPhenomenon = NullPhenomenon;
    }

    public PlayerState? GetController(CardInstance card)
    {
        if (card == null)
        {
            return null;
        }

        if (cardControllers.TryGetValue(card.GetInstanceID(), out PlayerState? controller)) // I have never seen "out" before, lets you return an extra value?
        {
            return controller;
        }

        return null;
    }


    public bool AddCardToBoard(PlayerState player, CardInstance card, BiomeType biome)
    {
        if(card == null)
        {
            return false;
        }

        if (!Biome.isPlayableBiome(biome))
        {
            return false;
        }

        if (cardsInPlay.Contains(card)) // checks duplicate card instances
        {
            return false;
        }

        if (!card.DinoEnterPlay(biome))
        {
            return false;
        }
        cardControllers[card.GetInstanceID()] = player;
        cardsInPlay.Add(card);
        return true;
    }

    public bool MigrateCard(CardInstance card, BiomeType destination)
    {
        if(card == null)
        {
            return false;
        }
        if (!cardsInPlay.Contains(card))
        {
            return false;
        }

        return card.migrate(destination);
    }

    public List<CardInstance> GetCardsInBiome(BiomeType biome)
    {
        return cardsInPlay.Where(card => card.GetCurrentBiome() == biome).ToList(); // Find every card currently in play whose biome matches the requested biome. Convert the matching results into a new List<CardInstance>.
    }

    public bool RemoveCardFromBoard(CardInstance card)
    {
        if (!cardsInPlay.Contains(card))
        {
            return false;
        }
        cardsInPlay.Remove(card);
        cardControllers.Remove(card.GetInstanceID());
        return true;
    }

    public bool SendCardToTarpits(CardInstance card)
    {
        if(card == null || !cardsInPlay.Contains(card))
        {
            return false;
        }
        PlayerState? controller = GetController(card);
        if (!card.SendToTarpits())
        {
            return false;
        }
        RemoveCardFromBoard(card);
        if(controller != null)
        {
            controller.AddCardToTarpits(card);
        }
        return true;
    }

    public bool ResolveUpkeep(PlayerState player)
    {
        bool resolvedAnyCard = false;
        foreach(CardInstance card in cardsInPlay.ToList())
        {
            if(GetController(card) != player)
            {
                continue;
            }
            if(card.GetCurrentZoneName() == "tarpits")
            {
                continue;
            }
            resolvedAnyCard = true;
            card.UpkeepCounterChecks();
        }
        return resolvedAnyCard;
    }

    public bool ResolveUntap(PlayerState player)
    {
        foreach(CardInstance card in cardsInPlay)
        {
            if(GetController(card) == player)
            {
                card.ResetForTurn();
            }
        }
        return true;
    }

    public List<CardInstance> GetCardsControlledBy(PlayerState player)
    {
        return cardsInPlay.Where(card => GetController(card) == player).ToList();
    }

    public bool CollectCardsSentToTarpits()
    {
        foreach(CardInstance card in cardsInPlay.ToList())
        {
            if(card.GetCurrentZoneName() != "tarpits")
            {
                continue;
            }
            PlayerState? controller = GetController(card);
            RemoveCardFromBoard(card);
            if(controller != null)
            {
                controller.AddCardToTarpits(card);
            }
        }
        return true;
    }

    public bool ResolveFeeder(PlayerState player)
    {
        if(player == null)
        {
            return false;
        }
        bool resolvedAnyFeeder = false;
        foreach(CardInstance card in cardsInPlay.ToList())
        {
            if(GetController(card) != player)
            {
                continue;
            }
            if (!card.CanTriggerFeeder())
            {
                continue;
            }
            player.addBiomass(1);
            resolvedAnyFeeder = true;
        }
        return resolvedAnyFeeder;
    }

    public bool MigrateWithRunner(PlayerState player, CardInstance card, BiomeType destination)
    {
        if(player == null || card == null)
        {
            return false;
        }
        if (!cardsInPlay.Contains(card))
        {
            return false;
        }
        if(GetController(card) != player)
        {
            return false;
        }
        return card.migrateWithRunner(destination);
    }

}