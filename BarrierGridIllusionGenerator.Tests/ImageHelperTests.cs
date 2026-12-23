using SkiaSharp;

namespace BarrierGridIllusionGenerator.Tests;

public sealed class ImageHelperTests : IDisposable
{
  private readonly string directory = Directory.CreateTempSubdirectory().FullName;

  public void Dispose() => Directory.Delete(directory, recursive: true);

  private string CreateFile(string name, string content)
  {
    var path = Path.Combine(directory, name);
    File.WriteAllText(path, content);
    return path;
  }

  // A blue rectangle that fills an SVG, with a transparent hole in the middle.
  private string CreateSvg(int width, int height) => CreateFile("shape.svg", $"""
    <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width} {height}">
      <path fill="blue" fill-rule="evenodd" d="M0 0H{width}V{height}H0Z M{width / 4} {height / 4}V{height * 3 / 4}H{width * 3 / 4}V{height / 4}Z"/>
    </svg>
    """);

  // The same shape as CreateSvg.
  private string CreatePng(int width, int height)
  {
    using var bitmap = new SKBitmap(width, height);
    using var canvas = new SKCanvas(bitmap);
    canvas.Clear(SKColors.Blue);
    canvas.ClipRect(new SKRect(width / 4, height / 4, width * 3 / 4, height * 3 / 4));
    canvas.Clear(SKColors.Transparent);
    canvas.Flush();
    using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
    var path = Path.Combine(directory, "shape.png");
    File.WriteAllBytes(path, data.ToArray());
    return path;
  }

  // The area that is not white.
  private static SKRectI MeasureInk(SKBitmap bitmap)
  {
    var ink = from x in Enumerable.Range(0, bitmap.Width)
              from y in Enumerable.Range(0, bitmap.Height)
              where bitmap.GetPixel(x, y) != SKColors.White
              select (x, y);
    var points = ink.ToList();
    return new SKRectI(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x) + 1, points.Max(p => p.y) + 1);
  }

  [Theory]
  [InlineData("A", 100, 300)]
  [InlineData("A", 300, 100)]
  [InlineData("gjpqy", 200, 200)]
  [InlineData("★", 150, 150)]
  public void Symbol_FillsTheSpaceAndIsCentred(string text, int width, int height)
  {
    using var bitmap = ImageHelper.RenderSymbol(text, width, height);
    var ink = MeasureInk(bitmap);
    Assert.Equal((width, height), (bitmap.Width, bitmap.Height));
    Assert.True(ink.Width >= width - 2 || ink.Height >= height - 2, $"Only fills {ink}");
    Assert.InRange(ink.Left - (width - ink.Right), -1, 1);
    Assert.InRange(ink.Top - (height - ink.Bottom), -1, 1);
  }

  [Theory]
  [InlineData("")]
  [InlineData(" ")]
  public void BlankSymbol_IsAnError(string text)
  {
    var error = Assert.Throws<InvalidDataException>(() => ImageHelper.RenderSymbol(text, 10, 10));
    Assert.Contains($"\"{text}\" has nothing to draw", error.Message);
  }

  [Theory]
  [InlineData(40, 20, 0, 25, 100, 75)]
  [InlineData(20, 40, 25, 0, 75, 100)]
  [InlineData(400, 400, 0, 0, 100, 100)]
  public void Images_KeepTheirProportions(int width, int height, int left, int top, int right, int bottom)
  {
    foreach (var path in new[] { CreateSvg(width, height), CreatePng(width, height) })
    {
      using var bitmap = ImageHelper.RenderImage(path, 100, 100);
      Assert.Equal(new SKRectI(left, top, right, bottom), MeasureInk(bitmap));
      Assert.Equal(SKColors.Blue, bitmap.GetPixel(left + 2, top + 2));
      Assert.Equal(SKColors.White, bitmap.GetPixel(50, 50)); // the hole
    }
  }

  [Theory]
  [InlineData("broken.png", "not an image")]
  [InlineData("empty.jpg", "")]
  [InlineData("broken.svg", "<svg")]
  [InlineData("empty.svg", "")]
  [InlineData("other.svg", "<html/>")]
  public void UnreadableImage_IsAnErrorThatNamesIt(string name, string content)
  {
    var path = CreateFile(name, content);
    var error = Assert.Throws<InvalidDataException>(() => ImageHelper.RenderImage(path, 10, 10));
    Assert.Contains(name, error.Message);
  }
}
