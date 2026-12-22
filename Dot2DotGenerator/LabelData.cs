namespace Dot2DotGenerator;

/// <summary>Text shown in its own row beneath the grid.</summary>
public class LabelData
{
  /// <summary>Kept on one line, and shrunk to fit the width of the grid if it is long.</summary>
  public string Text { get; set; } = "";
  /// <summary>Defaults to black.</summary>
  public DotColour ForegroundColour { get; set; } = new() { Rules = new List<string> { "black" } };
  /// <summary>Fills the whole row. Defaults to transparent.</summary>
  public DotColour BackgroundColour { get; set; } = new() { Rules = new List<string> { "transparent" } };
}