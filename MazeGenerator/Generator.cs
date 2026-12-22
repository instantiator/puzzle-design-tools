using MazeGenerator.DTO;
using PuzzleShared;
using Svg;

namespace MazeGenerator;

/// <summary>Puts a maze and its label together as an SVG.</summary>
public static class Generator
{
  /// <summary>Draws the maze at 1cm per cell, optionally with its solution. The border's walls add their thickness to the size.</summary>
  public static SvgDocument Generate(Maze maze, MazeData data, bool solution)
  {
    var wallWidth = (float)data.Style.WallWidth;
    var height = data.Label == null ? maze.Height : maze.Height + MazeRenderer.LabelHeight;
    // walls are centred on the edges of cells, so half of the border lies outside the grid
    var svg = SvgDrawing.CreateDocument(-wallWidth / 2, -wallWidth / 2, maze.Width + wallWidth, height + wallWidth);

    foreach (var element in MazeRenderer.RenderMaze(maze, data.Style, solution))
    {
      svg.Children.Add(element);
    }
    if (data.Label != null)
    {
      svg.Children.Add(MazeRenderer.RenderLabel(data.Label, data.Style, maze, solution));
    }
    return svg;
  }
}
