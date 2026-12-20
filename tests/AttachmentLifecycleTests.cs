internal static partial class SmokeTests
{
    private static CardInstance Adaptation(long id, CardType type = CardType.Adaptation)
    {
        return new CardInstance(
            new EffectCardData($"Attachment {id}", TestCardIDs.FromInt(1), 1, 10, type),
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

    private static void AttachmentFailureAtomicitySmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var otherOwner = new PlayerState(new Deck());
        var host = Instance(50418);
        var adaptation = Adaptation(50419);
        var normal = Adaptation(50420, CardType.Instant);
        PutAttachmentInHand(owner, adaptation);
        PutAttachmentInHand(owner, normal);
        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra),
            "The atomic attachment host should enter play.");

        var handCount = owner.Hand.Size();
        var playCount = board.GetCardsInPlay().Count;
        var attachedCount = host.GetAttachedCards().Count;
        Check(!board.AttachAdaptation(otherOwner, host, adaptation) &&
            !board.AttachAdaptation(owner, host, normal) &&
            !board.AttachAdaptation(owner, Instance(50421), adaptation) &&
            owner.Hand.Size() == handCount &&
            board.GetCardsInPlay().Count == playCount &&
            host.GetAttachedCards().Count == attachedCount &&
            owner.Hand.Contains(adaptation) &&
            owner.Hand.Contains(normal) &&
            adaptation.GetCurrentZoneName() == CardZones.Hand,
            "Failed Adaptation attachments should leave Hand, board membership, host attachments, and zones unchanged.");
    }

    private static void AttachmentLifecycleTransitionSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Instance(50422);
        var adaptation = Adaptation(50423);
        PutAttachmentInHand(owner, adaptation);
        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.AttachAdaptation(owner, host, adaptation) &&
            board.SendCardToTarpits(host) &&
            !board.GetCardsInPlay().Contains(host) &&
            host.GetAttachedCards().Count == 0 &&
            adaptation.IsInTarpits() &&
            owner.Tarpits.Contains(adaptation) &&
            board.GetController(adaptation) == null,
            "A host entering the Tarpits should destroy its Adaptations into the correct owner's Tarpits and remove their mappings.");

        Check(!board.DestroyAttachedAdaptations(host),
            "Repeating cleanup after the host leaves play should fail safely without duplicating the Adaptation.");

        var hatchlingParent = Instance(50424, traits: new List<string> { Traits.Herbivore });
        var hatchlingAdaptation = Adaptation(50425);
        Check(board.AddCardToBoard(owner, hatchlingParent, BiomeType.Tundra),
            "The Hatchling parent should enter play before creating the host.");
        var hatchling = Hatchling.Create(hatchlingParent, 50426);
        PutAttachmentInHand(owner, hatchlingAdaptation);
        Check(board.AddCardToBoard(owner, hatchling, BiomeType.Tundra) &&
            board.AttachAdaptation(owner, hatchling, hatchlingAdaptation) &&
            board.SendCardToTarpits(hatchling) &&
            hatchling.GetCurrentZoneName() == CardZones.Void &&
            hatchling.GetAttachedCards().Count == 0 &&
            hatchlingAdaptation.IsInTarpits() &&
            owner.Tarpits.Contains(hatchlingAdaptation) &&
            board.GetController(hatchlingAdaptation) == null &&
            !board.GetCardsInPlay().Contains(hatchling),
            "A Hatchling host entering Void should destroy its Adaptations into their owner's Tarpits.");
    }

    private static void AttachmentPreservationSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Instance(50427);
        var adaptation = Adaptation(50428);
        var unrelated = Adaptation(50429, CardType.Instant);
        PutAttachmentInHand(owner, adaptation);
        PutAttachmentInHand(owner, unrelated);
        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            unrelated.SendToAttached() &&
            host.AttachCard(unrelated) &&
            board.AttachAdaptation(owner, host, adaptation) &&
            board.DestroyAttachedAdaptations(host) &&
            board.GetCardsInPlay().Contains(host) &&
            host.FindAttachedCard(unrelated.GetInstanceID()) == unrelated &&
            unrelated.GetCurrentZoneName() == CardZones.Attached &&
            !host.GetAttachedCards().Contains(adaptation) &&
            adaptation.IsInTarpits(),
            "Removing an Adaptation should preserve its host and unrelated attachments.");

        Check(board.DestroyAttachedAdaptations(host) &&
            board.GetCardsInPlay().Contains(host) &&
            host.FindAttachedCard(unrelated.GetInstanceID()) == unrelated,
            "Repeated cleanup with no Adaptations should remain safe and idempotent.");
    }

    private static void AttachmentDuplicateAndHostValidationSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var otherOwner = new PlayerState(new Deck());
        var firstHost = Instance(50430);
        var secondHost = Instance(50431);
        var adaptation = Adaptation(50432);
        var phenomenon = new CardInstance(
            new EffectCardData("Attachment Host Phenomenon", TestCardIDs.FromInt(50433), 0, 1, CardType.Phenomenon),
            50433);
        PutAttachmentInHand(owner, adaptation);
        Check(board.AddCardToBoard(owner, firstHost, BiomeType.Tundra) &&
            board.AddCardToBoard(owner, secondHost, BiomeType.Wetlands) &&
            board.AttachAdaptation(owner, firstHost, adaptation),
            "The duplicate-attachment fixture should attach once to the first host.");
        Check(!board.AttachAdaptation(owner, firstHost, adaptation) &&
            !board.AttachAdaptation(owner, secondHost, adaptation) &&
            !board.AttachAdaptation(otherOwner, firstHost, adaptation) &&
            !board.AttachAdaptation(owner, phenomenon, adaptation) &&
            firstHost.GetAttachedCards().Count == 1 &&
            secondHost.GetAttachedCards().Count == 0 &&
            board.GetController(adaptation) == owner,
            "An Adaptation cannot be attached twice, moved between hosts, attached by another owner, or attached to a non-dinosaur.");
    }

    private static void AttachmentDirectRemovalCleanupSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Instance(50434);
        var adaptation = Adaptation(50435);
        PutAttachmentInHand(owner, adaptation);
        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.AttachAdaptation(owner, host, adaptation) &&
            board.RemoveCardFromBoard(host) &&
            !board.GetCardsInPlay().Contains(host) &&
            host.GetAttachedCards().Count == 0 &&
            adaptation.IsInTarpits() &&
            owner.Tarpits.Contains(adaptation) &&
            board.GetController(adaptation) == null,
            "Every board removal path should destroy attached Adaptations and clear their controller mappings.");
    }

    private static void AttachmentStateIsolationSmoke()
    {
        var board = new BoardState();
        var owner = new PlayerState(new Deck());
        var host = Instance(50436);
        var adaptation = Adaptation(50437);
        PutAttachmentInHand(owner, adaptation);
        Check(board.AddCardToBoard(owner, host, BiomeType.Tundra) &&
            board.AttachAdaptation(owner, host, adaptation) &&
            !board.MigrateCard(adaptation, BiomeType.Wetlands) &&
            !board.RemoveCardFromBoard(adaptation) &&
            board.GetCardsInPlay().Contains(host) &&
            host.GetCurrentBiome() == BiomeType.Tundra &&
            host.FindAttachedCard(adaptation.GetInstanceID()) == adaptation &&
            adaptation.GetCurrentZoneName() == CardZones.Attached,
            "An attached Adaptation should not independently migrate or remove its host from play.");
    }
}
