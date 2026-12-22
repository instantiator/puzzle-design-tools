using MazeGenerator.DTO;

namespace MazeGenerator;

/// <summary>
/// Generates mazes that have exactly one way from the start to the end. Each attempt has three steps:
/// 1. Choose the route, with loop-erased random walks between the route paths.
/// 2. Open the route and the non-route paths.
/// 3. Grow branches from them until every cell is reachable (the Growing Tree algorithm).
/// </summary>
public class MazeGenerator
{
  // A route can block itself in, so allow plenty of tries before deciding that the fixed paths are at fault.
  private const int MAX_ATTEMPTS = 200;
  // How often to grow from any cell, rather than the newest. Higher values make more, shorter branches.
  private const double NEW_BRANCH_CHANCE = 0.1;

  private readonly int width;
  private readonly int height;
  private readonly Coordinate start;
  private readonly Coordinate end;
  private readonly bool openExits;
  private readonly Random random;
  private readonly List<MazePath> routePaths;
  private readonly List<MazePath> nonRoutePaths;
  private readonly HashSet<Coordinate> fixedCells;
  private readonly HashSet<Coordinate> unbranchedRouteCells;
  private readonly HashSet<Coordinate> unbranchedNonRouteCells;

  // NB. The definition must already be valid.
  private MazeGenerator(MazeData data, Random random)
  {
    (width, height) = (data.Width!.Value, data.Height!.Value);
    (start, end) = (data.Start!.Value, data.End!.Value);
    openExits = data.OpenExits;
    this.random = random;
    routePaths = [.. data.RoutePaths];
    nonRoutePaths = [.. data.NonRoutePaths];
    fixedCells = [.. routePaths.Concat(nonRoutePaths).SelectMany(p => p.GetCells()), end];
    unbranchedRouteCells = GetUnbranchedCells(routePaths);
    unbranchedNonRouteCells = GetUnbranchedCells(nonRoutePaths);
  }

  /// <summary>
  /// Generates a maze that follows the definition. A <paramref name="random"/> with the same seed gives the same maze.
  /// Throws <see cref="InvalidDataException"/> if the definition is invalid, or no maze can be found for it.
  /// </summary>
  public static Maze Generate(MazeData data, Random? random = null)
  {
    MazeValidator.Validate(data);
    var generator = new MazeGenerator(data, random ?? Random.Shared);
    return Enumerable.Range(0, MAX_ATTEMPTS).Select(_ => generator.TryGenerate()).FirstOrDefault(m => m != null)
        ?? throw new InvalidDataException("No maze was found that fits these paths. They may block the route, or cut off part of the maze.");
  }

  private static HashSet<Coordinate> GetUnbranchedCells(IEnumerable<MazePath> paths) =>
      [.. paths.Where(p => !p.MayBranch).SelectMany(p => p.GetCells())];

  private Maze? TryGenerate()
  {
    var route = TryFindRoute();
    if (route == null)
    {
      return null;
    }

    var maze = new Maze(width, height, start, end) { Solution = route, OpenExits = openExits };
    OpenPath(maze, route);
    nonRoutePaths.ForEach(p => OpenPath(maze, p.GetCells()));
    CheckFixedPaths(maze);
    return TryGrowBranches(maze) ? maze : null;
  }

  private static void OpenPath(Maze maze, List<Coordinate> cells)
  {
    foreach (var (from, to) in cells.Zip(cells.Skip(1)))
    {
      maze.Open(from, to);
    }
  }

  // Visits each route path in order, then the end. Returns null if the route blocked itself in.
  private List<Coordinate>? TryFindRoute()
  {
    var route = new List<Coordinate> { start };
    foreach (var path in routePaths.Append(new MazePath { Points = [end] }))
    {
      var cells = OrientPath(path, route[^1]);
      var link = TryLink(route, cells[0]);
      if (link == null || cells.Skip(1).Any(route.Contains))
      {
        return null;
      }
      route.AddRange([.. link, .. cells.Skip(1)]);
    }
    return route;
  }

  // Picks a direction to follow the path in, preferring one that carries straight on from the current cell.
  private List<Coordinate> OrientPath(MazePath path, Coordinate current)
  {
    var cells = path.GetCells();
    if (!path.Directional && cells[0] != current && (cells[^1] == current || random.Next(2) == 0))
    {
      cells.Reverse();
    }
    return cells;
  }

