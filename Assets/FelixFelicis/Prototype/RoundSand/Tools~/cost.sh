# cost.sh
# Run from the project root with Play running on scene RoundSand. What sweep.sh and trace.sh do not time: writing the dots
# for the GPU, GC per real frame, the step in which blocks crumble or the gate opens, memory held.
HERE="$(cd "$(dirname "$0")" && pwd -W)"
MSYS_NO_PATHCONV=1 timeout 150 unity command script run --project-path . --file "$HERE/CostProbe.cs" --entry CostProbe.Run --timeout 140 |
  grep -v "^diagnostics\|compileMs\|executeMs\|assemblyName"
