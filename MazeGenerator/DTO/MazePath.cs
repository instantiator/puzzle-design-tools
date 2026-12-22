namespace MazeGenerator.DTO;

/// <summary>A continuous section of maze that must be navigable.</summary>
public class MazePath
{
  /// <summary>The corners of the path. Each must be directly across, or directly up or down, from the one before.</summary>
  public required IEnumerable<Coordinate> Points { get; set; }
  /// <summary>Whether the solution must follow the path from its first point to its last. Only applies to route paths.</summary>
  public bool Directional { get; set; }
  /// <summary>Whether other passages may join the path. If not, its ends may continue, but never fork.</summary>
  public bool MayBranch { get; set; } = true;

  /// <summary>
  /// Lists every cell along the path, in order.
  /// NB. A diagonal segment is not followed: <see cref="MazeValidator"/> rejects them.
  /// </summary>
  public List<Coordinate> GetCells()
  {
    var points = Points.ToList();
    var cells = points.Take(1).ToList();
    foreach (var (from, to) in points.Zip(points.Skip(1)))
    {
      var (dx, dy) = (Math.Sign(to.X - from.X), Math.Sign(to.Y - from.Y));
      var length = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
      cells.AddRange(Enumerable.Range(1, length).Select(i => new Coordinate(from.X + i * dx, from.Y + i * dy)));
    }
    return cells;
  }
}
