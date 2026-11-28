#!/bin/bash
# build16.sh [<RimWorldMac.app>/Contents/Resources/Data/Managed]
# Builds the RimWorld 1.6 DLL (net472) from the current source against the REAL 1.6.4871 game DLLs into 1.6/Assemblies, then
# writes Source/Frozen16.sha256: the hash list of 1.6/ that the JB release check (JBFramework/tools/release.py, freeze step)
# compares the shipped 1.6 folder against. Same format as JBFramework/tools/freeze16.py. The build is deterministic:
# the same source and the same game DLLs give the same bytes, so a rebuild without source changes leaves the hash list unchanged.
# Default game DLLs: ~/Library/Caches/RW16/RimWorldMac.app (the downloaded 1.6 game, see _Tools/rw16/README.md).
set -eu
HERE="$(cd "$(dirname "$0")" && pwd)"; MOD="$(cd "$HERE/.." && pwd)"
M=${1:-$HOME/Library/Caches/RW16/RimWorldMac.app/Contents/Resources/Data/Managed}
export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build "$HERE/GlobalAdjuster/PawnCompatibilityGlobalAdjuster.csproj" -c Release -nologo -v q -clp:ErrorsOnly "-p:Rw16Managed=$M"
( cd "$MOD" && find 1.6 -type f ! -name .DS_Store | LC_ALL=C sort | while read -r f; do shasum -a 256 "$f"; done ) > "$HERE/Frozen16.sha256"
cat "$HERE/Frozen16.sha256"
