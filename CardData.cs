public abstract record cardData(string name, int cardID, int biomassCost, int abilityID, CardType cardType);
public enum CardType
{
    Dino,
    Instant,
    Adaptation,
    Phenomenon
}