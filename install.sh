#!/usr/bin/env bash
# Installs the modding API and Hollow Guide into Hollow Knight 1.5.78.11833 (Windows build, run through Proton).
#
# Usage: ./install.sh             install or update
#        ./install.sh --map-pins  the same, plus Vanilla Map Mod, which shows every item on the map (optional)
#        ./install.sh uninstall   put the original game files back
#
# Set HK_DIR if the game is somewhere this script does not find it.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
github=https://github.com

# folder | sha256 | official download
api="
api|bc9f0db3d0916b05cd5a2420bb602fb1b239ce3ff6c289fd84bffb682fb8f1d6|$github/hk-modding/api/releases/download/1.5.78.11833-77/moddingapi.v77.windows.zip
"
# Vanilla Map Mod and what comes with it. The checksums are the ones in the hk-modding mod list.
map_pins="
VanillaMapMod|213a5613d49e986642cd2378ecedc57fa7b6188d14445bf3f51078646ecbc495|$github/syyePhenomenol/HollowKnight.VanillaMapMod/releases/download/v2.1.6/VanillaMapMod.zip
MapChanger|a01a05560d46f680addea289ba7a0ecccf3b5e026d60090cfe97e81333e928a1|$github/syyePhenomenol/MapChanger/releases/download/v1.3.12/MapChanger.zip
ConnectionMetadataInjector|02926d470544ba8d0cf25e1806b10b798acdd5e85bb0e2d75a6022b536e5e1d0|$github/BadMagic100/ConnectionMetadataInjector/releases/download/v2.2.8484.33350/ConnectionMetadataInjector.zip
MagicUI|eed36275276ea1bc5e8538a7e77a70d4dc47e13e7938585e51575d4d1d946d05|$github/BadMagic100/HollowKnight.MagicUI/releases/download/v1.10.9277.8364/MagicUI.zip
ItemChanger|7d1c01eb5f5d5ba05713ec35ebf31d23096f8979578435b06f034abb3b337d82|$github/homothetyhk/HollowKnight.ItemChanger/releases/download/v2.1.6%2B927/ItemChanger.zip
Satchel|8999115b7a8e1f3c3303ccb3fb5fb57d536830bcecd74b4b11d6bf145fdf4e08|$github/PrashantMohta/Satchel/releases/download/v0.9.4/Satchel.zip
Vasi|b93fa7ecdf40d5f91f942acfd31cd2a5243551720c96e18dde99fd64919162ec|$github/fifty-six/HollowKnight.Vasi/releases/download/v2/Vasi.zip
"

stop() { # message [exit code]
  echo "$1"
  exit "${2:-1}"
}

find_game() {
  local root library
  for root in "$HOME/.local/share/Steam" "$HOME/.steam/steam" \
    "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam"; do
    local list="$root/steamapps/libraryfolders.vdf"
    [ -f "$list" ] || continue
    while IFS= read -r library; do
      if [ -d "$library/steamapps/common/Hollow Knight/hollow_knight_Data" ]; then
        echo "$library/steamapps/common/Hollow Knight"
        return
      fi
    done < <(echo "$root"; sed -n 's/^[[:space:]]*"path"[[:space:]]*"\(.*\)"/\1/p' "$list")
  done
}

game_is_running() {
  # Proton shows the game as "X:\...\hollow_knight.exe"; process names are cut to 15 letters.
  pgrep -x 'hollow_knight.e' >/dev/null 2>&1 || pgrep -f '^[A-Za-z]:.*hollow_knight\.exe' >/dev/null
}

uninstall() {
  [ -d "$backup" ] || stop "Nothing to undo." 0
  local file stamp
  while IFS= read -r file; do rm -f "${managed:?}/${file:?}"; done < "$backup/.added"
  cp -a "$backup/." "$managed/"
  rm -f "${managed:?}/.added"
  stamp="$(date +%s)"
  if [ -d "$managed/Mods" ]; then mv "$managed/Mods" "$game/Mods.removed-$stamp"; fi
  mv "$backup" "$game/Managed.unmodded.used-$stamp"
  echo "Original game files restored. Your mods folder was moved aside, not deleted."
}

