#!/usr/bin/env bash

set -u
set -o pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
GREEN=$'\033[32m'
RED=$'\033[31m'
YELLOW=$'\033[33m'
RESET=$'\033[0m'
test_output_file="$(mktemp)"
trap 'rm -f "$test_output_file"' EXIT

dotnet test "$ROOT_DIR/tests/DinoTCG.Tests.csproj" \
    --nologo \
    --verbosity minimal \
    --logger "console;verbosity=detailed" 2>&1 |
    tee "$test_output_file" |
    sed -E \
        -e '/^\[xUnit\.net /d' \
        -e "s/^  Passed (.*) \[([^]]+)\]$/${GREEN}[PASS]${RESET} \1 ${YELLOW}[\2]${RESET}/" \
        -e "s/^  Failed (.*) \[([^]]+)\]$/${RED}[FAIL]${RESET} \1 ${YELLOW}[\2]${RESET}/"
test_status=${PIPESTATUS[0]}

if [[ "$test_status" -eq 0 ]]; then
    printf '\033[32m[PASS]\033[0m All tests passed\n'
    exit 0
fi

printf '\n'
while IFS= read -r failed_test; do
    printf '%s[FAIL]%s %s\n' "$RED" "$RESET" "$failed_test"
done < <(sed -n -E 's/^  Failed (.*) \[[^]]+\]$/\1/p' "$test_output_file")
printf '\033[31m[FAIL]\033[0m One or more tests failed\n'
exit 1
