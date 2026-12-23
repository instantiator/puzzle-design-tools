namespace BarrierGridIllusionGenerator.DTO;

/// <summary>One of the pictures that the illusion shows.</summary>
public class InputData
{
  /// <summary>What <see cref="Value"/> means.</summary>
  public required InputType Kind { get; set; }
  /// <summary>The path of an image, or the text of a symbol.</summary>
  public required string Value { get; set; }
}
