#!/usr/bin/env bash
# Tests the guide without the game: single situations, the way through every room, and 22 whole playthroughs.
set -euo pipefail
tools="$(cd "$(dirname "$0")" && pwd)"
container="$(command -v podman || command -v docker)" || { echo "podman or docker is needed."; exit 1; }

"$container" run --rm --security-opt label=disable -v "$tools/..":/g:ro mcr.microsoft.com/dotnet/sdk:8.0 bash /g/tools/sim/run-all.sh
