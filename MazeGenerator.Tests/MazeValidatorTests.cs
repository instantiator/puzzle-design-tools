using MazeGenerator.DTO;

namespace MazeGenerator.Tests;

public class MazeValidatorTests
{
  // A 5 x 5 maze from the top left to the bottom right, with the given properties added.
  private static MazeData Parse(string properties) =>
    MazeData.FromJson($$"""{ "Width": 5, "Height": 5, "Start": [0, 0], "End": [4, 4], {{properties}} }""");

  [Theory]
  [InlineData(0, 5, 0, 0, 4, 4, "greater than 0")]
  [InlineData(5, -1, 0, 0, 4, 4, "greater than 0")]
  [InlineData(5, 5, 5, 0, 4, 4, "Start is outside")]
  [InlineData(5, 5, 0, 0, 4, -1, "End is outside")]
  [InlineData(5, 5, 2, 2, 2, 2, "different cells")]
  public void Validate_RejectsABadGrid(int width, int height, int startX, int startY, int endX, int endY, string message)
  {
    var data = new MazeData { Width = width, Height = height, Start = new(startX, startY), End = new(endX, endY) };
    Assert.Contains(message, Assert.Throws<InvalidDataException>(() => MazeValidator.Validate(data)).Message);
  }

  [Theory]
  [InlineData("""{ "Height": 5, "Start": [0, 0], "End": [4, 4] }""", "Width is missing")]
  [InlineData("""{ "Width": 5, "Start": [0, 0], "End": [4, 4] }""", "Height is missing")]
  [InlineData("""{ "Width": 5, "Height": 5, "End": [4, 4] }""", "Start is missing")]
  [InlineData("""{ "Width": 5, "Height": 5, "Start": [0, 0], "End": null }""", "End is missing")]
  public void Validate_NamesMissingValues(string json, string message) =>
    Assert.Contains(message, Assert.Throws<InvalidDataException>(() => MazeValidator.Validate(MazeData.FromJson(json))).Message);

  [Theory]
  [InlineData("""[{ "Points": [] }]""", "path 1 has no points")]
  [InlineData("""[{ "Points": [[1, 1]] }, { "Points": [[2, 2], [2, 5]] }]""", "path 2 has a point outside")]
  [InlineData("""[{ "Points": [[1, 1], [2, 2]] }]""", "diagonal segment: [1, 1] to [2, 2]")]
  [InlineData("""[{ "Points": [[1, 1], [3, 1], [2, 1]] }]""", "same cell twice")]
  [InlineData("""[{ "Points": [[1, 1], [1, 1]] }]""", null)]
  public void Validate_ChecksTheShapeOfEveryPath(string paths, string? message)
  {
    foreach (var property in new[] { "RoutePaths", "NonRoutePaths" })
    {
      var error = Record.Exception(() => MazeValidator.Validate(Parse($"\"{property}\": {paths}")));
      if (message == null)
      {
        Assert.Null(error);
      }
      else
      {
        Assert.Contains(message, Assert.IsType<InvalidDataException>(error).Message);
      }
    }
  }

  [Theory]
  [InlineData("""{ "Points": [[1, 0], [1, 2]] }, { "Points": [[0, 1], [2, 1]] }""")] // cross
  [InlineData("""{ "Points": [[1, 0], [1, 2]] }, { "Points": [[3, 3]] }, { "Points": [[1, 2], [2, 2]] }""")] // not consecutive
  [InlineData("""{ "Points": [[1, 2], [1, 0]], "Directional": true }, { "Points": [[1, 2], [2, 2]] }""")] // meets the wrong end
  [InlineData("""{ "Points": [[1, 0], [1, 2]] }, { "Points": [[2, 2], [1, 2]], "Directional": true }""")] // meets the wrong end
  public void Validate_RejectsOverlappingRoutePaths(string paths) => AssertRejected(paths, "overlap");

  [Theory]
  [InlineData("""{ "Points": [[1, 0], [0, 0], [0, 1]] }""", "through the start")]
  [InlineData("""{ "Points": [[2, 2]] }, { "Points": [[0, 0], [0, 1]] }""", "through the start")]
  [InlineData("""{ "Points": [[1, 0], [0, 0]], "Directional": true }""", "through the start")]
  [InlineData("""{ "Points": [[3, 4], [4, 4], [4, 3]] }""", "through the end")]
  [InlineData("""{ "Points": [[4, 3], [4, 4]] }, { "Points": [[2, 2]] }""", "through the end")]
  [InlineData("""{ "Points": [[4, 4], [4, 3]], "Directional": true }""", "through the end")]
  public void Validate_RejectsRoutesThatPassTheStartOrEnd(string paths, string message) => AssertRejected(paths, message);

  [Theory]
  [InlineData("""{ "Points": [[1, 0], [1, 2]] }, { "Points": [[2, 2], [1, 2]] }""")]
  [InlineData("""{ "Points": [[1, 0], [0, 0]] }, { "Points": [[3, 4], [4, 4]], "Directional": true }""")]
  public void Validate_AcceptsPathsThatLeadIntoEachOther(string paths) =>
    MazeValidator.Validate(Parse($"\"RoutePaths\": [{paths}]"));

  [Fact]
  public void Validate_RejectsNonRoutePathsThatTouchTheEnd()
  {
    var data = Parse("""  "NonRoutePaths": [{ "Points": [[4, 2], [4, 4]] }]  """);
    Assert.Contains("must not touch the end", Assert.Throws<InvalidDataException>(() => MazeValidator.Validate(data)).Message);
  }

  private static void AssertRejected(string routePaths, string message)
  {
    var data = Parse($"\"RoutePaths\": [{routePaths}]");
    Assert.Contains(message, Assert.Throws<InvalidDataException>(() => MazeValidator.Validate(data)).Message);
  }
}
