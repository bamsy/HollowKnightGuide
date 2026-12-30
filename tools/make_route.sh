#!/usr/bin/env bash
# Rebuilds src/Data/guide.json from tools/route/milestones.py and the data in tools/work, then tests the result.
set -euo pipefail
export PYTHONHASHSEED=0 # the same route on every run
tools="$(cd "$(dirname "$0")" && pwd)"
python="$tools/work/venv/bin/python"
[ -x "$python" ] || { echo "Run tools/setup.sh first."; exit 1; }

for script in build_graph check_milestones check_route place_items write_guide add_gates add_farms add_room_maps; do
  "$python" "$tools/route/$script.py"
done
"$tools/simulate.sh"
