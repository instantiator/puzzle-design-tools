using System.Text.Json;
using Svg;

namespace Dot2DotGenerator.Tests;

public sealed class GeneratorTests : IDisposable
{
  private readonly string directory = Directory.CreateTempSubdirectory().FullName;

  private string InputPath => Path.Combine(directory, "input.json");

  public void Dispose() => Directory.Delete(directory, recursive: true);

  private static DotSet CreateDotSet(params int[][] points) => new()
  {
    Shape = new() { Rules = ["circle"] },
    Colour = new() { Rules = ["black"] },
    Points = [.. points],
    MinSize = 0.5f,
    MaxSize = 0.5f
  };

  private static InputDefinition CreateInputs() => new()
  {
    Columns = 3,
    Rows = 2,
    ColumnWidth = 2,
    RowHeight = 4,
    DotSets = [CreateDotSet([0, 0], [2, 1])]
  };

  private SvgDocument Generate(InputDefinition inputs) => Generator.Generate(inputs, InputPath);

  [Fact]
  public void Generate_CentresDotsInTheirCells()
  {
    var centres = Generate(CreateInputs()).Descendants().OfType<SvgCircle>().Select(c => (c.CenterX.Value, c.CenterY.Value));
    Assert.Equal([(1f, 2f), (5f, 6f)], centres);
  }

  [Fact]
  public void Generate_SizesTheDocumentToTheGrid()
  {
    var svg = Generate(CreateInputs());
    Assert.Equal(new SvgUnit(SvgUnitType.Centimeter, 6), svg.Width);
    Assert.Equal(new SvgUnit(SvgUnitType.Centimeter, 8), svg.Height);
  }

  [Fact]
  public void Label_AddsARowBeneathTheGrid()
  {
    var inputs = CreateInputs();
    inputs.Label = new() { Text = "Avery" };

    var svg = Generate(inputs);

    Assert.Equal(12, svg.Height.Value);
    Assert.Equal("Avery", Assert.Single(svg.Descendants().OfType<SvgText>()).Text);
  }

  [Fact]
  public void Remainder_FillsOnlyTheUnusedCells()
  {
    var inputs = CreateInputs();
    inputs.Remainder = CreateDotSet();

    var centres = Generate(inputs).Descendants().OfType<SvgCircle>().Select(c => (c.CenterX, c.CenterY)).ToList();

    Assert.Equal(6, centres.Count);
    Assert.Equal(6, centres.Distinct().Count());
  }

  [Theory]
  [InlineData("{}", 0)]
  [InlineData("""{ "Outlines": null }""", 0)]
  [InlineData("""{ "Outlines": {} }""", 0.05f)]
  [InlineData("""{ "Outlines": { "Width": 0.2 } }""", 0.2f)]
  public void Outlines_AreDrawnOnlyWhenConfigured(string json, float expectedWidth)
  {
    var inputs = CreateInputs();
    inputs.DotSets = [CreateDotSet([0, 0])];
    inputs.Outlines = JsonSerializer.Deserialize<InputDefinition>(json)?.Outlines;

    var widths = Generate(inputs).Descendants().OfType<SvgPolygon>().Select(p => p.StrokeWidth.Value);

    Assert.Equal(expectedWidth == 0 ? [] : [expectedWidth], widths);
  }

  [Fact]
  public void PointCsv_AddsCellsWithPositiveNumbers()
  {
    File.WriteAllText(Path.Combine(directory, "points.csv"), "0,0,0\n1,0,x\n,2,-1\n");
    var dotSet = CreateDotSet([5, 5]);
    dotSet.PointCsv = "points.csv";

    Assert.Equal([[5, 5], [0, 1], [1, 2]], Generator.GetDotSetPoints(dotSet, InputPath));
  }

  [Fact]
  public void PointCsv_IncludesCellsInTheFirstRow()
  {
    File.WriteAllText(Path.Combine(directory, "points.csv"), "1,0\n0,1\n");
    var dotSet = CreateDotSet();
    dotSet.PointCsv = "points.csv";

    Assert.Equal([[0, 0], [1, 1]], Generator.GetDotSetPoints(dotSet, InputPath));
  }

  [Fact]
  public void Jitter_MovesDotsWithinItsRange()
  {
    var inputs = CreateInputs();
    int[] cell = [0, 0];
    inputs.DotSets = [CreateDotSet([.. Enumerable.Repeat(cell, 200)])];
    inputs.DotSets[0].MinJitter = 0.1f;
    inputs.DotSets[0].MaxJitter = 0.3f;

    var dots = Generate(inputs).Descendants().OfType<SvgCircle>().ToList();

    Assert.All(dots, d => Assert.InRange(d.CenterX.Value, 1.0999f, 1.3001f));
    Assert.All(dots, d => Assert.InRange(d.CenterY.Value, 2.0999f, 2.3001f));
    Assert.True(dots.Select(d => d.CenterX.Value).Distinct().Count() > 1);
  }

  [Fact]
  public void MissingPointCsv_Throws()
  {
    var dotSet = CreateDotSet();
    dotSet.PointCsv = "missing.csv";
    Assert.Throws<FileNotFoundException>(() => Generator.GetDotSetPoints(dotSet, InputPath));
  }

  [Fact]
  public void GetRandomSize_StaysWithinRange() =>
    Assert.All(Enumerable.Range(0, 500), _ => Assert.InRange(Generator.GetRandomSize(-0.1f, 0.3f), -0.1f, 0.3f));
}
