using MazeGenerator.DTO;
using PuzzleShared;

namespace MazeGenerator;

/// <summary>
/// Reads maze paths that are drawn as arrows in a CSV, where each value is a cell of the maze:
/// - U, D, L or R is part of a path, and points to the cell that comes next.
/// - I and O are the start and end. They only belong in the route CSV.
/// A path begins at an arrow that nothing points to, and finishes at the first cell it reaches that is not an arrow.
/// </summary>
public static class CsvPathIngester
{
  private static readonly Dictionary<string, (int DX, int DY)> ARROWS = new()
  {
    ["U"] = (0, -1),
    ["D"] = (0, 1),
    ["L"] = (-1, 0),
    ["R"] = (1, 0)
  };
  private const string START = "I";
  private const string END = "O";

  /// <summary>
  /// Adds the size, start, end and paths from the definition's CSVs to <paramref name="data"/>. Does nothing if it has no CSVs.
  /// Relative CSV paths are looked up from <paramref name="inputPath"/>, the definition's own path.
  /// Throws <see cref="InvalidDataException"/> if a CSV is invalid, or disagrees with the definition.
  /// </summary>
  public static void Ingest(MazeData data, string inputPath)
  {
    var route = data.RouteCsv == null ? null : ReadGrid(data.RouteCsv, nameof(data.RouteCsv), inputPath);
    var nonRoute = data.NonRouteCsv == null ? null : ReadGrid(data.NonRouteCsv, nameof(data.NonRouteCsv), inputPath);
    if (route != null && nonRoute != null)
    {
      Require((route.Width, route.Height) == (nonRoute.Width, nonRoute.Height),
          $"{route.Name} is {route.Width} x {route.Height}, but {nonRoute.Name} is {nonRoute.Width} x {nonRoute.Height}. Make them the same size.");
    }

    foreach (var grid in new[] { route, nonRoute }.OfType<Grid>())
    {
      data.Width = Combine(data.Width, grid.Width, "Width", $"{grid.Width}", grid);
      data.Height = Combine(data.Height, grid.Height, "Height", $"{grid.Height}", grid);
    }

    if (route != null)
    {
      data.Start = FindMarker(route, START, "Start", data.Start);
      data.End = FindMarker(route, END, "End", data.End);
      data.RoutePaths = [.. data.RoutePaths, .. TracePaths(route)];
    }

    if (nonRoute != null)
    {
      foreach (var marker in new[] { START, END })
      {
        var cells = nonRoute.Find(marker);
        Require(cells.Count == 0, $"{nonRoute.Name}: {marker} is only allowed in the RouteCsv. Remove it from {Describe(cells)}.");
      }
      data.NonRoutePaths = [.. data.NonRoutePaths, .. TracePaths(nonRoute)];
    }
  }

  private static Grid ReadGrid(string csvPath, string property, string inputPath)
  {
    var path = FileHelper.LocateFile(csvPath, inputPath)
        ?? throw new InvalidDataException($"{property} was not found: \"{csvPath}\". Correct its path, or put the file beside {inputPath}.");
    var name = Path.GetFileName(path);
    var rows = FileHelper.ReadCsv(path);
    Require(rows.Count > 0, $"{name} is empty. Add a row for each row of the maze.");

    foreach (var (y, row) in rows.Index())
    {
      Require(row.Length == rows[0].Length,
          $"{name}: row {y + 1} has {row.Length} columns, but row 1 has {rows[0].Length}. Add or remove cells so that every row is the same width.");
    }

    var cells = rows.SelectMany((row, y) => row.Select((value, x) => (Cell: new Coordinate(x, y), Value: value.ToUpperInvariant())))
        .Where(c => c.Value != "").ToDictionary(c => c.Cell, c => c.Value);
    foreach (var (cell, value) in cells)
    {
      Require(ARROWS.ContainsKey(value) || value is START or END,
          $"{name}: {Describe(cell)} contains \"{value}\". Use U, D, L or R for a path, I for the start, O for the end, or leave it blank.");
    }
    return new Grid(name, rows[0].Length, rows.Count, cells);
  }

