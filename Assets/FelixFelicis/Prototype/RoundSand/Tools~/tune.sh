# tune.sh <name> <variant>...
# Run from the project root, Editor open on scene RoundSand, not in Play. One recompile and one sweep.sh per variant.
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
  bash "$HERE/sweep.sh" "$NAME" "$PV" >> "$OUT/$NAME.txt" 2>&1
  I=$((I + 1)); for W in "${NAME}n" "$NAME"; do cp "$OUT/W_$W.png" "$OUT/W_${W}_$I.png" 2> /dev/null; done
done
echo done >> "$OUT/$NAME.txt"
