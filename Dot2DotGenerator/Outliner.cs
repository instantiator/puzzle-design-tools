using Svg;

namespace Dot2DotGenerator;

/// <summary>
/// Outlines each contiguous area of grid cells. Cells that only touch at a corner are contiguous.
/// </summary>
public class Outliner(IEnumerable<int[]> points)
{
  /// <summary>
  /// Finds the closed loops around each area, and around any holes inside it.
  /// Each loop lists its corners in grid units, where cell (x, y) spans (x, y) to (x + 1, y + 1).
  /// </summary>
  public List<List<(int X, int Y)>> GetOutlines()
  {
    var edges = GetEdges();
    var remaining = new HashSet<Edge>(edges);
    var outlines = new List<List<(int X, int Y)>>();
    while (remaining.Count > 0)
    {
      var corners = new List<(int X, int Y)>();
      var start = remaining.First();
      var edge = start;
      do
      {
        remaining.Remove(edge);
        // turning left first keeps cells that touch at a corner inside the same outline
        var next = new[] { edge.Left, edge.Ahead, edge.Right }.First(edges.Contains);
        if (next != edge.Ahead)
        {
          corners.Add((next.X, next.Y));
        }
        edge = next;
      } while (edge != start);
      outlines.Add(corners);
    }
    return outlines;
  }

  /// <summary>Draws the outlines as unfilled lines, with cells of the given size.</summary>
  public SvgGroup AsSvg(OutlineData style, DotPalette palette, float columnWidth, float rowHeight)
  {
    // resolved once, so that a random colour is the same for every outline
    var stroke = new DotColour { Rules = [style.Colour] }.AsPaint(palette);
    var group = new SvgGroup();
    foreach (var outline in GetOutlines())
    {
      var corners = new SvgPointCollection();
      foreach (var (x, y) in outline)
      {
        corners.Add(x * columnWidth);
        corners.Add(y * rowHeight);
      }
      group.Children.Add(new SvgPolygon()
      {
        Points = corners,
        Fill = SvgPaintServer.None,
        StrokeWidth = (float)style.Width,
        StrokeLineJoin = SvgStrokeLineJoin.Round,
        Stroke = stroke
      });
    }
    return group;
  }

  // The sides of every cell that has no neighbour on that side, running clockwise around the cell.
  private HashSet<Edge> GetEdges()
  {
    var cells = points.Select(p => (X: p[0], Y: p[1])).ToHashSet();
    var edges = new HashSet<Edge>();
    foreach (var (x, y) in cells)
    {
      if (!cells.Contains((x, y - 1))) edges.Add(new Edge(x, y, 1, 0));
      if (!cells.Contains((x + 1, y))) edges.Add(new Edge(x + 1, y, 0, 1));
      if (!cells.Contains((x, y + 1))) edges.Add(new Edge(x + 1, y + 1, -1, 0));
      if (!cells.Contains((x - 1, y))) edges.Add(new Edge(x, y + 1, 0, -1));
    }
    return edges;
  }

  // A unit-length edge that starts at (X, Y) and runs in the direction (DX, DY).
  private readonly record struct Edge(int X, int Y, int DX, int DY)
  {
    public Edge Ahead => new(X + DX, Y + DY, DX, DY);
    public Edge Left => new(X + DX, Y + DY, DY, -DX);
    public Edge Right => new(X + DX, Y + DY, -DY, DX);
  }
}
