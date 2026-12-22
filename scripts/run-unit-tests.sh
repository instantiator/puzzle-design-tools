#!/usr/bin/env bash
# Runs the unit tests for every project in the solution.
set -euo pipefail

cd "$(dirname "$0")/.."
dotnet test --nologo
