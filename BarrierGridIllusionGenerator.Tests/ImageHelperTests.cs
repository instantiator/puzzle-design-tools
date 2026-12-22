using SkiaSharp;

namespace BarrierGridIllusionGenerator.Tests;

public class ImageHelperTests
{
  private static bool HasInk(SKBitmap bitmap, int x, int y) => bitmap.GetPixel(x, y).Alpha > 0;

  // The width and height of the area that contains visible pixels.
  private static (int Width, int Height) MeasureInk(SKBitmap bitmap)
  {
    var columns = Enumerable.Range(0, bitmap.Width).Where(x => Enumerable.Range(0, bitmap.Height).Any(y => HasInk(bitmap, x, y))).ToList();
    var rows = Enumerable.Range(0, bitmap.Height).Where(y => Enumerable.Range(0, bitmap.Width).Any(x => HasInk(bitmap, x, y))).ToList();
    return columns.Count == 0 ? (0, 0) : (columns[^1] - columns[0] + 1, rows[^1] - rows[0] + 1);
  }

  // The same text, drawn with space on every side so that nothing can be cut off.
  // Edges are not smoothed, to match the bitmap under test.
  private static SKBitmap DrawWithSpaceAround(string text)
  {
    var bitmap = new SKBitmap(1000, 200);
    using var canvas = new SKCanvas(bitmap);
    using var font = new SKFont(SKTypeface.Default, 48) { Edging = SKFontEdging.Alias };
    using var paint = new SKPaint();
    canvas.Clear();
    canvas.DrawText(text, 100, 100, SKTextAlign.Left, font, paint);
    return bitmap;
  }

  [Theory]
  [InlineData("A")]
  [InlineData("gjpqy")]
  [InlineData("Hello, world")]
  [InlineData("WAVE f")]
  public void CreateBitmapFromText_CutsNothingOff(string text)
  {
    using var bitmap = ImageHelper.CreateBitmapFromText(text);
    using var complete = DrawWithSpaceAround(text);
    Assert.Equal(MeasureInk(complete), MeasureInk(bitmap));
  }

  [Fact]
  public void CreateBitmapFromText_IsWiderForLongerText()
  {
    using var single = ImageHelper.CreateBitmapFromText("H");
    using var triple = ImageHelper.CreateBitmapFromText("HHH");
    Assert.True(MeasureInk(triple).Width > 2 * MeasureInk(single).Width);
    Assert.Equal(single.Height, triple.Height);
  }

  [Fact]
  public void CreateBitmapFromText_HasATransparentBackground()
  {
    using var bitmap = ImageHelper.CreateBitmapFromText("O");
    Assert.False(HasInk(bitmap, 0, 0));
    Assert.False(HasInk(bitmap, bitmap.Width / 2, bitmap.Height / 2));
  }
}
