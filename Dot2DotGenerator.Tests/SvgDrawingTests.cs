using System.Drawing;
using PuzzleShared;
using Svg;

namespace Dot2DotGenerator.Tests;

public class SvgDrawingTests
{
  [Theory]
  [InlineData("red", 255, 0, 0)]
  [InlineData("#caffbf", 202, 255, 191)]
  [InlineData("#fff", 255, 255, 255)]
  [InlineData("rgb(1, 2, 3)", 1, 2, 3)]
  public void ParsePaint_ReadsCssColours(string css, int red, int green, int blue)
  {
    var paint = Assert.IsType<SvgColourServer>(SvgDrawing.ParsePaint(css));
    Assert.Equal(Color.FromArgb(red, green, blue).ToArgb(), paint.Colour.ToArgb());
  }

  [Theory]
  [InlineData("transparent")]
  [InlineData("Transparent")]
  public void ParsePaint_TransparentIsNotPainted(string css) =>
    Assert.Same(SvgPaintServer.None, SvgDrawing.ParsePaint(css));

  [Theory]
  [InlineData("")]
  [InlineData("#12345")]
  [InlineData("not-a-colour")]
  [InlineData("rgb(1, 2)")]
  public void ParsePaint_RejectsUnknownColours(string css) =>
    Assert.Throws<InvalidDataException>(() => SvgDrawing.ParsePaint(css));
}
