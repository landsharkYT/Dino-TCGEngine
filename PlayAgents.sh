#!/usr/bin/env bash
set -euo pipefail

project_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"

if (( $# != 5 && $# != 6 )); then
    printf 'Usage: %s <catalog.json> <deck1.json> <deck2.json> <agent1-executable> <agent2-executable> [mappings.json]\n' "$0" >&2
    exit 2
fi

exec dotnet run \
    --project "$project_dir/DinoTCG Engine.csproj" \
    --no-launch-profile \
    -- agent-match "$@"
