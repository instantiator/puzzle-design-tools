namespace Dot2DotGenerator;

/// <summary>Styles the line that encloses each contiguous area of dot set cells. The remainder is not outlined.</summary>
public class OutlineData
{
  /// <summary>A single colour rule, as described by <see cref="DotPalette.ForRules"/>.</summary>
  public string Colour { get; set; } = "black";
  /// <summary>The width of the line, in centimetres.</summary>
  public decimal Width { get; set; } = 0.05m;
}