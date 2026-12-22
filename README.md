# puzzle design tools

Small utilities for generating puzzle content.

## Prerequisites

These scripts assume you are working on a Mac or have access to the following tools:

- [Homebrew](https://brew.sh) (or another package manager for your system)
- `bash` shell
- [DotNet SDK](https://dotnet.microsoft.com/en-us/download)
- [librsvg](https://formulae.brew.sh/formula/librsvg) (provides `rsvg-convert`)
- [ImageMagick](https://formulae.brew.sh/formula/imagemagick) (provides `magick`)

On a Mac, you can install the prerequisites from Homebrew:

```bash
brew cask install dotnet-sdk
brew install librsvg imagemagick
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

## MazeGenerator

This is a tool to generate mazes that have exactly one way from the start to the end. You can fix parts of the route, and parts of the dead ends, and it fills in the rest at random.

Input is a json file describing the maze, and output is an svg file, with an optional second svg file that shows the solution.

```bash
dotnet run --project MazeGenerator/MazeGenerator.csproj -- \
  --input sample-data/sample-maze.json \
  --output-maze output/sample-maze.svg \
  --output-solution output/sample-maze-solution.svg
```

Take a look at `generate-sample-maze.sh` for a usage example. Each run gives a different maze, so ask for the maze and its solution together.

| maze | solution |
| ---- | -------- |
| ![Sample maze](docs/images/sample-maze.png) | ![Sample maze with its solution drawn in red](docs/images/sample-maze-solution.png) |

### Maze definition

Property names can be in any case. Each cell is 1cm wide, and coordinates are written as `[x, y]`, counted from `[0, 0]` at the top left.

| Property | Purpose |
| -------- | ------- |
| `Width`, `Height` | The number of columns and rows. Required, unless a CSV is used. |
| `Start`, `End` | The first and last cells of the solution. Required, unless they are in the `RouteCsv`. The end is always a dead end. |
| `OpenExits` | If `true`, the start and end have no outer walls, so a cell in a corner is open on two sides. Has no effect on a cell away from the edge. Defaults to `true`. |
| `RoutePaths` | Paths that the solution follows, in the order they are listed. |
| `NonRoutePaths` | Paths that lead away from the solution. |
| `RouteCsv`, `NonRouteCsv` | CSV files that contain more paths. See [Paths from a CSV](#paths-from-a-csv). |
| `Label` | Text to show beneath the maze, as `{ "Text": "..." }`. |
| `Style` | `WallWidth` and `SolutionWidth` in centimetres, and the CSS colours `WallColour`, `FloorColour`, `SolutionColour`, `StartColour` and `EndColour`. |

Each path has these properties:

| Property | Purpose |
| -------- | ------- |
| `Points` | The corners of the path. Each must be in line with the one before, either across or down. A single point is allowed. |
| `Directional` | If `true`, the solution follows the path from its first point to its last. Defaults to `false`. Has no effect on non-route paths. |
| `MayBranch` | If `false`, nothing joins the path along its length, and its ends continue without forking. Defaults to `true`. |

- Route paths can only meet where one leads into the next.
- Non-route paths can share cells with other paths, to place a dead end exactly, but they can't form a loop or touch the end.
- If no maze fits the paths, the tool explains why and exits with code 1.

### Paths from a CSV

You can draw paths in a spreadsheet and export it as a CSV, where each value is a cell of the maze. Take a look at `2026-mazes/` for examples, and `generate-2026-mazes.sh` to generate them.

```csv
I,,,,
,R,R,D,
,U,,D,
,U,,,
,,,,O
```

| Value | Meaning |
| ----- | ------- |
| `U`, `D`, `L`, `R` | Part of a path. The solution goes up, down, left or right from here. |
| `I`, `O` | The start and end. Only allowed in the `RouteCsv`. |
| blank | Filled in at random. |

- A path begins at an arrow that no other arrow points to. It finishes in the blank cell, or the end, that its last arrow points to.
- If there are several paths, the solution follows them from left to right by where they begin, then from top to bottom. Any `RoutePaths` in the json come first.
- Paths can't loop or merge, so only one arrow can point to each cell.
- Every row must have the same number of columns. If you use both CSVs, they must be the same size.
- The CSV sets the size, start and end. You can repeat them in the json, but they must agree.
- The path of a CSV can be absolute, or relative to the json file, the working directory, or the tool itself.

## BarrierGridIllusionGenerator

This is an unfinished tool for generating barrier grid illusions, where sliding a striped overlay across an image reveals hidden pictures or movement.

So far it can only draw text to a bitmap. Running it does nothing yet.

## PuzzleShared

This library holds the SVG drawing, file finding and CSV reading code that `Dot2DotGenerator` and `MazeGenerator` have in common.

## Tests

Each .NET tool has an xUnit test project beside it. The tests for `PuzzleShared` are in `Dot2DotGenerator.Tests`. Run them all with:

```bash
scripts/run-unit-tests.sh
```

To run every check, including formatting and linting, use `dev-qual/scripts/check.sh`. GitHub Actions runs the same checks on pull requests and pushes to `main`.

## scripts

| Script                   | Purpose                                          |
| ------------------------ | ------------------------------------------------ |
| `scripts/pdf-to-pngs.sh` | Converts a PDF into a PNG per page, with shadow. |
| `scripts/run-unit-tests.sh` | Runs the unit tests for every .NET project. |
