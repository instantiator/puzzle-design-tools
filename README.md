# puzzle design tools

Small utilities for generating puzzle content.

## Prerequisites

These scripts assume you are working on a Mac or have access to the following tools:

- [Homebrew](https://brew.sh) (or another package manager for your system)
- `bash` shell
- [DotNet SDK](https://dotnet.microsoft.com/en-us/download)
- [librsvg](https://formulae.brew.sh/formula/librsvg) (provides `rsvg-convert`)

On a Mac, you can install the prerequisites from Homebrew:

```bash
brew cask install dotnet-sdk
brew install librsvg
```

The .NET projects take their build settings from the `dev-qual` submodule, so fetch it before you build:

```bash
git submodule update --init
```

## Dot2DotGenerator

This is a tool to generate simple dot to dot puzzles based on colours, shapes, and sizes.

Input is a json file describing sets of dots, and output is an svg file.

Take a look at `generate-sample-dot2dot.sh` for a usage example.

| colours                        | shapes                         | sizes                          |
| ------------------------------ | ------------------------------ | ------------------------------ |
| ![Letter B picked out by colour](docs/images/dots-01-B.png) | ![Letter E picked out by shape](docs/images/dots-02-E.png) | ![Letter E picked out by size](docs/images/dots-03-E.png) |

## BarrierGridIllusionGenerator

This is an unfinished tool for generating barrier grid illusions, where sliding a striped overlay across an image reveals hidden pictures or movement.

So far it can only draw text to a bitmap. Running it does nothing yet.

## Tests

Each .NET project has an xUnit test project beside it. Run them all with:

```bash
scripts/run-unit-tests.sh
```

To run every check, including formatting and linting, use `dev-qual/scripts/check.sh`. GitHub Actions runs the same checks on pull requests and pushes to `main`.

## scripts

| Script                   | Purpose                                          |
| ------------------------ | ------------------------------------------------ |
| `scripts/pdf-to-pngs.sh` | Converts a PDF into a PNG per page, with shadow. |
| `scripts/run-unit-tests.sh` | Runs the unit tests for every .NET project. |
