#!/usr/bin/env bash
# Runs inside the container that simulate.sh starts, with the repository at /g.
set -uo pipefail
cp -r /g/tools/sim /sim && cd /sim && dotnet build -c Release -v q -nologo || exit 1

runs=(checks rooms play "play poor" "play broke" "play late" "play nocornifer" "play nolevers" "play needed")
for seed in {1..4}; do runs+=("play wander $seed"); done
for seed in {1..12}; do runs+=("play skips $seed"); done

mkdir results
pids=()
for i in "${!runs[@]}"; do
  # shellcheck disable=SC2086  # the options are separate words
  dotnet bin/Release/net8.0/sim.dll ${runs[$i]} > "results/$i" 2>&1 &
  pids+=($!)
done

failed=0
for i in "${!runs[@]}"; do
  wait "${pids[$i]}" || failed=$((failed + 1))
  echo "== ${runs[$i]}"
  cat "results/$i"
done
if [ "$failed" -gt 0 ]; then
  echo "$failed of ${#runs[@]} runs failed. Look for FAIL or PROBLEM above."
  exit 1
fi
echo "All ${#runs[@]} runs are fine."
