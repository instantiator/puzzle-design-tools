namespace MazeGenerator.DTO;

/// <summary>How a maze is drawn. Colours are CSS colours, and widths are in centimetres.</summary>
public class MazeStyle
{
  /// <summary>The thickness of every wall, including the border.</summary>
  public decimal WallWidth { get; set; } = 0.05m;
  /// <summary>Also used for the label's text.</summary>
  public string WallColour { get; set; } = "black";
  /// <summary>Fills every cell, other than the start and end.</summary>
  public string FloorColour { get; set; } = "transparent";
  /// <summary>The thickness of the line that shows the solution.</summary>
  public decimal SolutionWidth { get; set; } = 0.025m;
  /// <summary>The colour of the line that shows the solution.</summary>
  public string SolutionColour { get; set; } = "red";
  /// <summary>Fills the start cell.</summary>
  public string StartColour { get; set; } = "#caffbf";
  /// <summary>Fills the end cell.</summary>
  public string EndColour { get; set; } = "#ffd6a5";
}
