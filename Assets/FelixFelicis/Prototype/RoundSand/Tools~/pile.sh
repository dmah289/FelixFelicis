# pile.sh <name> <variants> <pops> <frames> <gateStep> [zoom] [view] [box]
#   view, box "x0,y0,x1,y1" on the board: view is the area of the close-ups, box adds a line measuring the pile inside it
# Run from the project root with Play running on scene RoundSand. Prints one line per measured frame, writes a close-up grid.
#   variants  "settings.friction=0.3;settings.gravity=16|settings.friction=0.35"  serialized paths on SandBoard, "-" keeps the scene
#   pops      "0:1,0:2,600:0"   step:block index
#   frames    "70,110,300"      steps to measure and capture
#   gateStep  step the funnel gate opens; 9999 keeps it shut
HERE="$(cd "$(dirname "$0")" && pwd -W)"
OUT="${OUT:-$(pwd -W)/Logs/RoundSandProbe}"
mkdir -p "$OUT"; rm -f "$OUT/P_$1_"*.png
MSYS_NO_PATHCONV=1 timeout 290 unity command script run --project-path . --file "$HERE/PileProbe.cs" --entry PileProbe.Run \
  --args "[\"$OUT\",\"$1\",\"$2\",\"$3\",\"$4\",$5,\"${8:--}\"]" --timeout 280 > "$OUT/$1.raw" 2>&1 || { cat "$OUT/$1.raw"; exit 1; }
grep -q "NOT IN PLAY" "$OUT/$1.raw" && { echo "NOT IN PLAY: nothing measured"; exit 1; }
grep -v "^diag\|compileMs\|assembly\|executeMs" "$OUT/$1.raw"
sleep 0.5
python -X utf8 -I "$HERE/pile.py" "$OUT" "$1" "${6:-1}" ${7:+"$7"}
