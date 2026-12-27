# DinoTCG Engine

This repository contains my C# game engine for my Dinosur based TCG. Read [TCGRules.md](TCGRules.md) for the game rules. This engine reads  **schema 3 catalog JSON files** from my database webapp from a seperate project that I may or may not release.

## Requirements

- .NET 10 for the engine and deck commands.
- Python 3 for `PlayAgent.sh` and the included sample agent.
- Linux or another Unix system for the local agent queue, which uses a Unix socket.

Run the commands below from this repository's root. Replace `<catalog-v3.json>` with the path to a schema 3 catalog export. When using mapped card abilities, supply the matching `mappings.json` as the final argument to match commands.

## Build a deck

`DeckmakingAgent.sh` is an entrypoint to deck tools. Its where you can point an AI agent at it and tell it to make a deck and it'll be able to figure out how to make a deck from there + validate its a real deck + export it.

```sh
./DeckmakingAgent.sh context <catalog-v3.json> TCGRules.md [mappings.json]
./DeckmakingAgent.sh validate <catalog-v3.json> <deck.json> --json
./DeckmakingAgent.sh export <catalog-v3.json> <deck.json> <canonical-deck.json>
./DeckmakingAgent.sh save <catalog-v3.json> <deck.json> <library-directory>
./DeckmakingAgent.sh list <library-directory>
```

`context` prints JSON containing the rules, cards, and deck limits. `validate` checks a deck against the catalog. `export` writes the deck with entries in canonical GUID order. `save` validates the deck and checks the library for an existing deck with the same cards and quantities, regardless of deck name or entry order. 

A deck file uses this shape:

```json
{
  "formatVersion": 1,
  "name": "Example deck",
  "cards": [
    { "cardGuid": "00000000-0000-0000-0000-000000000000", "quantity": 1 }
  ]
}
```

A legal deck has exactly 60 cards, at most four copies of each dinosaur, and at most one copy of each Instant, Adaptation, or Phenomenon. 

## How to play a local match

For two people using the command line:

```sh
dotnet run --project "DinoTCG Engine.csproj" -- match <catalog-v3.json> <deck1.json> <deck2.json> [mappings.json]
```

For two agent executables, without an interactive console:

```sh
./PlayAgents.sh <catalog-v3.json> <deck1.json> <deck2.json> <agent1-executable> <agent2-executable> [mappings.json]
```

`PlayAgents.sh` runs one match and prints a JSON result with `outcome` and `detail`. `SamplePlayAgent.

## How to queue several local agents

Start one coordinator in a terminal:

```sh
dotnet run --project "DinoTCG Engine.csproj" -- agent-queue /tmp/dinotcg-agents.sock <catalog-v3.json> results.jsonl [mappings.json]
```

Register agents from other terminals or processes:

```sh
./PlayAgent.sh /tmp/dinotcg-agents.sock agent-a sample-decks/carnivore-rush.json ./SamplePlayAgent.sh
./PlayAgent.sh /tmp/dinotcg-agents.sock agent-b sample-decks/herd-guard.json ./SamplePlayAgent.sh
./PlayAgent.sh /tmp/dinotcg-agents.sock agent-c sample-decks/wetlands-tide.json ./SamplePlayAgent.sh
./PlayAgent.sh /tmp/dinotcg-agents.sock agent-d sample-decks/tempo-control.json ./SamplePlayAgent.sh
```

Each registration gets a JSON `queued`, `paired`, or `error` reply. The first two registered agents play one match, and the next two play another. `PlayAgent.sh` returns after registration and does not wait for its match. The coordinator then appends completed match results to `results.jsonl`, including the match ID, agent IDs, outcome, and detail. You can stop the coordinator with Ctrl+C and it'll probably not die.

## How agent processes work

Each agent executable is launched as a separate process. It must read **one JSON line** from standard input for each decision and write **one JSON action line** to standard output. The request contains an `observation` and optional `feedback` from a rejected action. Keep logs on standard error so they cannot be mistaken for actions. See [agents/SampleAgent.py](agents/SampleAgent.py) for a minimal implementation and [game/AgentProtocol.cs](game/AgentProtocol.cs) for the action and observation fields.

