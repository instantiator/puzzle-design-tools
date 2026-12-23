using System.Text.Json;
using PuzzleShared;

namespace Dot2DotGenerator.Tests;

public class JsonHelperTests
{
  private sealed class Definition
  {
    public required string Name { get; set; }
    public DayOfWeek Day { get; set; }
  }

  [Fact]
  public void Parse_IgnoresCase_AndReadsEnumsByName()
  {
    var definition = JsonHelper.Parse<Definition>("""{ "name": "a", "DAY": "friday" }""");
    Assert.Equal(("a", DayOfWeek.Friday), (definition.Name, definition.Day));
  }

  [Theory]
  [InlineData("null")]
  [InlineData("not json")]
  [InlineData("{}")]
  [InlineData("""{ "Name": null }""")]
  [InlineData("""{ "Name": "a", "Day": "Someday" }""")]
  [InlineData("""{ "Name": "a", "Day": 5 }""")]
  public void Parse_RejectsUnusableJson(string json) =>
    Assert.Throws<JsonException>(() => JsonHelper.Parse<Definition>(json));
}
