using BarrierGridIllusionGenerator.DTO;
using CommandLine;
using PuzzleShared;

namespace BarrierGridIllusionGenerator;

/// <summary>Command line tool that turns a definition into the two images of a barrier grid illusion.</summary>
public class Program
{
  /// <summary>Parsed from the arguments. All are required.</summary>
  public class Options
  {
    /// <summary>Path of the JSON illusion definition.</summary>
    [Option("input", Required = true, HelpText = "Path of the JSON illusion definition.")]
    public string InputPath { get; set; } = null!;

    /// <summary>Path of the composite image to write.</summary>
    [Option("output-composite", Required = true, HelpText = "Path of the composite image to write, as a PNG or JPEG.")]
    public string CompositePath { get; set; } = null!;

    /// <summary>Path of the barrier image to write.</summary>
    [Option("output-barrier", Required = true, HelpText = "Path of the barrier image to write, as a PNG or JPEG.")]
    public string BarrierPath { get; set; } = null!;
  }

  /// <summary>Returns 0 if the images were written, or 1 if the arguments or definition were not usable.</summary>
  public static int Main(string[] args) =>
      CommandLineHelper.Run<Options>(args, GenerateImages, "Could not generate the illusion.");

  private static void GenerateImages(Options options)
  {
    var input = JsonHelper.Parse<BarrierIllusionInput>(File.ReadAllText(options.InputPath));
    using var illusion = IllusionGenerator.Generate(input, options.InputPath);

    // encode both before writing either, so that an unusable path doesn't leave half a pair
    var composite = ImageWriter.Encode(illusion.Composite, options.CompositePath, illusion.PixelsPerMetre);
    var barrier = ImageWriter.Encode(illusion.Barrier, options.BarrierPath, illusion.PixelsPerMetre);
    File.WriteAllBytes(options.CompositePath, composite);
    File.WriteAllBytes(options.BarrierPath, barrier);
  }
}
