#!/bin/bash

mkdir -p output

dotnet run --project Dot2DotGenerator/Dot2DotGenerator.csproj \
--input 2026-game-data/2026.C.eden.json \
--output output/2026.C.eden.svg

dotnet run --project Dot2DotGenerator/Dot2DotGenerator.csproj \
--input 2026-game-data/2026.A.avery.json \
--output output/2026.A.avery.svg

dotnet run --project Dot2DotGenerator/Dot2DotGenerator.csproj \
--input 2026-game-data/2026.V.ernie.json \
--output output/2026.V.ernie.svg

dotnet run --project Dot2DotGenerator/Dot2DotGenerator.csproj \
--input 2026-game-data/2026.E.harriet.json \
--output output/2026.E.harriet.svg

dotnet run --project Dot2DotGenerator/Dot2DotGenerator.csproj \
--input 2026-game-data/2026.S.morgan.json \
--output output/2026.S.morgan.svg

rsvg-convert --width 600 --background-color white output/2026.C.eden.svg --output output/2026.C.eden.png
rsvg-convert --width 600 --background-color white output/2026.A.avery.svg --output output/2026.A.avery.png
rsvg-convert --width 600 --background-color white output/2026.V.ernie.svg --output output/2026.V.ernie.png
rsvg-convert --width 600 --background-color white output/2026.E.harriet.svg --output output/2026.E.harriet.png
rsvg-convert --width 600 --background-color white output/2026.S.morgan.svg --output output/2026.S.morgan.png