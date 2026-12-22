#!/bin/bash

mkdir -p output

for maze in FO.20x20 RE.20x20 S.10x15 T.10x10; do
  dotnet run --project MazeGenerator/MazeGenerator.csproj -- \
    --input "2026-mazes/2026.maze.$maze.json" \
    --output-maze "output/2026.maze.$maze.svg" \
    --output-solution "output/2026.maze.$maze.solution.svg"

  rsvg-convert --width 600 "output/2026.maze.$maze.svg" --output "output/2026.maze.$maze.png"
  rsvg-convert --width 600 "output/2026.maze.$maze.solution.svg" --output "output/2026.maze.$maze.solution.png"
done
