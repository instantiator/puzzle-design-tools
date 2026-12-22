using Dot2DotGenerator;

public class LabelData
{
  public string Text { get; set; } = "";
  public DotColour ForegroundColour { get; set; } = new() { Rules = new List<string> { "black" } };
  public DotColour BackgroundColour { get; set; } = new() { Rules = new List<string> { "transparent" } };
}