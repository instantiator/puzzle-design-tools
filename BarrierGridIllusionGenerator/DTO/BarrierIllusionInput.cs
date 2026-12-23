namespace BarrierGridIllusionGenerator.DTO;

/// <summary>An illusion's definition, as read from a JSON file. Units are mm, cm or in.</summary>
public class BarrierIllusionInput
{
  /// <summary>The pictures to show, in the order that the barrier reveals them.</summary>
  public required IEnumerable<InputData> Inputs { get; set; }

  /// <summary>The width of each output image, including the space for the first bar.</summary>
  public required decimal OutputWidth { get; set; }
  /// <summary>The height of each output image, including the guides.</summary>
  public required decimal OutputHeight { get; set; }
  /// <summary>The unit of the output's width and height.</summary>
  public required string OutputUnit { get; set; }

  /// <summary>The width of each slice, and so of each gap in the barrier.</summary>
  public required decimal SliceWidth { get; set; }
  /// <summary>The unit of the slice width.</summary>
  public required string SliceUnit { get; set; }

  /// <summary>If true, there are guides above the picture, to help keep the barrier straight.</summary>
  public bool ShowTopGuide { get; set; } = true;
  /// <summary>If true, there are guides below the picture.</summary>
  public bool ShowBottomGuide { get; set; }
  /// <summary>If true, the barrier's first bar is also drawn on the composite, to line them up.</summary>
  public bool ShowStartGuide { get; set; } = true;
}
