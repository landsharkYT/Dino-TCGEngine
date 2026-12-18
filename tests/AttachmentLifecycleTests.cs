internal static partial class SmokeTests
{
    private static CardInstance Adaptation(long id, CardType type = CardType.Adaptation)
    {
        return new CardInstance(
            new EffectCardData($"Attachment {id}", 1, 1, 10, type),
            id);
    }

    private static void PutAttachmentInHand(PlayerState player, CardInstance card)
    {
        Check(card.SendToHand() && player.Hand.Push(card),
            "The focused attachment should be prepared in its owner's hand.");
    }

    private static void AttachmentSetupSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Instance(50400);
        var adaptation = Adaptation(50401);
        PutAttachmentInHand(owner, adaptation);

        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.AttachAdaptation(owner, host, adaptation) &&
            !owner.Hand.Contains(adaptation) &&
            adaptation.GetCurrentZoneName() == CardZones.Attached &&
            host.FindAttachedCard(adaptation.GetInstanceID()) == adaptation &&
            board.GetController(adaptation) == owner,
            "An Adaptation should leave its owner's hand, attach to the host, and retain its owner mapping.");
    }

    private static void AttachmentSetupValidationSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var otherOwner = new PlayerState(new Deck());
        var host = Instance(50402);
        var adaptation = Adaptation(50403);
        var normalCard = Instance(50404);
        var offBoardHost = Instance(50405);
        var hatchlingParent = Instance(50406, traits: new List<string> { Traits.Herbivore });
        Check(
            board.AddCardToBoard(owner, hatchlingParent, BiomeType.Tundra),
            "The Hatchling parent should enter play before Hatchling creation.");
        var hatchling = Hatchling.Create(hatchlingParent, 50407);
        var hatchlingAdaptation = Adaptation(50408);
        PutAttachmentInHand(owner, adaptation);
        PutAttachmentInHand(owner, normalCard);
        PutAttachmentInHand(owner, offBoardHost);
        PutAttachmentInHand(owner, hatchlingAdaptation);

        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, hatchling, BiomeType.Tundra) &&
            !board.AttachAdaptation(null!, host, adaptation) &&
            !board.AttachAdaptation(owner, null!, adaptation) &&
            !board.AttachAdaptation(owner, host, null!) &&
            !board.AttachAdaptation(owner, offBoardHost, adaptation) &&
            !board.AttachAdaptation(owner, host, normalCard) &&
            !board.AttachAdaptation(otherOwner, host, adaptation) &&
            board.AttachAdaptation(owner, hatchling, hatchlingAdaptation) &&
            hatchling.FindAttachedCard(hatchlingAdaptation.GetInstanceID()) == hatchlingAdaptation &&
            hatchlingAdaptation.GetCurrentZoneName() == CardZones.Attached &&
            adaptation.GetCurrentZoneName() == CardZones.Hand,
            "Attachment setup should reject nulls, off-board hosts, non-Adaptations, and wrong controllers while accepting Hatchling hosts.");

        var notInHand = Adaptation(50409);
        Check(!board.AttachAdaptation(owner, host, notInHand) &&
            notInHand.GetCurrentZoneName() != CardZones.Attached,
            "An Adaptation that is not in hand should not be attachable.");
    }

    private static void AttachmentDestructionSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Instance(50409);
        var first = Adaptation(50410);
        var second = Adaptation(50411);
        PutAttachmentInHand(owner, first);
        PutAttachmentInHand(owner, second);
        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.AttachAdaptation(owner, host, first) &&
            board.AttachAdaptation(owner, host, second) &&
            board.DestroyAttachedAdaptations(host) &&
            host.GetAttachedCards().Count == 0 &&
            first.GetCurrentZoneName() == CardZones.Tarpits &&
            second.GetCurrentZoneName() == CardZones.Tarpits &&
            owner.Tarpits.Contains(first) && owner.Tarpits.Contains(second) &&
            board.GetController(first) == null && board.GetController(second) == null,
            "Destroying attachments should send every Adaptation to its owner's Tarpits and remove ownership mappings.");
    }

    private static void AttachmentDestructionBoundariesSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Instance(50412);
        var instant = Adaptation(50413, CardType.Instant);
        var adaptation = Adaptation(50414);
        PutAttachmentInHand(owner, instant);
        PutAttachmentInHand(owner, adaptation);
        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            instant.SendToAttached() &&
            host.AttachCard(instant),
            "The non-Adaptation attachment should be attached directly for the boundary test.");
        Check(board.AttachAdaptation(owner, host, adaptation),
            "The Adaptation should attach through BoardState.");
        Check(
            board.DestroyAttachedAdaptations(host) &&
            host.GetAttachedCards().Count == 1 &&
            host.FindAttachedCard(instant.GetInstanceID()) == instant &&
            instant.GetCurrentZoneName() == CardZones.Attached &&
            adaptation.GetCurrentZoneName() == CardZones.Tarpits,
            "Destroying attachments should preserve non-Adaptation attachments while destroying Adaptations.");

        var emptyHost = Instance(50415);
        Check(board.AddCardToBoard(owner, emptyHost, BiomeType.Wetlands) &&
            board.DestroyAttachedAdaptations(emptyHost),
            "A host with no Adaptations should resolve successfully.");
    }

    private static void AttachmentMissingOwnerSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Instance(50416);
        var adaptation = Adaptation(50417);
        PutAttachmentInHand(owner, adaptation);
        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            adaptation.SendToAttached() &&
            host.AttachCard(adaptation) &&
            board.GetController(adaptation) == null &&
            !board.DestroyAttachedAdaptations(host) &&
            host.FindAttachedCard(adaptation.GetInstanceID()) == adaptation &&
            adaptation.GetCurrentZoneName() == CardZones.Attached,
            "An Adaptation without a recorded owner should be rejected without partially destroying attachments.");
    }
}
