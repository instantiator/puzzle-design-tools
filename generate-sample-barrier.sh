#!/bin/bash
set -euo pipefail

mkdir -p output

for sample in SEA images; do
  dotnet run --project BarrierGridIllusionGenerator/BarrierGridIllusionGenerator.csproj -- \
    --input "sample-data/sample-barrier-$sample.json" \
    --output-composite "output/sample-barrier-$sample-composite.png" \
    --output-barrier "output/sample-barrier-$sample-barrier.png"
done
