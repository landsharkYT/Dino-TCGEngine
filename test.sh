#!/usr/bin/env bash

set -u
set -o pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
pin_tests=0
sort_mode=""
for argument in "$@"; do
    case "$argument" in
        --pinned)
            pin_tests=1
            ;;
        --timeAsc)
            sort_mode="asc"
            ;;
        --timeDesc)
            sort_mode="desc"
            ;;
    esac
done
GREEN=$'\033[32m'
RED=$'\033[31m'
YELLOW=$'\033[33m'
RESET=$'\033[0m'
test_output_file="$(mktemp)"
sorted_output_file="$(mktemp)"
trap 'rm -f "$test_output_file" "$sorted_output_file"' EXIT

test_command=(
    dotnet test "$ROOT_DIR/tests/DinoTCG.Tests.csproj"
    --nologo
    --verbosity minimal
    --logger "console;verbosity=detailed"
)

if [[ "$pin_tests" -eq 1 ]]; then
    test_command=(taskset -c "${TEST_CPU:-0}" "${test_command[@]}")
fi

if [[ -n "$sort_mode" ]]; then
    "${test_command[@]}" > "$test_output_file" 2>&1
    test_status=$?

    awk '
        /^  (Passed|Failed) .* \[[^]]+\]$/ {
            status = ($1 == "Passed" ? "PASS" : "FAIL")
            name = $0
            sub(/^  (Passed|Failed) /, "", name)
            duration = name
            sub(/^.* \[/, "", duration)
            sub(/\]$/, "", duration)
            sub(/ \[[^]]+\]$/, "", name)
            split(duration, parts, " ")
            value = parts[1] + 0
            if (parts[1] == "<") value = 0.5
            else if (parts[2] == "s") value *= 1000
            else if (parts[2] == "m") value *= 60000
            printf "%s\t%s\t%s\t%s\n", value, status, name, duration
        }
    ' "$test_output_file" > "$sorted_output_file"

    if [[ "$sort_mode" == "asc" ]]; then
        sort -t $'\t' -k1,1n "$sorted_output_file"
    else
        sort -t $'\t' -k1,1nr "$sorted_output_file"
    fi | while IFS=$'\t' read -r duration status test_name display_duration; do
        if [[ "$status" == "PASS" ]]; then
            printf '%s[PASS]%s %s %s[%s]%s\n' \
                "$GREEN" "$RESET" "$test_name" "$YELLOW" "$display_duration" "$RESET"
        else
            printf '%s[FAIL]%s %s %s[%s]%s\n' \
                "$RED" "$RESET" "$test_name" "$YELLOW" "$display_duration" "$RESET"
        fi
    done

    if [[ "$test_status" -eq 0 ]]; then
        printf '\033[32m[PASS]\033[0m All tests passed\n'
        exit 0
    fi

    # Preserve compiler, runner, and assertion diagnostics in sorted mode too.
    sed -E '/^  (Passed|Failed) .* \[[^]]+\]$/d; /^\[xUnit\.net /d' "$test_output_file"
    while IFS= read -r failed_test; do
        printf '%s[FAIL]%s %s\n' "$RED" "$RESET" "$failed_test"
    done < <(sed -n -E 's/^  Failed (.*) \[[^]]+\]$/\1/p' "$test_output_file")
    printf '\033[31m[FAIL]\033[0m One or more tests failed\n'
    exit 1
fi

"${test_command[@]}" 2>&1 |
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
