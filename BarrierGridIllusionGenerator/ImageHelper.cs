using System.Xml;
using SkiaSharp;
using Svg.Skia;

namespace BarrierGridIllusionGenerator;

/// <summary>
/// Creates the pictures that illusions are built from. Each is centred on white, as big as fits without changing its proportions.
/// Callers dispose of the bitmaps.
/// </summary>
public static class ImageHelper
{
  private const float OUTLINE_FONT_SIZE = 1000; // any size works, as the outline is scaled to fit

  /// <summary>Draws text in the default sans-serif font. Throws <see cref="InvalidDataException"/> if there is nothing to draw.</summary>
  public static SKBitmap RenderSymbol(string text, int width, int height)
  {
    using var font = new SKFont(FindTypeface(text), OUTLINE_FONT_SIZE);
    using var outline = font.GetTextPath(text, SKPoint.Empty);
    using var paint = new SKPaint { IsAntialias = true };
    return RenderToFit(outline.TightBounds, width, height, $"The symbol \"{text}\"", canvas => canvas.DrawPath(outline, paint));
  }

  /// <summary>Draws an SVG or bitmap file. Throws <see cref="InvalidDataException"/> if it can't be read as an image.</summary>
  public static SKBitmap RenderImage(string path, int width, int height) =>
      Path.GetExtension(path).Equals(".svg", StringComparison.OrdinalIgnoreCase)
        ? RenderSvg(path, width, height)
        : RenderBitmap(path, width, height);

  // The default font, or another that has the text's first character if the default lacks any of it.
  private static SKTypeface FindTypeface(string text)
  {
    using var font = new SKFont(SKTypeface.Default);
    return text.Length == 0 || font.ContainsGlyphs(text)
      ? SKTypeface.Default
      : SKFontManager.Default.MatchCharacter(char.ConvertToUtf32(text, 0)) ?? SKTypeface.Default;
  }

  private static SKBitmap RenderSvg(string path, int width, int height)
  {
    using var svg = new SKSvg();
    SKPicture? picture;
    try
    {
      picture = svg.Load(path);
    }
    catch (Exception e) when (e is XmlException or NullReferenceException) // Svg.Skia throws the latter if the root is not an <svg>
    {
      throw new InvalidDataException($"{path} is not a valid SVG. {e.Message}", e);
    }
    return RenderToFit(picture?.CullRect ?? SKRect.Empty, width, height, path, canvas => canvas.DrawPicture(picture));
  }

  private static SKBitmap RenderBitmap(string path, int width, int height)
  {
    using var source = SKBitmap.Decode(path)
        ?? throw new InvalidDataException($"{path} could not be read as an image. Use an SVG, PNG or JPEG.");
    using var image = SKImage.FromBitmap(source);
    var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
    return RenderToFit(source.Info.Rect, width, height, path, canvas => canvas.DrawImage(image, 0, 0, sampling));
  }

  private static SKBitmap RenderToFit(SKRect area, int width, int height, string name, Action<SKCanvas> draw)
  {
    if (area.Width <= 0 || area.Height <= 0)
    {
      throw new InvalidDataException($"{name} has nothing to draw. Replace it with something visible.");
    }

    var bitmap = new SKBitmap(width, height);
    using var canvas = new SKCanvas(bitmap);
    canvas.Clear(SKColors.White);
    canvas.Translate(width / 2f, height / 2f);
    canvas.Scale(Math.Min(width / area.Width, height / area.Height));
    canvas.Translate(-area.MidX, -area.MidY);
    draw(canvas);
    return bitmap;
  }
}
