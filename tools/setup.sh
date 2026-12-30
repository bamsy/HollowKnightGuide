#!/usr/bin/env bash
# Prepares tools/work: reference data at fixed versions, Python packages, and what is needed from your own copy of the
# game. Run it once; tools/make_route.sh comes after it.
set -euo pipefail
tools="$(cd "$(dirname "$0")" && pwd)"
work="$tools/work"
export HK_DIR="${HK_DIR:-$HOME/.local/share/Steam/steamapps/common/Hollow Knight}"
container="$(command -v podman || command -v docker)" || { echo "podman or docker is needed."; exit 1; }
[ -d "$HK_DIR/hollow_knight_Data" ] || { echo "Hollow Knight was not found. Set HK_DIR to its folder."; exit 1; }
mkdir -p "$work/src" "$work/out"

fetch() { # owner/project commit
  local folder="$work/src/${1#*/}"
  [ -d "$folder/.git" ] && return
  git init -q "$folder"
  git -C "$folder" fetch -q --depth 1 "https://github.com/$1" "$2"
  git -C "$folder" checkout -q FETCH_HEAD
}
fetch syyePhenomenol/MapChanger d32b807515acce3411ef4fddf97b3d6161f4875c &
fetch syyePhenomenol/RandoMapCore d10669cc9e7ac2ab38bd8345be7b4990c48b5db5 &
fetch homothetyhk/RandomizerMod cad3d5a7b73ed3ddf4af43795b20c23ced14bb4c &
fetch homothetyhk/HollowKnight.ItemChanger e57bc4e37bf7297f39b51b17af93f80c1ef8ce9e &
fetch homothetyhk/HollowKnight.BenchwarpMod 1ac5a3cf2d54f534c1cef46c0534e63b22a3c880 &
for job in $(jobs -p); do wait "$job"; done

[ -x "$work/venv/bin/python" ] || python3 -m venv "$work/venv"
"$work/venv/bin/pip" install -q --disable-pip-version-check -r "$tools/requirements.txt"

echo "Reading the rooms of the game"
"$work/venv/bin/python" "$tools/route/read_objects.py"

echo "Reading the names of the fields in a save"
"$container" run --rm --security-opt label=disable \
  -v "$tools/dump":/in:ro -v "$HK_DIR/hollow_knight_Data/Managed":/game:ro \
  mcr.microsoft.com/dotnet/sdk:8.0 bash -c '
    cp -r /in /dump && cd /dump && dotnet build -v q -nologo >&2 &&
    dotnet bin/Debug/net8.0/dump.dll /game/Assembly-CSharp.dll PlayerData' > "$work/out/pd.txt"
echo "Ready. Next: tools/make_route.sh"
