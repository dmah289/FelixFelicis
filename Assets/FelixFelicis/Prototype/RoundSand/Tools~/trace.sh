# trace.sh <name> [baseline name] [passes]
# Run from the project root with Play running on scene RoundSand, as the first probe of that Play: wall order, and with it
# the exact bits, depends on what ran before. Hashes every grain after every step of six scenarios into <name>.trace,
# prints cost per scenario; with a baseline, says where the two traces part.
HERE="$(cd "$(dirname "$0")" && pwd -W)"
OUT="${OUT:-$(pwd -W)/Logs/RoundSandProbe}"
mkdir -p "$OUT"; rm -f "$OUT/$1.trace"
MSYS_NO_PATHCONV=1 timeout 290 unity command script run --project-path . --file "$HERE/TraceProbe.cs" --entry TraceProbe.Run \
  --args "[\"$OUT/$1.trace\",${3:-1}]" --timeout 280 > "$OUT/$1.cost" 2>&1 || { cat "$OUT/$1.cost"; exit 1; }
grep "ms mean\|NOT IN PLAY" "$OUT/$1.cost"
[ -s "$OUT/$1.trace" ] || { echo "no trace written"; exit 1; }
[ -n "${2:-}" ] || exit 0
if cmp -s "$OUT/$1.trace" "$OUT/$2.trace"; then echo "SAME as $2: $(wc -l < "$OUT/$1.trace") lines"; exit 0; fi
echo "DIFFERS from $2 on $(diff "$OUT/$2.trace" "$OUT/$1.trace" | grep -c '^>') lines, first in each scenario:"
diff "$OUT/$2.trace" "$OUT/$1.trace" | grep '^>' | awk '!seen[$2 $3]++'
exit 1
