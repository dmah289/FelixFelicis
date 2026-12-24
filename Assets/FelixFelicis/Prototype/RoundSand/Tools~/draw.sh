# draw.sh
# Run from the project root with Play running on scene RoundSand. SandBoard skips drawing sand that has not changed: checks in
# real frames that what the drawer holds is what the grains are now. Exit 1 when any frame is wrong.
HERE="$(cd "$(dirname "$0")" && pwd -W)"
RESULT="$(MSYS_NO_PATHCONV=1 timeout 150 unity command script run --project-path . --file "$HERE/DrawProbe.cs" --entry DrawProbe.Run --timeout 140)"
echo "$RESULT" | grep -v "^diagnostics\|compileMs\|executeMs\|assemblyName"
echo "$RESULT" | grep -q "restart while asleep" || exit 1
! echo "$RESULT" | grep -q "WRONG=[1-9]"
