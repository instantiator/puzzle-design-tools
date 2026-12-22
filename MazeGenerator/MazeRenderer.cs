using MazeGenerator.DTO;
using PuzzleShared;
using Svg;

namespace MazeGenerator;

/// <summary>Draws the parts of a maze as SVG elements, where each cell is 1 unit wide and tall.</summary>
public static class MazeRenderer
{
  /// <summary>The height of the label's row, in cells.</summary>
  public const int LabelHeight = 1;
  // The gap between a start or end circle and the edge of its cell, in cells. It must leave room for half of a wall.
  private const float CIRCLE_MARGIN = 0.15f;

  /// <summary>Draws the floor, then circles at the start and end, then the solution if it is wanted, then the walls on top.</summary>
  public static IEnumerable<SvgPathBasedElement> RenderMaze(Maze maze, MazeStyle style, bool solution)
  {
    yield return RenderFloor(maze, style);
    yield return RenderCircle(maze.Start, style.StartColour);
    yield return RenderCircle(maze.End, style.EndColour);
    if (solution)
    {
      yield return RenderSolution(maze, style);
    }
    yield return RenderWalls(maze, style);
  }

  /// <summary>Draws the label beneath the maze, noting whether it is the solution.</summary>
  public static SvgGroup RenderLabel(LabelData label, MazeStyle style, Maze maze, bool solution) =>
      SvgDrawing.RenderLabel(
          solution ? $"{label.Text} (solution)" : label.Text,
          SvgDrawing.ParsePaint(style.WallColour),
          SvgPaintServer.None,
          maze.Height, maze.Width, LabelHeight);

  private static SvgRectangle RenderFloor(Maze maze, MazeStyle style) => new()
  {
    X = 0,
    Y = 0,
    Width = maze.Width,
    Height = maze.Height,
    Fill = SvgDrawing.ParsePaint(style.FloorColour)
  };

  private static SvgCircle RenderCircle(Coordinate cell, string colour) => new()
  {
    CenterX = cell.X + 0.5f,
    CenterY = cell.Y + 0.5f,
    Radius = 0.5f - CIRCLE_MARGIN,
    Fill = SvgDrawing.ParsePaint(colour)
  };

  private static SvgPolyline RenderSolution(Maze maze, MazeStyle style)
  {
    var centres = new SvgPointCollection();
    centres.AddRange(maze.Solution.SelectMany(c => new SvgUnit[] { c.X + 0.5f, c.Y + 0.5f }));
    return new()
    {
      Points = centres,
      Fill = SvgPaintServer.None,
      Stroke = SvgDrawing.ParsePaint(style.SolutionColour),
      StrokeWidth = (float)style.SolutionWidth,
      StrokeLineCap = SvgStrokeLineCap.Round,
      StrokeLineJoin = SvgStrokeLineJoin.Round
    };
  }

  // One path for every wall, so that translucent colours do not darken where walls meet.
  private static SvgPath RenderWalls(Maze maze, MazeStyle style)
  {
    var walls = maze.Cells.SelectMany(c =>
    {
      // the cells to the north and west have already drawn those walls, except at the edge of the maze
      var sides = maze.GetWalls(c) & (Directions.South | Directions.East | maze.GetOuterSides(c));
      return new[]
      {
        sides.HasFlag(Directions.North) ? $"M{c.X} {c.Y}h1" : "",
        sides.HasFlag(Directions.West) ? $"M{c.X} {c.Y}v1" : "",
        sides.HasFlag(Directions.South) ? $"M{c.X} {c.Y + 1}h1" : "",
        sides.HasFlag(Directions.East) ? $"M{c.X + 1} {c.Y}v1" : ""
      };
    });
    return new()
    {
      PathData = SvgPathBuilder.Parse(string.Concat(walls)),
      Fill = SvgPaintServer.None,
      Stroke = SvgDrawing.ParsePaint(style.WallColour),
      StrokeWidth = (float)style.WallWidth,
      StrokeLineCap = SvgStrokeLineCap.Round
    };
  }
}
