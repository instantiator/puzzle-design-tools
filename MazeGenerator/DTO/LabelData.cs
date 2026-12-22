namespace MazeGenerator.DTO;

/// <summary>Text shown in its own row beneath the maze, in the colour of the walls.</summary>
public class LabelData
{
  /// <summary>Kept on one line, and shrunk to fit the width of the maze if it is long.</summary>
  public string Text { get; set; } = "";
}
