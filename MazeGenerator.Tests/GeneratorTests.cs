using System.Drawing;
using MazeGenerator.DTO;
using Svg;
using Svg.Pathing;
using MazeCarver = MazeGenerator.MazeGenerator;

namespace MazeGenerator.Tests;

public class GeneratorTests
{
  private static MazeData CreateData() => new()
  {
    Width = 4,
    Height = 3,
    Start = new(0, 1),
    End = new(3, 2),
    Style = new()
    {
      WallWidth = 0.2m,
      WallColour = "blue",
      FloorColour = "white",
      SolutionWidth = 0.1m,
      SolutionColour = "green",
      StartColour = "yellow",
      EndColour = "orange"
    }
  };

  private static SvgDocument Render(MazeData data, bool solution = false) =>
    Generator.Generate(MazeCarver.Generate(data, new Random(1)), data, solution);

  private static void AssertPaint(Color expected, SvgPaintServer actual) =>
    Assert.Equal(expected.ToArgb(), Assert.IsType<SvgColourServer>(actual).Colour.ToArgb());

  [Theory]
  [InlineData(null, 3.2f)]
  [InlineData("Maze", 4.2f)]
  public void Document_FitsTheMazeItsBorderAndItsLabel(string? label, float expectedHeight)
  {
    var data = CreateData();
    data.Label = label == null ? null : new() { Text = label };

    var svg = Render(data);

    Assert.Equal(new SvgUnit(SvgUnitType.Centimeter, 4.2f), svg.Width);
    Assert.Equal(new SvgUnit(SvgUnitType.Centimeter, expectedHeight), svg.Height);
    Assert.Equal(new SvgViewBox(-0.1f, -0.1f, 4.2f, expectedHeight), svg.ViewBox);
  }

  // The start is on the west edge, and the end is in the south east corner.
  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void Walls_AreDrawnWhereverThereIsNoExit(bool openExits)
  {
    var data = CreateData();
    data.OpenExits = openExits;
    var maze = MazeCarver.Generate(data, new Random(1));
    var path = Assert.Single(Generator.Generate(maze, data, false).Children.OfType<SvgPath>());

    // split the drawn lines into the unit lengths that they cover
    var drawn = new HashSet<(float X, float Y, bool Horizontal)>();
    var position = PointF.Empty;
    foreach (var segment in path.PathData)
    {
      var end = segment.End;
      if (segment is not SvgMoveToSegment)
      {
        end = new(float.IsNaN(end.X) ? 0 : end.X, float.IsNaN(end.Y) ? 0 : end.Y);
        end = segment.IsRelative ? new(position.X + end.X, position.Y + end.Y) : end;
        for (var x = position.X; x < end.X; x++) drawn.Add((x, position.Y, true));
        for (var y = position.Y; y < end.Y; y++) drawn.Add((position.X, y, false));
      }
      position = end;
    }

    var expected = maze.Cells.SelectMany(c => new[]
    {
      (Directions.North, (X: (float)c.X, Y: (float)c.Y, true)),
      (Directions.South, (c.X, c.Y + 1, true)),
      (Directions.West, (c.X, c.Y, false)),
      (Directions.East, (c.X + 1, c.Y, false))
    }.Where(w => !maze.GetExits(c).HasFlag(w.Item1)).Select(w => w.Item2)).ToHashSet();
    if (openExits)
    {
      expected.ExceptWith([(0, 1, false), (4, 2, false), (3, 3, true)]);
    }
    Assert.Equal(expected, drawn);
    AssertPaint(Color.Blue, path.Stroke);
    Assert.Equal(0.2f, path.StrokeWidth.Value);
  }

  [Fact]
  public void OpenExits_HasNoEffectAwayFromTheEdge()
  {
    var data = new MazeData { Width = 5, Height = 5, Start = new(1, 1), End = new(3, 3) };
    var open = MazeCarver.Generate(data, new Random(1));
    data.OpenExits = false;
    var closed = MazeCarver.Generate(data, new Random(1));
    Assert.Equal(closed.Cells.Select(closed.GetWalls), open.Cells.Select(open.GetWalls));
  }

  [Fact]
  public void Floor_FillsTheWholeMaze()
  {
    var floor = Assert.Single(Render(CreateData()).Children.OfType<SvgRectangle>());

    Assert.Equal((0f, 0f, 4f, 3f), (floor.X.Value, floor.Y.Value, floor.Width.Value, floor.Height.Value));
    AssertPaint(Color.White, floor.Fill);
  }

  [Fact]
  public void StartAndEnd_AreCirclesInsideTheirCells()
  {
    var circles = Render(CreateData()).Children.OfType<SvgCircle>().ToList();

    Assert.Equal([(0.5f, 1.5f), (3.5f, 2.5f)], circles.Select(c => (c.CenterX.Value, c.CenterY.Value)));
    Assert.All(circles, c => Assert.InRange(c.Radius.Value, 0.25f, 0.4f)); // clear of the walls, which are 0.2 wide
    AssertPaint(Color.Yellow, circles[0].Fill);
    AssertPaint(Color.Orange, circles[1].Fill);
  }

  [Fact]
  public void Solution_IsDrawnThroughTheMiddleOfItsCells()
  {
    var data = CreateData();
    var maze = MazeCarver.Generate(data, new Random(1));

    var line = Assert.Single(Generator.Generate(maze, data, true).Children.OfType<SvgPolyline>());

    Assert.Equal(maze.Solution.SelectMany(c => new[] { c.X + 0.5f, c.Y + 0.5f }), line.Points.Select(p => p.Value));
    AssertPaint(Color.Green, line.Stroke);
    Assert.Equal(0.1f, line.StrokeWidth.Value);
  }

  [Fact]
  public void Solution_IsLeftOutOfTheMaze() =>
    Assert.Empty(Render(CreateData()).Descendants().OfType<SvgPolyline>());

  [Theory]
  [InlineData(false, "Maze")]
  [InlineData(true, "Maze (solution)")]
  public void Label_SaysWhetherItIsTheSolution(bool solution, string expected)
  {
    var data = CreateData();
    data.Label = new() { Text = "Maze" };

    var text = Assert.Single(Render(data, solution).Descendants().OfType<SvgText>());

    Assert.Equal(expected, text.Text);
    AssertPaint(Color.Blue, text.Fill);
    Assert.InRange(text.Y[0].Value, 3, 4);
  }

  [Fact]
  public void Label_IsLeftOutUnlessItIsDefined() =>
    Assert.Empty(Render(CreateData()).Descendants().OfType<SvgText>());
}
