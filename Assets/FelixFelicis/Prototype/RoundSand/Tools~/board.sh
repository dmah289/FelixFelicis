# board.sh [staggers] [gateStep] [last]
# Run from the project root with Play running on scene RoundSand. Pops every block, opens the gate, checks every grain is counted.
#   staggers  "0,36"  one run each: 0 pops all blocks at once, n pops one block every n steps
HERE="$(cd "$(dirname "$0")" && pwd -W)"
MSYS_NO_PATHCONV=1 timeout 150 unity command script run --project-path . --file "$HERE/BoardProbe.cs" --entry BoardProbe.Run \
  --args "[\"${1:-0,36}\",${2:-500},${3:-1100}]" --timeout 140
