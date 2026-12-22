using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace MazeGenerator.DTO;

/// <summary>
/// A maze definition, as read from a JSON file.
/// The size, start and end can be left out if a CSV provides them.
/// </summary>
public class MazeData
{
  private static readonly JsonSerializerOptions JSON_OPTIONS = new()
  {
    PropertyNameCaseInsensitive = true,
    RespectNullableAnnotations = true // so that null is only accepted where the maze can do without the value
  };

  /// <summary>The number of columns.</summary>
  public int? Width { get; set; }
  /// <summary>The number of rows, not counting the label.</summary>
  public int? Height { get; set; }
  /// <summary>The cell where the solution begins.</summary>
  public Coordinate? Start { get; set; }
  /// <summary>The cell where the solution finishes. It is always a dead end.</summary>
  public Coordinate? End { get; set; }
  /// <summary>If true, the entrances and exits are open to the outside (ie. not walled on edges meeting the edge of the maze).</summary>
  public bool OpenExits { get; set; } = true;
  /// <summary>Paths that the solution follows, in this order. Null means none.</summary>
  [AllowNull]
  public IEnumerable<MazePath> RoutePaths { get; set => field = value ?? []; } = [];
  /// <summary>Paths that lead away from the solution. Null means none.</summary>
  [AllowNull]
  public IEnumerable<MazePath> NonRoutePaths { get; set => field = value ?? []; } = [];
  /// <summary>Path to a CSV file containing route paths.</summary>
  public string? RouteCsv { get; set; }
  /// <summary>Path to a CSV file containing non-route paths.</summary>
  public string? NonRouteCsv { get; set; }
  /// <summary>How the maze is drawn.</summary>
  public MazeStyle Style { get; set; } = new();
  /// <summary>The label beneath the maze, or null for none.</summary>
  public LabelData? Label { get; set; }

  /// <summary>Reads a definition, ignoring the case of property names. Throws <see cref="JsonException"/> if it is malformed.</summary>
  public static MazeData FromJson(string json) =>
      JsonSerializer.Deserialize<MazeData>(json, JSON_OPTIONS) ?? throw new JsonException("The maze definition is empty.");
}
