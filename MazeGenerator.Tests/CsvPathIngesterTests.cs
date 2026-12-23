using MazeGenerator.DTO;

namespace MazeGenerator.Tests;

public sealed class CsvPathIngesterTests : IDisposable
{
  private readonly string directory = Directory.CreateTempSubdirectory().FullName;

  public void Dispose() => Directory.Delete(directory, recursive: true);

  // Writes the CSVs beside the definition, then ingests them. Spaces and line breaks separate cells and rows, and dots are blank.
  private MazeData Ingest(string? route, string? nonRoute = null, string json = "{}")
  {
    var data = MazeData.FromJson(json);
    data.RouteCsv = Write("route.csv", route);
    data.NonRouteCsv = Write("non-route.csv", nonRoute);
    CsvPathIngester.Ingest(data, Path.Combine(directory, "maze.json"));
    return data;
  }

  private string? Write(string name, string? grid)
  {
    if (grid != null)
    {
      File.WriteAllText(Path.Combine(directory, name), grid.Replace(' ', ',').Replace(".", ""));
    }
    return grid == null ? null : name;
  }

  private void AssertRejected(string[] messages, string? route, string? nonRoute = null, string json = "{}")
  {
    var error = Assert.Throws<InvalidDataException>(() => Ingest(route, nonRoute, json));
    Assert.All(messages, m => Assert.Contains(m, error.Message));
  }

  [Fact]
  public void Path_TurnsInEveryDirectionAndIncludesItsExit()
  {
    var data = Ingest("""
      I . . . . .
      . R R R D .
      . U . . D .
      . . U . D .
      . . U L L .
      . . . . . O
      """);

    var paths = data.RoutePaths.ToList();
    Assert.All(paths, p => Assert.True(p is { Directional: true, MayBranch: true }));
    Assert.Equal([new(1, 2), new(1, 1), new(4, 1), new(4, 4), new(2, 4), new(2, 2)], Assert.Single(paths).Points);
  }

  [Fact]
  public void Size_ComesFromTheGrid()
  {
    var data = Ingest("I . .\n. . O");
    Assert.Equal((3, 2), (data.Width, data.Height));
    Assert.Equal((new Coordinate(0, 0), new Coordinate(2, 1)), (data.Start, data.End));
    Assert.Empty(data.RoutePaths);
  }

  [Theory]
  [InlineData("I . .\n. R .\n. . O", 2, 1)]
  [InlineData("I . .\n. . D\n. . O", 2, 2)] // straight onto the end
  [InlineData("i . .\n. r .\n. . o", 2, 1)]
  public void Path_CanBeASingleArrow(string route, int exitX, int exitY)
  {
    var path = Assert.Single(Ingest(route).RoutePaths);
    Assert.Equal(2, path.Points.Count());
    Assert.Equal(new Coordinate(exitX, exitY), path.Points.Last());
  }

  [Fact]
  public void Paths_AreOrderedFromLeftToRightThenDownwardsAfterTheJson()
  {
    var data = Ingest("""
      I . . . R .
      . . . . . .
      . R . . . .
      . . . . . .
      . R . . . O
      """, json: """{ "RoutePaths": [{ "Points": [[3, 2]] }] }""");
    Assert.Equal([new(3, 2), new(1, 2), new(1, 4), new(4, 0)], data.RoutePaths.Select(p => p.Points.First()));
  }

  [Fact]
  public void MatchingValuesInTheJson_AreAccepted()
  {
    var data = Ingest("I . .\n. . O", json: """{ "Width": 3, "Height": 2, "Start": [0, 0], "End": [2, 1] }""");
    Assert.Equal((3, 2), (data.Width, data.Height));
  }

  [Fact]
  public void StartAndEnd_CanComeFromTheJson()
  {
    var data = Ingest(". R .\n. . .", json: """{ "Start": [0, 0], "End": [2, 1] }""");
    Assert.Equal((new Coordinate(0, 0), new Coordinate(2, 1)), (data.Start, data.End));
  }

  [Fact]
  public void NonRouteCsv_CanBeUsedAlone()
  {
    var data = Ingest(null, ". R .\n. . .");
    Assert.Equal((3, 2), (data.Width, data.Height));
    Assert.Null(data.Start);
    Assert.Empty(data.RoutePaths);
    Assert.Equal([new(1, 0), new(2, 0)], Assert.Single(data.NonRoutePaths).Points);
  }

