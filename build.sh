#!/usr/bin/env bash
# Builds dist/HollowGuide/HollowGuide.dll from src/. Needs podman or docker, and a game that install.sh has already set
# up. Set HK_DIR if the game is in another place.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
managed="${HK_DIR:-$HOME/.local/share/Steam/steamapps/common/Hollow Knight}/hollow_knight_Data/Managed"
[ -f "$managed/MMHOOK_Assembly-CSharp.dll" ] || { echo "Run ./install.sh first, or set HK_DIR."; exit 1; }
container="$(command -v podman || command -v docker)" || { echo "podman or docker is needed."; exit 1; }

"$container" run --rm --security-opt label=disable \
  -v "$managed":/refs:ro -v "$here/src":/in:ro -v "$here/dist/HollowGuide":/result \
  mcr.microsoft.com/dotnet/sdk:8.0 \
  bash -c 'cp -r /in /src && cd /src && dotnet build -c Release -v q -nologo && cp /out/HollowGuide.dll /result/'
echo "Built dist/HollowGuide/HollowGuide.dll"