  private static Coordinate FindMarker(Grid grid, string marker, string property, Coordinate? fromJson)
  {
    var cells = grid.Find(marker);
    Require(cells.Count <= 1, $"{grid.Name}: {marker} appears more than once, at {Describe(cells)}. Keep only one.");
    if (cells.Count == 1)
    {
      return Combine(fromJson, cells[0], property, Describe(cells[0]), grid);
    }
    return fromJson
        ?? throw new InvalidDataException($"{grid.Name}: {property} is missing. Put {marker} in one cell, or set {property} in the JSON.");
  }

  // The JSON can repeat what is in the CSV, but not contradict it.
  private static T Combine<T>(T? fromJson, T fromCsv, string property, string description, Grid grid) where T : struct
  {
    Require(fromJson == null || fromJson.Equals(fromCsv),
        $"{property} is {fromJson} in the JSON, but {description} in {grid.Name}. Correct one of them, or remove {property} from the JSON.");
    return fromCsv;
  }

  // Reads the paths from left to right, by where they begin, so that a route follows letters in the order they are read.
  private static List<MazePath> TracePaths(Grid grid)
  {
    var next = grid.Cells.Where(c => ARROWS.ContainsKey(c.Value))
        .ToDictionary(c => c.Key, c => new Coordinate(c.Key.X + ARROWS[c.Value].DX, c.Key.Y + ARROWS[c.Value].DY));
    CheckArrows(grid, next);

    var paths = new List<MazePath>();
    var untraced = next.Keys.ToHashSet();
    foreach (var first in next.Keys.Except(next.Values).OrderBy(c => c.X).ThenBy(c => c.Y))
    {
      var points = new List<Coordinate> { first };
      var cell = first;
      while (untraced.Remove(cell))
      {
        var following = next[cell];
        // the path only needs a point where it turns, and where it finishes
        if (!next.ContainsKey(following) || grid.Cells[following] != grid.Cells[cell])
        {
          points.Add(following);
        }
        cell = following;
      }
      paths.Add(new MazePath { Points = points, Directional = true });
    }

    Require(untraced.Count == 0,
        $"{grid.Name}: the path through {Describe(untraced.FirstOrDefault())} is a closed loop. Clear or change one of its arrows, so that it has a beginning and an end.");
    return paths;
  }

  private static void CheckArrows(Grid grid, Dictionary<Coordinate, Coordinate> next)
  {
    foreach (var (cell, target) in next)
    {
      Require(target.X >= 0 && target.X < grid.Width && target.Y >= 0 && target.Y < grid.Height,
          $"{grid.Name}: {Describe(cell)} points out of the maze. Change its direction, or add a blank row or column for the path to finish in.");
      Require(grid.Cells.GetValueOrDefault(target) != START,
          $"{grid.Name}: {Describe(cell)} points to the start, at {Describe(target)}. Change its direction, or move the start.");
    }
    foreach (var entrances in next.GroupBy(n => n.Value, n => n.Key))
    {
      Require(entrances.Count() == 1,
          $"{grid.Name}: {Describe(entrances)} {(entrances.Count() == 2 ? "both" : "all")} point to {Describe(entrances.Key)}, so a path loops or merges. Change them so that each cell has only one way in.");
    }
  }

  private static string Describe(IEnumerable<Coordinate> cells) => string.Join(" and ", cells.Select(Describe));

  // Names a cell as a spreadsheet would, as well as by its coordinate, eg. C2 [2, 1].
  private static string Describe(Coordinate cell)
  {
    var column = "";
    for (var x = cell.X + 1; x > 0; x = (x - 1) / 26)
    {
      column = (char)('A' + (x - 1) % 26) + column;
    }
    return $"{column}{cell.Y + 1} {cell}";
  }

  private static void Require(bool condition, string message)
  {
    if (!condition)
    {
      throw new InvalidDataException(message);
    }
  }

  // The values of a CSV, in upper case and without its blank cells.
  private sealed record Grid(string Name, int Width, int Height, Dictionary<Coordinate, string> Cells)
  {
    public List<Coordinate> Find(string value) => [.. Cells.Where(c => c.Value == value).Select(c => c.Key)];
  }
}
