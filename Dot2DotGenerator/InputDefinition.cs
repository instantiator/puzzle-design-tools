using System.Text.Json.Serialization;

namespace Dot2DotGenerator;

/// <summary>A puzzle definition, as read from a JSON file.</summary>
public class InputDefinition
{
  /// <summary>How many cells wide the grid is. The remainder only fills cells within this limit.</summary>
  public int Columns { get; set; }
  /// <summary>The number of rows in the grid, not counting the label.</summary>
  public int Rows { get; set; }

  /// <summary>The width of a column, in centimetres.</summary>
  public float ColumnWidth { get; set; }
  /// <summary>The height of a row, in centimetres.</summary>
  public float RowHeight { get; set; }

  /// <summary>The dots that form the puzzle's hidden picture.</summary>
  public List<DotSet> DotSets { get; set; } = new();
  /// <summary>The style for every other cell, or null to leave them empty.</summary>
  public DotSet? Remainder { get; set; }

  /// <summary>Shared by the dot sets, remainder, label and outlines.</summary>
  public DotPalette Palette { get; set; } = new();

  /// <summary>The label beneath the grid, or null for none.</summary>
  public LabelData? Label { get; set; }

  /// <summary>The line drawn around the dot sets, or null for none.</summary>
  public OutlineData? Outlines { get; set; }
}