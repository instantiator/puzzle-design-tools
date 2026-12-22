using MazeGenerator.DTO;
using PuzzleShared;
using MazeCarver = MazeGenerator.MazeGenerator;

namespace MazeGenerator.Tests;

public class Mazes2026Tests
{
  private static readonly string DIRECTORY = Path.Combine(AppContext.BaseDirectory, "2026-mazes");

  [Theory]
  [InlineData("FO.20x20", 2)]
  [InlineData("RE.20x20", 2)]
  [InlineData("S.10x15", 1)]
  [InlineData("T.10x10", 1)]
  public void Solution_FollowsEveryArrow(string name, int pathCount)
  {
    var definition = Path.Combine(DIRECTORY, $"2026.maze.{name}.json");
    var data = MazeData.FromJson(File.ReadAllText(definition));
    CsvPathIngester.Ingest(data, definition);
    Assert.Equal(pathCount, data.RoutePaths.Count());

    var grid = FileHelper.ReadCsv(Path.Combine(DIRECTORY, data.RouteCsv!));
    var arrowCount = grid.SelectMany(row => row).Count(value => value is "U" or "D" or "L" or "R");
    Assert.All(Enumerable.Range(0, 20), seed =>
    {
      var solution = MazeCarver.Generate(data, new Random(seed)).Solution;
      var arrows = solution.Zip(solution.Skip(1)).Where(s => grid[s.First.Y][s.First.X] is not ("" or "I" or "O")).ToList();
      Assert.Equal(arrowCount, arrows.Count);
      Assert.All(arrows, s => Assert.Equal(grid[s.First.Y][s.First.X], GetArrow(s.First, s.Second)));
    });
  }

  private static string GetArrow(Coordinate from, Coordinate to) => (to.X - from.X, to.Y - from.Y) switch
  {
    (0, -1) => "U",
    (0, 1) => "D",
    (-1, 0) => "L",
    _ => "R"
  };
}
