#!/bin/bash
set -euo pipefail

mkdir -p output

dotnet run --project MazeGenerator/MazeGenerator.csproj -- \
  --input sample-data/sample-maze.json \
  --output-maze output/sample-maze.svg \
  --output-solution output/sample-maze-solution.svg

rsvg-convert --width 600 output/sample-maze.svg --output output/sample-maze.png
rsvg-convert --width 600 output/sample-maze-solution.svg --output output/sample-maze-solution.png
