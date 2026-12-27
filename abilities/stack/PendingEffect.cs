public abstract class PendingEffect
{
    public CardInstance? Source {get;}
    public PlayerState Controller {get;}
    protected PendingEffect(CardInstance? source, PlayerState controller)
    {
        Source = source;
        Controller = controller;
    }
    public abstract bool Resolve(GameInstance game);
    public virtual string GetDisplaySummary()
    {
        // Use only information visible to both players in this summary.
        return GetType().Name;
    }
}
