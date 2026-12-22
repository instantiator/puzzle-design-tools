namespace Dot2DotGenerator;

/// <summary>Marks cells of the grid, and sets the rules for drawing a randomly varied dot in each one.</summary>
public class DotSet
{
  /// <summary>Required. Applied afresh to every dot, so a rule that allows several shapes gives a mixture.</summary>
  public DotShape Shape { get; set; } = null!;
  /// <summary>Required. Applied afresh to every dot, so a rule that allows several colours gives a mixture.</summary>
  public DotColour Colour { get; set; } = null!;
  /// <summary>The cells to fill, as zero-based [column, row] pairs.</summary>
  public List<int[]>? Points { get; set; }
  /// <summary>Path of a CSV laid out like the grid, with a positive number in each cell to fill.</summary>
  public string? PointCsv { get; set; }
  /// <summary>The smallest dot size, in grid units.</summary>
  public float MinSize { get; set; }
  /// <summary>The largest dot size, in grid units.</summary>
  public float MaxSize { get; set; }
  /// <summary>The least a dot moves from the centre of its cell on each axis. Negative values move it left or up.</summary>
  public float MinJitter { get; set; }
  /// <summary>The furthest right or down that a dot moves from the centre of its cell. Each axis is picked separately.</summary>
  public float MaxJitter { get; set; }
}
