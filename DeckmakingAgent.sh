#!/usr/bin/env bash
set -euo pipefail

project_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"

if (( $# == 0 )); then
    printf 'Usage: %s <context|list|save|validate|export> <arguments...>\n' "$0" >&2
    exit 2
fi

exec dotnet run \
    --project "$project_dir/DinoTCG Engine.csproj" \
    --no-launch-profile \
    -- deck "$@"
