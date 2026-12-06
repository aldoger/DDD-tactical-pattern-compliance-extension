#!/usr/bin/env bash
# Publishes the C# analyzer into the extension's server/ folder.
#
# Usage:
#   ./publish-server.sh [path/to/Project.csproj] [output folder] [configuration]
#
# Defaults assume this script sits in the extension's root folder and the C# project
# folder sits next to the extension folder. Edit PROJECT below if yours is elsewhere.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

PROJECT="${1:-$SCRIPT_DIR/LanguangeServer/DomainTacticalPatternCompliance/DomainTacticalPatternCompliance.csproj}"
OUTPUT="${2:-$SCRIPT_DIR/vscode-ext/server}"
CONFIGURATION="${3:-Release}"
ASSEMBLY="DomainTacticalPatternCompliance"   # must match SERVER_DLL in extension.ts

fail() {
  echo "error: $*" >&2
  exit 1
}

command -v dotnet >/dev/null 2>&1 || fail "'dotnet' was not found on PATH. Install the .NET SDK."
[[ -e "$PROJECT" ]] || fail "project not found: $PROJECT
Pass the .csproj path as the first argument, or edit PROJECT in this script."

echo "Publishing $PROJECT ($CONFIGURATION) -> $OUTPUT"
dotnet publish "$PROJECT" -c "$CONFIGURATION" -o "$OUTPUT" --nologo || fail "dotnet publish failed."

DLL="$OUTPUT/$ASSEMBLY.dll"
[[ -f "$DLL" ]] || fail "$DLL was not produced. Check the project's AssemblyName."

# Smoke test: start the analyzer with an empty file list; it must answer with a JSON array.
if ! RESULT="$(echo '{"files":[]}' | dotnet "$DLL" 2>/dev/null)" || [[ "$RESULT" != \[* ]]; then
  fail "$DLL did not start correctly. Run it by hand to see why:
  echo '{\"files\":[]}' | dotnet \"$DLL\""
fi

echo "Done: $DLL"