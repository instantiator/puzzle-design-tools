using MazeGenerator.DTO;
using PuzzleShared;
using Svg;
using Svg.Pathing;

namespace MazeGenerator;

/// <summary>Draws the parts of a maze as SVG elements, where each cell is 1 unit wide and tall.</summary>
public static class MazeRenderer
{
  /// <summary>The height of the label's row, in cells.</summary>
  public const int LabelHeight = 1;

  /// <summary>Draws the floor, then the solution if it is wanted, then the walls on top.</summary>
  public static IEnumerable<SvgPathBasedElement> RenderMaze(Maze maze, MazeStyle style, bool solution)
  {
    yield return RenderFloor(new(0, 0), maze.Width, maze.Height, style.FloorColour);
    yield return RenderFloor(maze.Start, 1, 1, style.StartColour);
    yield return RenderFloor(maze.End, 1, 1, style.EndColour);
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

  private static SvgRectangle RenderFloor(Coordinate corner, int width, int height, string colour) => new()
  {
    X = corner.X,
    Y = corner.Y,
    Width = width,
    Height = height,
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
