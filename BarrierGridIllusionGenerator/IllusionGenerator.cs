using BarrierGridIllusionGenerator.DTO;
using PuzzleShared;
using SkiaSharp;

namespace BarrierGridIllusionGenerator;

/// <summary>
/// Creates barrier grid illusions. The composite takes its slices from each input in turn, and the barrier has a gap for one slice in every set.
/// With 3 inputs, where # is black and . is clear, each slide to the right by one slice reveals the next input:
/// - composite: ##ABCABCABC
/// - barrier:   ##.##.##.##
/// </summary>
public static class IllusionGenerator
{
  // Sizes of the guides, in metres. Heights are measured from the top of the guides.
  private const decimal LINE_THICKNESS = 0.0003m;
  private const decimal UPPER_LINE = 0.0015m;
  private const decimal DASH = 0.003m;
  private const decimal LOWER_LINE = 0.0045m;
  private const decimal CHEVRON_MARGIN = 0.0005m; // above and below
  private const decimal CHEVRON_GAP = 0.001m; // after the barrier's dash
  private const decimal CHEVRON_DEPTH = 0.002m;
  private const decimal CHEVRON_SPACING = 0.0015m; // between its two strokes
  private const decimal CHEVRON_BORDER = 0.0004m;

  /// <summary>
  /// Draws the composite and barrier. Relative image paths are looked up from <paramref name="inputPath"/>, the definition's own path.
  /// Throws <see cref="InvalidDataException"/> if the definition can't be drawn, or <see cref="FileNotFoundException"/> if an image is missing.
  /// </summary>
  public static Illusion Generate(BarrierIllusionInput input, string inputPath)
  {
    var inputs = input.Inputs.ToList();
    if (inputs.Count < 2 || inputs.Any(i => i is null))
    {
      throw new InvalidDataException("Inputs needs at least 2 images or symbols, and none can be null.");
    }

    var layout = new IllusionLayout(input, inputs.Count);
    return new Illusion(DrawComposite(input, inputs, layout, inputPath), DrawBarrier(input, inputs.Count, layout), layout.PixelsPerMetre);
  }

  private static SKBitmap DrawComposite(BarrierIllusionInput input, List<InputData> inputs, IllusionLayout layout, string inputPath)
  {
    var composite = new SKBitmap(layout.Width, layout.Height);
    using var canvas = new SKCanvas(composite);
    canvas.Clear(SKColors.White);

    foreach (var (index, data) in inputs.Index())
    {
      using var picture = Render(data, layout, inputPath);
      using var image = SKImage.FromBitmap(picture);
      for (var x = index * layout.SliceWidth; x < layout.PictureWidth; x += inputs.Count * layout.SliceWidth)
      {
        var slice = SKRect.Create(x, 0, Math.Min(layout.SliceWidth, layout.PictureWidth - x), layout.PictureHeight);
        var target = slice;
        target.Offset(layout.BarWidth, layout.PictureTop);
        canvas.DrawImage(image, slice, target, SKSamplingOptions.Default);
      }
    }

    if (input.ShowStartGuide)
    {
      DrawBar(canvas, layout, 0);
    }
    foreach (var top in GuideTops(input, layout))
    {
      DrawLine(canvas, layout, layout.Width, top, UPPER_LINE);
      DrawLine(canvas, layout, layout.Width, top, LOWER_LINE);
      DrawChevron(canvas, layout, top);
    }
    return composite;
  }

  private static SKBitmap DrawBarrier(BarrierIllusionInput input, int inputCount, IllusionLayout layout)
  {
    var barrier = new SKBitmap(layout.Width, layout.Height);
    using var canvas = new SKCanvas(barrier);
    canvas.Clear(SKColors.Transparent);

    for (var x = 0; x < layout.Width; x += inputCount * layout.SliceWidth)
    {
      DrawBar(canvas, layout, x);
    }
    foreach (var top in GuideTops(input, layout))
    {
      DrawLine(canvas, layout, layout.BarWidth, top, DASH);
    }
    return barrier;
  }

  private static SKBitmap Render(InputData data, IllusionLayout layout, string inputPath) => data.Kind switch
  {
    InputType.Symbol => ImageHelper.RenderSymbol(data.Value, layout.PictureWidth, layout.PictureHeight),
    _ => ImageHelper.RenderImage(FileHelper.LocateRequiredFile(data.Value, inputPath, "Image"), layout.PictureWidth, layout.PictureHeight)
  };

  private static IEnumerable<int> GuideTops(BarrierIllusionInput input, IllusionLayout layout)
  {
    if (input.ShowTopGuide)
    {
      yield return 0;
    }
    if (input.ShowBottomGuide)
    {
      yield return layout.PictureBottom;
    }
  }

  private static void DrawBar(SKCanvas canvas, IllusionLayout layout, int x)
  {
    using var paint = new SKPaint();
    canvas.DrawRect(x, layout.PictureTop, layout.BarWidth, layout.PictureHeight, paint);
  }

  private static void DrawLine(SKCanvas canvas, IllusionLayout layout, int width, int top, decimal centre)
  {
    using var paint = new SKPaint();
    canvas.DrawRect(0, top + layout.ToPixels(centre - LINE_THICKNESS / 2), width, layout.ToPixels(LINE_THICKNESS), paint);
  }

  // Draws a white border first, which hides the lines beneath.
  private static void DrawChevron(SKCanvas canvas, IllusionLayout layout, int top)
  {
    using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
    foreach (var (colour, thickness) in new[] { (SKColors.White, LINE_THICKNESS + 2 * CHEVRON_BORDER), (SKColors.Black, LINE_THICKNESS) })
    {
      paint.Color = colour;
      paint.StrokeWidth = layout.ToPixels(thickness);
      foreach (var offset in new[] { CHEVRON_GAP, CHEVRON_GAP + CHEVRON_SPACING })
      {
        var x = layout.BarWidth + layout.ToPixels(offset);
        var tip = new SKPoint(x + layout.ToPixels(CHEVRON_DEPTH), top + layout.ToPixels(IllusionLayout.GuideHeightMetres / 2));
        canvas.DrawLine(new SKPoint(x, top + layout.ToPixels(CHEVRON_MARGIN)), tip, paint);
        canvas.DrawLine(tip, new SKPoint(x, top + layout.ToPixels(IllusionLayout.GuideHeightMetres - CHEVRON_MARGIN)), paint);
      }
    }
  }
}
