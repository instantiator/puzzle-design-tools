namespace MazeGenerator.DTO;

/// <summary>The sides of a cell that can be passed through.</summary>
[Flags]
public enum Directions
{
  /// <summary>Walls on every side.</summary>
  None = 0,
  /// <summary>Towards y = 0.</summary>
  North = 1,
  /// <summary>Away from x = 0.</summary>
  East = 2,
  /// <summary>Away from y = 0.</summary>
  South = 4,
  /// <summary>Towards x = 0.</summary>
  West = 8
}

/// <summary>A grid of cells with thin walls between them. Every wall is closed to begin with.</summary>
public class Maze(int width, int height, Coordinate start, Coordinate end)
{
  private static readonly (Directions Direction, int DX, int DY)[] STEPS =
  [
    (Directions.North, 0, -1), (Directions.East, 1, 0), (Directions.South, 0, 1), (Directions.West, -1, 0)
  ];

  private readonly Directions[,] exits = new Directions[width, height];

  /// <summary>The number of columns.</summary>
  public int Width => width;
  /// <summary>The number of rows.</summary>
  public int Height => height;
  /// <summary>The cell where the solution begins.</summary>
  public Coordinate Start => start;
  /// <summary>The cell where the solution finishes.</summary>
  public Coordinate End => end;
  /// <summary>Every cell on the way from the start to the end, in order.</summary>
  public IReadOnlyList<Coordinate> Solution { get; init; } = [];

  /// <summary>Whether the start and end are open to the outside, on every side that is on the edge of the maze.</summary>
  public bool OpenExits { get; init; }

  /// <summary>Every cell in the grid.</summary>
  public IEnumerable<Coordinate> Cells =>
      Enumerable.Range(0, height).SelectMany(y => Enumerable.Range(0, width).Select(x => new Coordinate(x, y)));

  /// <summary>Gets the sides of a cell that are open to other cells. This does not include <see cref="OpenExits"/>.</summary>
  public Directions GetExits(Coordinate cell) => exits[cell.X, cell.Y];

  /// <summary>Gets the sides of a cell that are walled, allowing for <see cref="OpenExits"/>.</summary>
  public Directions GetWalls(Coordinate cell)
  {
    var open = GetExits(cell);
    if (OpenExits && (cell == start || cell == end))
    {
      open |= GetOuterSides(cell);
    }
    return ~open & (Directions.North | Directions.East | Directions.South | Directions.West);
  }

  /// <summary>Gets the sides of a cell that are on the edge of the maze.</summary>
  public Directions GetOuterSides(Coordinate cell) =>
      (cell.Y == 0 ? Directions.North : Directions.None)
      | (cell.X == width - 1 ? Directions.East : Directions.None)
      | (cell.Y == height - 1 ? Directions.South : Directions.None)
      | (cell.X == 0 ? Directions.West : Directions.None);

  /// <summary>Gets the cells on each side of a cell, whether or not there is a wall between them.</summary>
  public IEnumerable<Coordinate> GetNeighbours(Coordinate cell) =>
      STEPS.Select(s => new Coordinate(cell.X + s.DX, cell.Y + s.DY))
          .Where(c => c.X >= 0 && c.X < width && c.Y >= 0 && c.Y < height);

  /// <summary>Gets the cells that can be entered directly from a cell.</summary>
  public IEnumerable<Coordinate> GetConnected(Coordinate cell) =>
      STEPS.Where(s => GetExits(cell).HasFlag(s.Direction)).Select(s => new Coordinate(cell.X + s.DX, cell.Y + s.DY));

  /// <summary>Gets every cell that can be reached from a cell, including itself.</summary>
  public HashSet<Coordinate> GetReachable(Coordinate from) => Explore(from, GetConnected);

  /// <summary>Removes the wall between two adjacent cells, so that it is open from both sides.</summary>
  public void Open(Coordinate from, Coordinate to)
  {
    exits[from.X, from.Y] |= GetDirection(from, to);
    exits[to.X, to.Y] |= GetDirection(to, from);
  }

  /// <summary>Finds every cell that can be reached by repeatedly moving to the cells given by <paramref name="getNext"/>.</summary>
  public static HashSet<Coordinate> Explore(Coordinate from, Func<Coordinate, IEnumerable<Coordinate>> getNext)
  {
    var found = new HashSet<Coordinate> { from };
    var pending = new Stack<Coordinate>(found);
    while (pending.TryPop(out var cell))
    {
      foreach (var next in getNext(cell).Where(found.Add))
      {
        pending.Push(next);
      }
    }
    return found;
  }

  private static Directions GetDirection(Coordinate from, Coordinate to) =>
      STEPS.Single(s => (s.DX, s.DY) == (to.X - from.X, to.Y - from.Y)).Direction;
}
