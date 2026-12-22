using MazeGenerator.DTO;
using MazeCarver = MazeGenerator.MazeGenerator;

namespace MazeGenerator.Tests;

public class MazeGeneratorTests
{
  private const int SEEDS = 100;

  private static MazePath CreatePath(params (int X, int Y)[] points) =>
    new() { Points = [.. points.Select(p => new Coordinate(p.X, p.Y))] };

  // An 8 x 8 maze from the top left to the bottom right.
  private static MazeData CreateData(MazePath[]? routes = null, MazePath[]? nonRoutes = null) => new()
  {
    Width = 8,
    Height = 8,
    Start = new(0, 0),
    End = new(7, 7),
    RoutePaths = routes ?? [],
    NonRoutePaths = nonRoutes ?? []
  };

  private static List<Maze> GenerateMany(MazeData data) =>
    [.. Enumerable.Range(0, SEEDS).Select(seed => MazeCarver.Generate(data, new Random(seed)))];

  /// <summary>Every kind of fixed path, and the awkward places to put them.</summary>
  public static TheoryData<string, MazeData> Layouts => new()
  {
    { "no paths", CreateData() },
    { "ordered routes", CreateData([CreatePath((5, 1), (5, 3)), CreatePath((2, 5), (1, 5), (1, 3))]) },
    {
      "directional routes",
      CreateData([
        new() { Points = [new(5, 3), new(5, 1)], Directional = true },
        new() { Points = [new(3, 6), new(1, 6)], Directional = true }
      ])
    },
    { "routes that meet", CreateData([CreatePath((2, 2), (4, 2)), CreatePath((4, 5), (4, 2)), CreatePath((4, 5), (6, 5))]) },
    { "routes on the start and end", CreateData([CreatePath((2, 0), (0, 0)), CreatePath((7, 7), (7, 4))]) },
    { "one route from start to end", CreateData([CreatePath((0, 0), (7, 0), (7, 7))]) },
    { "waypoint", CreateData([CreatePath((6, 1))]) },
    { "unbranched route", CreateData([new() { Points = [new(2, 2), new(5, 2), new(5, 5)], MayBranch = false }]) },
    { "unbranched route from the start", CreateData([new() { Points = [new(0, 0), new(4, 0)], MayBranch = false }]) },
    { "non-routes", CreateData(null, [CreatePath((3, 1), (3, 5)), CreatePath((5, 5), (6, 5), (6, 2))]) },
    {
      "unbranched non-routes",
      CreateData(null, [
        new() { Points = [new(2, 2), new(5, 2), new(5, 4)], MayBranch = false },
        new() { Points = [new(2, 5)], MayBranch = false }
      ])
    },
    { "non-route off a route", CreateData([CreatePath((3, 2), (3, 5))], [CreatePath((3, 3), (6, 3))]) },
    { "non-routes that cross", CreateData(null, [CreatePath((3, 1), (3, 5)), CreatePath((1, 3), (5, 3))]) },
    { "unbranched non-route off the start", CreateData(null, [new() { Points = [new(0, 0), new(0, 4)], MayBranch = false }]) },
    { "single row", new() { Width = 9, Height = 1, Start = new(3, 0), End = new(8, 0) } },
    { "smallest", new() { Width = 1, Height = 2, Start = new(0, 1), End = new(0, 0) } },
    { "large", new() { Width = 40, Height = 30, Start = new(20, 15), End = new(0, 29) } }
  };

  [Theory]
  [MemberData(nameof(Layouts), DisableDiscoveryEnumeration = true)]
  public void Generate_FollowsEveryRule(string layout, MazeData data)
  {
    Assert.NotEmpty(layout);
    Assert.All(GenerateMany(data), maze =>
    {
      AssertWallsAgree(maze);
      AssertHasNoLoopsOrGaps(maze);
      Assert.Equal(maze.Solution, Assert.Single(FindSolutions(maze)));
      Assert.Single(maze.GetConnected(maze.End));
      AssertRoutePathsAreFollowed(maze, data);
      AssertNonRoutePathsAreDeadEnds(maze, data);
      AssertUnbranchedPathsNeverFork(maze, data);
    });
  }

  [Fact]
  public void UndirectedRoutePath_IsFollowedInBothDirections()
  {
    var mazes = GenerateMany(CreateData([CreatePath((3, 3), (4, 3))]));
    var forwards = mazes.Count(m => IndexOf(m, new(3, 3)) < IndexOf(m, new(4, 3)));
    Assert.InRange(forwards, 1, SEEDS - 1);
  }

  [Fact]
  public void SameSeed_GivesTheSameMaze()
  {
    var exits = Enumerable.Repeat(CreateData(), 2)
        .Select(d => MazeCarver.Generate(d, new Random(1)))
        .Select(m => m.Cells.Select(m.GetExits).ToList()).ToList();
    Assert.Equal(exits[0], exits[1]);
  }

  [Fact]
  public void DifferentSeeds_GiveDifferentMazes()
  {
    var mazes = GenerateMany(CreateData()).Select(m => string.Concat(m.Cells.Select(c => (int)m.GetExits(c) + ",")));
    Assert.Equal(SEEDS, mazes.Distinct().Count());
  }