  // Finds a random way from the end of the route to the target, clear of the route and all fixed paths.
  // Returns the cells after the end of the route, or null if there is no way.
  private List<Coordinate>? TryLink(List<Coordinate> route, Coordinate target)
  {
    var from = route[^1];
    if (from == target)
    {
      return [];
    }

    if (route.Contains(target))
    {
      return null;
    }

    var blocked = route.Concat(fixedCells).Except([from, target]).ToHashSet();

    var grid = new Maze(width, height, start, end);
    IEnumerable<Coordinate> GetNext(Coordinate cell) => grid.GetNeighbours(cell).Where(c => !blocked.Contains(c));
    if (!Maze.Explore(from, GetNext).Contains(target))
    {
      return null;
    }

    // wander until the target is found, forgetting each loop as soon as it closes
    var walk = new List<Coordinate> { from };
    while (walk[^1] != target)
    {
      var next = PickRandom([.. GetNext(walk[^1])]);
      var visited = walk.IndexOf(next);
      if (visited < 0)
      {
        walk.Add(next);
      }
      else
      {
        walk.RemoveRange(visited + 1, walk.Count - visited - 1);
      }
    }
    return walk[1..];
  }

  // Throws if the fixed paths break the rules between them. This does not depend on the route, so there is no point in trying again.
  private void CheckFixedPaths(Maze maze)
  {
    var overfull = maze.Cells.Where(c => CountOpenings(maze, c) > GetMaxOpenings(c)).ToList();
    if (overfull.Count > 0)
    {
      throw new InvalidDataException($"A path that may not branch has a branch at {overfull[0]}.");
    }

    var remaining = maze.Cells.ToHashSet();
    while (remaining.Count > 0)
    {
      var area = maze.GetReachable(remaining.First());
      // an area without loops has one fewer opening than it has cells, and each opening is counted from both sides
      if (area.Sum(c => CountOpenings(maze, c)) / 2 >= area.Count)
      {
        throw new InvalidDataException($"The non-route paths form a loop, or a second way through the maze, near {area.First()}.");
      }
      remaining.ExceptWith(area);
    }
  }

  // Only opens walls into areas that are not yet connected, so no loop can form. Returns false if any cell is cut off.
  private bool TryGrowBranches(Maze maze)
  {
    var connected = maze.GetReachable(start);
    var growing = Shuffle(connected);
    while (growing.Count > 0)
    {
      var index = random.NextDouble() < NEW_BRANCH_CHANCE ? random.Next(growing.Count) : growing.Count - 1;
      var cell = growing[index];
      var options = CanOpen(maze, cell)
          ? maze.GetNeighbours(cell).Where(c => !connected.Contains(c) && CanOpen(maze, c)).ToList()
          : [];
      if (options.Count == 0)
      {
        growing.RemoveAt(index);
        continue;
      }

      var next = PickRandom(options);
      var joined = maze.GetReachable(next); // more than one cell if it is on a non-route path
      maze.Open(cell, next);
      connected.UnionWith(joined);
      growing.AddRange(Shuffle(joined));
    }
    return connected.Count == width * height;
  }

  private bool CanOpen(Maze maze, Coordinate cell) => CountOpenings(maze, cell) < GetMaxOpenings(cell);

  private static int CountOpenings(Maze maze, Coordinate cell) => maze.GetConnected(cell).Count();

  // A cell that may not branch has a way in and a way out, except that the route only leaves the start and only enters the end.
  private int GetMaxOpenings(Coordinate cell)
  {
    if (cell == end || (cell == start && unbranchedRouteCells.Contains(cell)))
    {
      return 1;
    }
    return unbranchedRouteCells.Contains(cell) || unbranchedNonRouteCells.Contains(cell) ? 2 : 4;
  }

  private Coordinate PickRandom(List<Coordinate> cells) => cells[random.Next(cells.Count)];

  private List<Coordinate> Shuffle(IEnumerable<Coordinate> cells)
  {
    var shuffled = cells.ToArray();
    random.Shuffle(shuffled);
    return [.. shuffled];
  }
}