check_version() {
  [ -f "$game/hollow_knight.exe" ] || stop \
    "This is not the Windows build. In Steam: Properties > Compatibility > force a Proton version, then try again." 2
  # The game version is recognised by the Unity version it was built with: 1.5.78 = 2020.2.2f1.
  local unity
  unity="$(head -c 200 "$game/hollow_knight_Data/globalgamemanagers" | tr -cd '[:print:]' |
    grep -oE '(2020|6000)\.[0-9]+\.[0-9]+f[0-9]+' | head -1 || true)"
  if [[ "$unity" != 2020.2.2* ]]; then
    echo "This game is on the wrong version (built with Unity ${unity:-unknown}). Nothing was changed."
    stop "Steam > Hollow Knight > Properties > Betas > choose 1.5.78.11833, wait for the download, then run this again." 2
  fi
}

# Downloads and checks everything into $temporary, before anything in the game is touched.
download() { # list
  local name checksum url file target
  mkdir -p "$here/downloads" "$temporary/mods"
  while IFS='|' read -r name checksum url; do
    [ -n "$name" ] || continue
    file="$here/downloads/$(basename "$url")"
    if ! echo "$checksum  $file" | sha256sum -c --status 2>/dev/null; then
      echo "Downloading $name"
      curl -fsSL --retry 3 -o "$temporary/part" "$url"
      echo "$checksum  $temporary/part" | sha256sum -c --status ||
        stop "$name did not match its checksum. Nothing was installed."
      mv "$temporary/part" "$file"
    fi
    if [ "$name" = api ]; then target="$temporary/api"; else target="$temporary/mods/$name"; fi
    mkdir -p "$target"
    python3 -I -m zipfile -e "$file" "$target"
  done <<< "$1"
}

# On the first install: keeps every file that is about to be replaced, and a list of the ones that are new.
back_up() {
  [ ! -d "$backup" ] || return 0
  local file name
  mkdir "$backup"
  : > "$backup/.added"
  for file in "$temporary"/api/*; do
    name="$(basename "$file")"
    if [ -e "$managed/$name" ]; then cp -a "$managed/$name" "$backup/"; else echo "$name" >> "$backup/.added"; fi
  done
}

install_mods() {
  local folder name
  cp "$temporary"/api/* "$managed/"
  for folder in "$temporary"/mods/*/; do
    name="$(basename "$folder")"
    mkdir -p "$managed/Mods/$name"
    cp -r "$folder". "$managed/Mods/$name/"
  done
}

case "${1:-}" in
  "" | uninstall) wanted="$api" ;;
  --map-pins) wanted="$api$map_pins" ;;
  *) stop "Usage: ./install.sh [--map-pins | uninstall]" ;;
esac

game="${HK_DIR:-$(find_game)}"
managed="$game/hollow_knight_Data/Managed"
backup="$game/hollow_knight_Data/Managed.unmodded"
[ -n "$game" ] && [ -d "$managed" ] ||
  stop "Hollow Knight was not found. Run it as: HK_DIR=\"/path/to/Hollow Knight\" ./install.sh"
if game_is_running; then stop "Close Hollow Knight first."; fi

if [ "${1:-}" = uninstall ]; then
  uninstall
  exit 0
fi

check_version
for program in curl python3 sha256sum; do
  command -v "$program" >/dev/null || stop "Please install $program first."
done
[ -f "$here/dist/HollowGuide/HollowGuide.dll" ] ||
  stop "dist/HollowGuide/HollowGuide.dll is missing. Download the repository again."

temporary="$(mktemp -d)"
trap 'rm -rf "${temporary:?}"' EXIT
download "$wanted"
cp -r "$here/dist/HollowGuide" "$temporary/mods/"
back_up
install_mods
echo "Installed. Start Hollow Knight from Steam: the mod list with Hollow Guide should show in the top left of the main menu."
