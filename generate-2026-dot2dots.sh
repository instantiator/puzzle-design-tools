#!/bin/bash

mkdir -p output

dotnet run --project Dot2DotGenerator/Dot2DotGenerator.csproj \
--input 2026-game-data/2026.C.eden.json \
--output output/2026.C.eden.svg

rsvg-convert --width 600 output/2026.C.eden.svg --output output/2026.C.eden.png

dotnet run --project Dot2DotGenerator/Dot2DotGenerator.csproj \
--input 2026-game-data/2026.A.avery.json \
--output output/2026.A.avery.svg

rsvg-convert --width 600 output/2026.A.avery.svg --output output/2026.A.avery.png

