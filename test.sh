#!/usr/bin/env bash

set -u

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TEMP_DIR="$(mktemp -d)"
PROJECT_FILE="$TEMP_DIR/DinoTCG.Tests.csproj"

cleanup() {
    rm -rf "$TEMP_DIR"
}
trap cleanup EXIT

{
    printf '%s\n' '<Project Sdk="Microsoft.NET.Sdk">'
    printf '%s\n' '  <PropertyGroup>'
    printf '%s\n' '    <OutputType>Exe</OutputType>'
    printf '%s\n' '    <TargetFramework>net10.0</TargetFramework>'
    printf '%s\n' '    <ImplicitUsings>enable</ImplicitUsings>'
    printf '%s\n' '    <Nullable>enable</Nullable>'
    printf '%s\n' '    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
    printf '%s\n' '  </PropertyGroup>'

    find "$ROOT_DIR" -maxdepth 1 -name '*.cs' ! -name 'Program.cs' ! -name 'MainProgram.cs' -print0 |
        while IFS= read -r -d '' source_file; do
            printf '  <ItemGroup><Compile Include="%s" /></ItemGroup>\n' "$source_file"
        done

    find "$ROOT_DIR/tests" -maxdepth 1 -name '*.cs' -print0 |
        while IFS= read -r -d '' test_file; do
            printf '  <ItemGroup><Compile Include="%s" /></ItemGroup>\n' "$test_file"
        done
    printf '%s\n' '</Project>'
} > "$PROJECT_FILE"

if ! dotnet run --project "$PROJECT_FILE" --nologo --verbosity quiet; then
    exit 1
fi
