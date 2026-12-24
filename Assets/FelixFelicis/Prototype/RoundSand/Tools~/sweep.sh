# sweep.sh <name> <variants>
# Run from the project root with Play running on scene RoundSand. Every variant in one Play, no recompile: the notch
# between three blocks, then the pile, one line of numbers per variant for each. Images: W_<name>n.png, W_<name>.png.
#   variants  as in pile.sh: "-|settings.friction=0.3|settings.friction=0.35;settings.gravity=16"
HERE="$(cd "$(dirname "$0")" && pwd -W)"
export OUT="${OUT:-$(pwd -W)/Logs/RoundSandProbe}"
mkdir -p "$OUT"
# Sand draining out of the notch: the bottom layer must leave first and nothing may sleep in the air.
bash "$HERE/pile.sh" "$1n" "$2" "0:7" "60,75,90,110,150,220,320" 9999 0.4 "-1.15,1.55,0.15,2.75" "-1.0,1.6,0.0,2.8" > "$OUT/$1n.log" 2>&1 || { cat "$OUT/$1n.log"; exit 1; }
bash "$HERE/pile.sh" "$1" "$2" "0:1,0:2,0:6,600:0,600:3,600:4,600:7,600:8" "70,110,180,300,599,670,710,780,1000,1500" 9999 0.4 > "$OUT/$1.log" 2>&1 || { cat "$OUT/$1.log"; exit 1; }
python -X utf8 -I "$HERE/sweep.py" "$OUT" "$1" "$2"
