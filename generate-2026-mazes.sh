#!/bin/bash
set -euo pipefail

mkdir -p output

for maze in FO.20x20 RE.20x20 S.10x15 T.10x10; do
  dotnet run --project MazeGenerator/MazeGenerator.csproj -- \
    --input "2026-mazes/2026.maze.$maze.json" \
    --output-maze "output/2026.maze.$maze.blank.svg" \
    --output-solution "output/2026.maze.$maze.solution.svg"

  rsvg-convert --width 600 --background-color white "output/2026.maze.$maze.blank.svg" --output "output/2026.maze.$maze.blank.png"
  magick "output/2026.maze.$maze.blank.png" -bordercolor '#ffffff' -border 20 "output/2026.maze.$maze.blank.png"

  rsvg-convert --width 600 --background-color white "output/2026.maze.$maze.solution.svg" --output "output/2026.maze.$maze.solution.png"
  magick "output/2026.maze.$maze.solution.png" -bordercolor '#ffffff' -border 20 "output/2026.maze.$maze.solution.png"
done