  public static TheoryData<MazeData, string> ImpossibleLayouts => new()
  {
    { CreateData(null, [CreatePath((2, 2), (4, 2), (4, 4)), CreatePath((2, 2), (2, 4), (4, 4))]), "loop" },
    { CreateData([CreatePath((2, 2), (2, 5))], [CreatePath((2, 2), (4, 2), (4, 5), (2, 5))]), "loop" },
    { CreateData([CreatePath((2, 2)), CreatePath((5, 2))], [CreatePath((2, 2), (5, 2))]), "loop" },
    {
      CreateData([new() { Points = [new(2, 2), new(2, 5)], MayBranch = false }], [CreatePath((2, 3), (4, 3))]),
      "branch at [2, 3]"
    },
    {
      CreateData([new() { Points = [new(0, 0), new(2, 0)], MayBranch = false }], [CreatePath((0, 0), (0, 2))]),
      "branch at [0, 0]"
    },
    { CreateData(null, [CreatePath((3, 0), (3, 7))]), "No maze was found" }, // a wall between the start and end
    { CreateData([new() { Points = [new(0, 0), new(0, 7), new(7, 7)], MayBranch = false }]), "No maze was found" } // nothing can join
  };

  [Theory]
  [MemberData(nameof(ImpossibleLayouts), DisableDiscoveryEnumeration = true)]
  public void Generate_RejectsImpossibleLayouts(MazeData data, string message) =>
    Assert.Contains(message, Assert.Throws<InvalidDataException>(() => MazeCarver.Generate(data, new Random(1))).Message);

  [Fact]
  public void Generate_ValidatesTheDefinition() =>
    Assert.Throws<InvalidDataException>(() => MazeCarver.Generate(CreateData([CreatePath((1, 1), (2, 2))])));

  private static int IndexOf(Maze maze, Coordinate cell) => maze.Solution.ToList().IndexOf(cell);

  // Tries every way through without visiting a cell twice, so unlike the generator, it does not assume that there are no loops.
  private static List<List<Coordinate>> FindSolutions(Maze maze)
  {
    var solutions = new List<List<Coordinate>>();
    var path = new List<Coordinate>();
    void Visit(Coordinate cell)
    {
      path.Add(cell);
      if (cell == maze.End)
      {
        solutions.Add([.. path]);
      }
      else
      {
        maze.GetConnected(cell).Where(c => !path.Contains(c)).ToList().ForEach(Visit);
      }
      path.RemoveAt(path.Count - 1);
    }
    Visit(maze.Start);
    return solutions;
  }

  private static void AssertWallsAgree(Maze maze) =>
    Assert.All(maze.Cells, cell => Assert.All(maze.GetConnected(cell), next =>
    {
      Assert.Contains(next, maze.GetNeighbours(cell));
      Assert.Contains(cell, maze.GetConnected(next));
    }));

  // Connected, with exactly one fewer opening than there are cells, means that there is one way between any two cells.
  private static void AssertHasNoLoopsOrGaps(Maze maze)
  {
    var cellCount = maze.Width * maze.Height;
    Assert.Equal(cellCount, maze.GetReachable(maze.Start).Count);
    Assert.Equal(cellCount - 1, maze.Cells.Sum(c => maze.GetConnected(c).Count()) / 2);
  }

  private static void AssertRoutePathsAreFollowed(Maze maze, MazeData data)
  {
    var reached = 0;
    foreach (var path in data.RoutePaths)
    {
      var cells = path.GetCells();
      var first = cells.Min(c => IndexOf(maze, c));
      var followed = maze.Solution.Skip(first).Take(cells.Count).ToList();
      Assert.True(first >= reached, "Route paths are followed in order");
      Assert.True(followed.SequenceEqual(cells) || (!path.Directional && followed.SequenceEqual(cells.AsEnumerable().Reverse())),
          "Route paths are followed from one end to the other");
      reached = first + cells.Count - 1;
    }
  }

  private static void AssertNonRoutePathsAreDeadEnds(Maze maze, MazeData data)
  {
    var shareable = data.RoutePaths.SelectMany(p => p.GetCells()).Append(maze.Start).ToList();
    foreach (var cells in data.NonRoutePaths.Select(p => p.GetCells()))
    {
      Assert.All(cells.Zip(cells.Skip(1)), pair => Assert.Contains(pair.Second, maze.GetConnected(pair.First)));
      Assert.Empty(cells.Except(shareable).Intersect(maze.Solution));
    }
  }

  private static void AssertUnbranchedPathsNeverFork(Maze maze, MazeData data)
  {
    var routeCells = data.RoutePaths.Where(p => !p.MayBranch).SelectMany(p => p.GetCells());
    Assert.All(routeCells, cell => Assert.All(maze.GetConnected(cell), next => Assert.Contains(next, maze.Solution)));
    var nonRouteCells = data.NonRoutePaths.Where(p => !p.MayBranch).SelectMany(p => p.GetCells());
    Assert.All(nonRouteCells, cell => Assert.InRange(maze.GetConnected(cell).Count(), 1, 2));
  }
}
