#!/usr/bin/env python3
import json
import sys


def choose_action(observation):
    decision = observation["decision"]

    if decision == "openingHand":
        return {"type": "keepOpeningHand"}

    if decision == "openingBottomCard":
        cards = observation["you"]["handCards"]
        return {
            "type": "putOpeningCardOnBottom",
            "cardInstanceId": cards[0]["instanceId"],
        }

    if decision == "pendingBiomeChoice":
        return {"type": "submitPendingBiomeChoice"}

    if decision == "responsePriority":
        return {"type": "passPriority"}

    if decision == "pendingCardChoice":
        choice = observation["pendingCardChoice"]
        for card in choice["cards"]:
            if card["isSelectable"]:
                return {
                    "type": "submitPendingCardChoice",
                    "selectedCardInstanceId": card["instanceId"],
                }
        return {"type": "submitPendingCardChoice"}

    if decision == "attackerDeclaration":
        return {"type": "declareAttackers", "attackers": []}

    if decision == "blockerDeclaration":
        return {"type": "finishBlockerDeclaration"}

    if observation["phase"] == "combat":
        if observation["combatStep"] == "damage":
            return {"type": "resolveCombat"}

    if observation["phase"] == "cleanup":
        hand = observation["you"]["handCards"]
        if len(hand) > 9:
            return {
                "type": "discardCard",
                "cardInstanceId": hand[0]["instanceId"],
            }

    return {"type": "advancePhase"}


for line in sys.stdin:
    try:
        request = json.loads(line)
        action = choose_action(request["observation"])
        print(json.dumps(action), flush=True)
    except Exception as error:
        print(f"Sample agent failed: {error}", file=sys.stderr, flush=True)
        sys.exit(1)
