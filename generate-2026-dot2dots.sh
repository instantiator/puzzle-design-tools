#!/bin/bash
set -euo pipefail

mkdir -p output

for puzzle in S.eden A.avery V.ernie E.harriet C.morgan; do
  dotnet run --project Dot2DotGenerator/Dot2DotGenerator.csproj -- \
    --input "2026-dot2dots/2026.$puzzle.json" \
    --output "output/2026.dot2dot.$puzzle.svg"

  rsvg-convert --width 600 --background-color white "output/2026.dot2dot.$puzzle.svg" --output "output/2026.dot2dot.$puzzle.png"
done
