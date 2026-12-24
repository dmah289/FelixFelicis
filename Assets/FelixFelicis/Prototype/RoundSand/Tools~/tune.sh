# tune.sh <name> <variant>...
# Run from the project root, Editor open on scene RoundSand, not in Play. One recompile and one pile run per variant.
#   variant  "Iterations=5,WakeLayers=6,settings.friction=0.35"  bare names are constants in RoundSand.cs, settings.* are SandBoard fields; "-" changes nothing
# RoundSand.cs is put back when the script ends, also when it is interrupted.
HERE="$(cd "$(dirname "$0")" && pwd)"
OUT="${OUT:-$(pwd -W)/Logs/RoundSandProbe}"
F=Assets/FelixFelicis/Prototype/RoundSand/RoundSand.cs
NAME="$1"; shift
mkdir -p "$OUT"; : > "$OUT/$NAME.txt"
cp "$F" "$OUT/RoundSand.base"
trap 'unity command editor.playmode stop --project-path . > /dev/null 2>&1; cp "$OUT/RoundSand.base" "$F"' EXIT
for V in "$@"; do
  unity command editor.playmode stop --project-path . > /dev/null 2>&1
  cp "$OUT/RoundSand.base" "$F"
  PV="-"
  if [ "$V" != "-" ]; then
    for KV in ${V//,/ }; do
      case "$KV" in settings.*) PV="$PV;$KV"; continue;; esac
      grep -q "private const [a-z]* ${KV%%=*} = " "$F" || { echo "no constant ${KV%%=*}" >> "$OUT/$NAME.txt"; continue 2; }
      sed -i "s/\(private const [a-z]* ${KV%%=*} = \)[^;]*;/\1${KV#*=};/" "$F"
    done
  fi
  echo "== $V" >> "$OUT/$NAME.txt"
  bash Assets/Horcrux/Editor/CompileCheck/Tools~/verify.sh --project . --csproj com.FelixFelicis.csproj > "$OUT/verify.log" 2>&1
  grep "verify:" "$OUT/verify.log" >> "$OUT/$NAME.txt"
  grep -q "verify: OK" "$OUT/verify.log" || continue
  unity status --until-ready --project-path . > /dev/null
  unity command editor.playmode start --project-path . > /dev/null; sleep 6
  bash "$HERE/pile.sh" "$NAME" "$PV" "0:1,0:2,0:6,600:0,600:3,600:4,600:7,600:8" "70,110,180,300,599,670,710,780,1000,1500" 9999 > "$OUT/pile.log" 2>&1
  grep -o "ms=[0-9.]* \|[0-9.]*s n=[0-9]*\|slope mean=[0-9]*° p90=[0-9]*° max=[0-9]*°\|awake=[0-9]*\|squash.*\|ms mean.*" "$OUT/pile.log" | paste -sd' ' | sed 's/ \(ms=[0-9.]* \)/\n\1/g' >> "$OUT/$NAME.txt"
  # Sand draining out of the notch between three blocks: must sink flat, not stand as a column.
  bash "$HERE/pile.sh" "${NAME}n" "$PV" "0:7" "60,75,90,110,150,220,320" 9999 0.5 "-1.15,1.55,0.15,2.75" "-1.0,1.6,0.0,2.8" > "$OUT/notch.log" 2>&1
  grep -o "[0-9.]*s n=[0-9]*\|box.*" "$OUT/notch.log" | paste -sd' ' | sed 's/ box n=[0-9]*//g; s/^/notch /' >> "$OUT/$NAME.txt"
  cp "$OUT/W_${NAME}n.png" "$OUT/W_${NAME}n_$((++I)).png" 2> /dev/null
done
echo done >> "$OUT/$NAME.txt"