  [Fact]
  public void NonRouteCsv_CanBeUsedWithRouteCsv()
  {
    var data = Ingest("I R .\n. . O", ". . .\nR . .", """{ "NonRoutePaths": [{ "Points": [[2, 0]] }] }""");
    Assert.Single(data.RoutePaths);
    Assert.Equal([new(2, 0), new(0, 1)], data.NonRoutePaths.Select(p => p.Points.First()));
  }

  [Fact]
  public void NoCsv_LeavesTheDefinitionAlone()
  {
    var data = Ingest(null, null, """{ "Width": 4, "RoutePaths": [{ "Points": [[1, 1]] }] }""");
    Assert.Equal((4, null, null), (data.Width, data.Height, data.Start));
    Assert.Single(data.RoutePaths);
  }

  [Theory]
  [InlineData("", "route.csv is empty", "Add a row")]
  [InlineData("I . .\n. O", "row 2 has 2 columns, but row 1 has 3", "same width")]
  [InlineData("I . .\n. X O", "B2 [1, 1] contains \"X\"", "Use U, D, L or R")]
  [InlineData("I . . .\n. R D .\n. U L .\n. . . O", "B2 [1, 1] is a closed loop", "Clear or change")]
  [InlineData("I R L .\n. . . O", "is a closed loop", "Clear or change")]
  [InlineData("I . . .\n. R . L\n. . . O", "B2 [1, 1] and D2 [3, 1] both point to C2 [2, 1]", "only one way in")]
  [InlineData("I . D .\n. R R .\n. . U O", "C1 [2, 0] and B2 [1, 1] and C3 [2, 2] all point to C2 [2, 1]", "only one way in")]
  [InlineData("I . . .\nR R D .\n. U L .\n. . . O", "both point to B2 [1, 1]", "only one way in")] // runs into itself
  [InlineData("I . R\n. O .", "C1 [2, 0] points out of the maze", "add a blank row or column")]
  [InlineData("I L .\n. . O", "B1 [1, 0] points to the start, at A1 [0, 0]", "Change its direction")]
  [InlineData("I . I\n. . O", "I appears more than once, at A1 [0, 0] and C1 [2, 0]", "Keep only one")]
  [InlineData("I O .\n. . O", "O appears more than once", "Keep only one")]
  [InlineData(". . .\n. . O", "Start is missing", "Put I in one cell")]
  [InlineData("I . .\n. . .", "End is missing", "Put O in one cell")]
  public void InvalidRouteCsv_IsExplained(string route, string problem, string advice) =>
    AssertRejected(["route.csv", problem, advice], route);

  [Theory]
  [InlineData("""{ "Width": 4 }""", "Width is 4 in the JSON, but 3 in route.csv")]
  [InlineData("""{ "Height": 3 }""", "Height is 3 in the JSON, but 2 in route.csv")]
  [InlineData("""{ "Start": [1, 0] }""", "Start is [1, 0] in the JSON, but A1 [0, 0] in route.csv")]
  [InlineData("""{ "End": [1, 0] }""", "End is [1, 0] in the JSON, but C2 [2, 1] in route.csv")]
  public void Disagreement_IsExplained(string json, string problem) =>
    AssertRejected([problem, "Correct one of them, or remove"], "I . .\n. . O", json: json);

  [Theory]
  [InlineData("I . .\n. . .", "I is only allowed in the RouteCsv. Remove it from A1 [0, 0]")]
  [InlineData(". . .\n. O .", "O is only allowed in the RouteCsv. Remove it from B2 [1, 1]")]
  [InlineData(". .\n. .", "route.csv is 3 x 2, but non-route.csv is 2 x 2. Make them the same size")]
  public void InvalidNonRouteCsv_IsExplained(string nonRoute, string problem) =>
    AssertRejected([problem, "non-route.csv"], "I . .\n. . O", nonRoute);

  [Theory]
  [InlineData("RouteCsv")]
  [InlineData("NonRouteCsv")]
  public void MissingCsv_IsExplained(string property)
  {
    var data = MazeData.FromJson($$"""{ "{{property}}": "missing.csv" }""");
    var error = Assert.Throws<FileNotFoundException>(() => CsvPathIngester.Ingest(data, "maze.json"));
    Assert.StartsWith($"{property} was not found: \"missing.csv\". Correct its path", error.Message);
  }

  [Fact]
  public void LaterColumns_AreNamedLikeASpreadsheet()
  {
    var row = string.Join(' ', Enumerable.Repeat(".", 27));
    AssertRejected(["AB1 [27, 0]"], $"{row} X");
  }
}
