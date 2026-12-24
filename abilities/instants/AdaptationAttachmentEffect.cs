public sealed class AdaptationAttachmentEffect : PendingEffect, ITargetedPendingEffect
{
    public CardInstance Adaptation { get; }
    public CardInstance Target { get; }

    public AdaptationAttachmentEffect(CardInstance adaptation, PlayerState controller, CardInstance target) : base(adaptation, controller)
    {
        ArgumentNullException.ThrowIfNull(adaptation);
        ArgumentNullException.ThrowIfNull(target);
        Adaptation = adaptation;
        Target = target;
    }

    public override bool Resolve(GameInstance game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (!IsLegalAtResolution(game))
        {
            return SendAdaptationToTarpits();
        }
        if (game.Board.AttachAdaptationFromStack(Controller, Target, Adaptation))
        {
            return true;
        }
        return SendAdaptationToTarpits();
    }

    private bool IsLegalAtResolution(GameInstance game)
    {
        if (Adaptation.GetCardType() != CardType.Adaptation || !Adaptation.IsOnStack())
        {
            return false;
        }
        if (Target.GetCardType() != CardType.Dino || !game.Board.IsCardInPlay(Target) || Target.GetCurrentHealth() <= 0)
        {
            return false;
        }
        return game.Board.GetController(Target) == Controller;
    }

    private bool SendAdaptationToTarpits()
    {
        if (!Adaptation.SendToTarpits())
        {
            return false;
        }
        return Controller.AddCardToTarpits(Adaptation);
    }
}