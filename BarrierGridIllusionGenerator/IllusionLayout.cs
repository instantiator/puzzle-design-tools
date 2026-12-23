using BarrierGridIllusionGenerator.DTO;

namespace BarrierGridIllusionGenerator;

/// <summary>
/// Where each part of an illusion goes, in pixels. Both images share it, so that they line up.
/// The first bar sits beside the picture, so that it hides none of it.
/// </summary>
public sealed record IllusionLayout
{
  /// <summary>The height of the space for the guides, on each side that has them.</summary>
  public const decimal GuideHeightMetres = 0.006m;

  private const decimal TARGET_PIXELS_PER_METRE = 600 / 0.0254m; // sharp on most printers
  private const int MAX_PIXELS = 16383; // about 69cm. Two bitmaps of this size need 2GB
  private const decimal MAX_LENGTH = 10000; // in any unit. Far too big to draw, but small enough to calculate with
  private static readonly Dictionary<string, decimal> METRES = new(StringComparer.OrdinalIgnoreCase)
  {
    ["mm"] = 0.001m,
    ["cm"] = 0.01m,
    ["in"] = 0.0254m
  };

  /// <summary>The scale of both images. It is adjusted so that a slice is a whole number of pixels.</summary>
  public decimal PixelsPerMetre { get; }
  /// <summary>The width of each slice.</summary>
  public int SliceWidth { get; }
  /// <summary>The width of each black bar, which is also where the picture begins.</summary>
  public int BarWidth { get; }
  /// <summary>The width of each image.</summary>
  public int Width { get; }
  /// <summary>The height of each image.</summary>
  public int Height { get; }
  /// <summary>The top of the picture, below any guides.</summary>
  public int PictureTop { get; }
  /// <summary>The bottom of the picture, above any guides.</summary>
  public int PictureBottom { get; }

  /// <summary>The width of the picture. Its last slice may be cut short.</summary>
  public int PictureWidth => Width - BarWidth;
  /// <summary>The height of the picture.</summary>
  public int PictureHeight => PictureBottom - PictureTop;

  /// <summary>Works out the layout. Throws <see cref="InvalidDataException"/> if the sizes can't be drawn.</summary>
  public IllusionLayout(BarrierIllusionInput input, int inputCount)
  {
    var slice = ToMetres(input.SliceWidth, input.SliceUnit, nameof(input.SliceWidth), nameof(input.SliceUnit));
    var width = ToMetres(input.OutputWidth, input.OutputUnit, nameof(input.OutputWidth), nameof(input.OutputUnit));
    var height = ToMetres(input.OutputHeight, input.OutputUnit, nameof(input.OutputHeight), nameof(input.OutputUnit));

    SliceWidth = (int)Math.Round(slice * TARGET_PIXELS_PER_METRE);
    Require(SliceWidth > 0, $"SliceWidth is too thin to print. Make it at least {1 / TARGET_PIXELS_PER_METRE * 1000:0.00}mm.");
    PixelsPerMetre = SliceWidth / slice;

    Require(Math.Max(width, height) * PixelsPerMetre <= MAX_PIXELS,
        $"The output is too big. Make OutputWidth and OutputHeight no more than {MAX_PIXELS / PixelsPerMetre * 100:0}cm.");
    Width = ToPixels(width);
    Height = ToPixels(height);

    var slicesNeeded = 2 * inputCount - 1; // a bar, then a slice of each input
    Require(Width >= (long)slicesNeeded * SliceWidth,
        $"The output is too narrow to show a slice of each input. Make OutputWidth at least {slicesNeeded} times the SliceWidth.");
    BarWidth = (inputCount - 1) * SliceWidth;

    var guideHeight = ToPixels(GuideHeightMetres);
    PictureTop = input.ShowTopGuide ? guideHeight : 0;
    PictureBottom = Height - (input.ShowBottomGuide ? guideHeight : 0);
    Require(PictureHeight > 0, $"There is no space for the picture. Increase OutputHeight, or turn off a guide. Each needs {GuideHeightMetres * 1000:0}mm.");
  }

  /// <summary>Converts a length to the nearest whole number of pixels.</summary>
  public int ToPixels(decimal metres) => (int)Math.Round(metres * PixelsPerMetre);

  private static decimal ToMetres(decimal length, string unit, string lengthProperty, string unitProperty)
  {
    Require(length is > 0 and <= MAX_LENGTH, $"{lengthProperty} is {length}. Make it more than 0, and no more than {MAX_LENGTH}.");
    Require(METRES.TryGetValue(unit, out var metres), $"{unitProperty} is not recognised: \"{unit}\". Use mm, cm or in.");
    return length * metres;
  }

  private static void Require(bool condition, string message)
  {
    if (!condition)
    {
      throw new InvalidDataException(message);
    }
  }
}
