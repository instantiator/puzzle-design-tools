using MazeGenerator.DTO;

namespace MazeGenerator;

/// <summary>Finds mistakes in a maze definition that no generated maze could satisfy.</summary>
public static class MazeValidator
{
  /// <summary>Throws <see cref="InvalidDataException"/> to describe the first mistake found.</summary>
  public static void Validate(MazeData data)
  {
    RequireValue(data.Width, "Width");
    RequireValue(data.Height, "Height");
    var start = RequireValue(data.Start, "Start");
    var end = RequireValue(data.End, "End");
    Require(data.Width > 0 && data.Height > 0, "Width and height must be greater than 0.");
    Require(IsInside(data, start), $"Start is outside the maze: {start}");
    Require(IsInside(data, end), $"End is outside the maze: {end}");
    Require(start != end, "Start and end must be different cells.");

    var routes = data.RoutePaths.ToList();
    foreach (var (i, path) in routes.Index())
    {
      ValidatePath(data, path, $"Route path {i + 1}");
    }
    foreach (var (i, path) in data.NonRoutePaths.Index())
    {
      ValidatePath(data, path, $"Non-route path {i + 1}");
      Require(!path.GetCells().Contains(end), $"Non-route path {i + 1} must not touch the end.");
    }
    ValidateRouteOrder(start, end, routes);
  }

  private static void ValidatePath(MazeData data, MazePath path, string name)
  {
    var points = path.Points.ToList();
    Require(points.Count > 0, $"{name} has no points.");
    foreach (var point in points)
    {
      Require(IsInside(data, point), $"{name} has a point outside the maze: {point}");
    }
    foreach (var (from, to) in points.Zip(points.Skip(1)))
    {
      Require(from.X == to.X || from.Y == to.Y, $"{name} has a diagonal segment: {from} to {to}");
    }
    var cells = path.GetCells();
    Require(cells.Distinct().Count() == cells.Count, $"{name} visits the same cell twice.");
  }

  // The solution visits each cell once, so route paths can only meet where one finishes and the next begins.
  private static void ValidateRouteOrder(Coordinate start, Coordinate end, List<MazePath> routes)
  {
    var cells = routes.Select(r => r.GetCells()).ToList();
    for (var later = 1; later < cells.Count; later++)
    {
      for (var earlier = 0; earlier < later; earlier++)
      {
        var shared = cells[earlier].Intersect(cells[later]).ToList();
        var meet = later == earlier + 1 && shared.Count == 1
            && Exits(routes[earlier]).Contains(shared[0]) && Entrances(routes[later]).Contains(shared[0]);
        Require(shared.Count == 0 || meet, $"Route paths {earlier + 1} and {later + 1} overlap, other than where one leads into the next.");
      }
    }

    for (var i = 0; i < routes.Count; i++)
    {
      Require(!cells[i].Contains(start) || (i == 0 && Entrances(routes[i]).Contains(start)),
          $"Route path {i + 1} passes through the start, but the solution cannot begin there.");
      Require(!cells[i].Contains(end) || (i == routes.Count - 1 && Exits(routes[i]).Contains(end)),
          $"Route path {i + 1} passes through the end, but the solution cannot finish there.");
    }
  }

  // The cells where the solution could join the path.
  private static Coordinate[] Entrances(MazePath path) =>
      path.Directional ? [path.Points.First()] : [path.Points.First(), path.Points.Last()];

  // The cells where the solution could leave the path.
  private static Coordinate[] Exits(MazePath path) =>
      path.Directional ? [path.Points.Last()] : [path.Points.First(), path.Points.Last()];

  private static bool IsInside(MazeData data, Coordinate cell) =>
      cell.X >= 0 && cell.X < data.Width && cell.Y >= 0 && cell.Y < data.Height;

  private static T RequireValue<T>(T? value, string name) where T : struct =>
      value ?? throw new InvalidDataException($"{name} is missing. Set it in the JSON, or provide a RouteCsv that contains it.");

  private static void Require(bool condition, string message)
  {
    if (!condition)
    {
      throw new InvalidDataException(message);
    }
  }
}
