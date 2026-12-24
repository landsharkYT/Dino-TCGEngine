public abstract class InstantEffect : PendingEffect
{
    public CardInstance InstantCard{get;}
    protected InstantEffect(CardInstance instantCard, PlayerState controller) : base(instantCard, controller)
    {
        ArgumentNullException.ThrowIfNull(instantCard);
        if(instantCard.GetCardType() != CardType.Instant)
        {
            throw new ArgumentException("InstantEffect requires an Instant card", nameof(instantCard));
        }
        InstantCard = instantCard;
    }
    public sealed override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        // specific instant effect here.
        if (!ResolveInstant(game))
        {
            return false;
        }
        if (!InstantCard.SendToTarpits())
        {
            return false;
        }
        return Controller.AddCardToTarpits(InstantCard);
    }
    protected abstract bool ResolveInstant(GameInstance game);
    public virtual bool CanPlay(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return true;
    }
}