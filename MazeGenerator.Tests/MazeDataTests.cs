using System.Text.Json;
using MazeGenerator.DTO;

namespace MazeGenerator.Tests;

public class MazeDataTests
{
  [Fact]
  public void FromJson_IgnoresTheCaseOfPropertyNames()
  {
    var data = MazeData.FromJson("""
      {
        "width": 4, "HEIGHT": 3, "Start": [0, 1], "end": [3, 2], "openExits": false,
        "routePaths": [{ "POINTS": [[1, 1], [2, 1]], "directional": true, "mayBranch": false }],
        "style": { "wallcolour": "blue" }, "label": { "text": "Hello" }
      }
      """);

    Assert.Equal((4, 3), (data.Width, data.Height));
    Assert.Equal((new Coordinate(0, 1), new Coordinate(3, 2)), (data.Start, data.End));
    Assert.False(data.OpenExits);
    var path = Assert.Single(data.RoutePaths);
    Assert.Equal([new(1, 1), new(2, 1)], path.Points);
    Assert.True(path.Directional);
    Assert.False(path.MayBranch);
    Assert.Equal("blue", data.Style.WallColour);
    Assert.Equal("Hello", data.Label?.Text);
  }

  [Fact]
  public void FromJson_AppliesDefaults()
  {
    var data = MazeData.FromJson("""{ "Width": 2, "Height": 2, "Start": [0, 0], "End": [1, 1], "NonRoutePaths": [{ "Points": [[1, 0]] }] }""");

    Assert.Empty(data.RoutePaths);
    Assert.Null(data.Label);
    Assert.True(data.OpenExits);
    Assert.Equal(0.05m, data.Style.WallWidth);
    var path = Assert.Single(data.NonRoutePaths);
    Assert.False(path.Directional);
    Assert.True(path.MayBranch);
  }

  [Theory]
  [InlineData("null")]
  [InlineData("{")]
  [InlineData("""{ "Width": 2, "Height": 2, "Start": [0], "End": [1, 1] }""")]
  [InlineData("""{ "Width": 2, "Height": 2, "Start": [0, 0, 0], "End": [1, 1] }""")]
  [InlineData("""{ "Width": 2, "Height": 2, "Start": { "X": 0, "Y": 0 }, "End": [1, 1] }""")]
  [InlineData("""{ "Width": 2, "Height": 2, "Start": [0, 0], "End": [1, 1], "RoutePaths": [{}] }""")]
  [InlineData("""{ "Width": 2, "Height": 2, "Start": [0, 0], "End": [1, 1], "RoutePaths": [{ "Points": null }] }""")]
  [InlineData("""{ "Width": 2, "Height": 2, "Start": [0, 0], "End": [1, 1], "Style": null }""")]
  public void FromJson_RejectsMalformedDefinitions(string json) =>
    Assert.Throws<JsonException>(() => MazeData.FromJson(json));

  [Theory]
  [InlineData("{}")]
  [InlineData("""{ "Width": null, "Height": null, "Start": null, "End": null, "RoutePaths": null, "NonRoutePaths": null }""")]
  public void FromJson_TreatsNullAsMissing(string json)
  {
    var data = MazeData.FromJson(json);
    Assert.Equal((null, null, null, null), (data.Width, data.Height, data.Start, data.End));
    Assert.Empty(data.RoutePaths);
    Assert.Empty(data.NonRoutePaths);
  }

  [Fact]
  public void Coordinate_IsWrittenAsItIsRead() =>
    Assert.Equal("[3,4]", JsonSerializer.Serialize(new Coordinate(3, 4)));

  [Fact]
  public void GetCells_FollowsEveryDirection()
  {
    var path = new MazePath { Points = [new(1, 1), new(3, 1), new(3, 3), new(2, 3), new(2, 2)] };
    Assert.Equal([new(1, 1), new(2, 1), new(3, 1), new(3, 2), new(3, 3), new(2, 3), new(2, 2)], path.GetCells());
  }

  [Fact]
  public void GetCells_AcceptsASinglePoint() =>
    Assert.Equal([new(1, 1)], new MazePath { Points = [new(1, 1)] }.GetCells());
}
