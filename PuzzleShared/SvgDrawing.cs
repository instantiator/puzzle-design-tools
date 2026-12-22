using System.Drawing;
using Svg;

namespace PuzzleShared;

/// <summary>SVG drawing that is common to every kind of puzzle.</summary>
public static class SvgDrawing
{
  /// <summary>Creates a document that shows the given area, where 1 unit is 1cm.</summary>
  public static SvgDocument CreateDocument(float x, float y, float width, float height) => new()
  {
    // without a unit, viewers treat these as pixels and preview a tiny image
    Width = new SvgUnit(SvgUnitType.Centimeter, width),
    Height = new SvgUnit(SvgUnitType.Centimeter, height),
    ViewBox = new SvgViewBox(x, y, width, height)
  };

  /// <summary>Converts a CSS colour to a fill or stroke. Throws <see cref="InvalidDataException"/> if it is not recognised.</summary>
  public static SvgPaintServer ParsePaint(string css)
  {
    if (css.Equals("transparent", StringComparison.OrdinalIgnoreCase))
    {
      return SvgPaintServer.None;
    }

    try
    {
      if (new SvgColourConverter().ConvertFromInvariantString(css) is Color { IsEmpty: false } colour)
      {
        return new SvgColourServer(colour);
      }
    }
    catch (Exception e) when (e is ArgumentException or FormatException or SvgException)
    {
      throw new InvalidDataException($"Colour is not recognised: {css}", e);
    }
    throw new InvalidDataException($"Colour is not recognised: {css}");
  }

  /// <summary>Draws a label as a full-width band with its top at <paramref name="y"/>, shrinking the text to fit.</summary>
  public static SvgGroup RenderLabel(string text, SvgPaintServer foreground, SvgPaintServer background, float y, float width, float height)
  {
    // ponytail: assumes an average character is 0.6 x font size wide; measure the text if labels fit badly
    var fontSize = Math.Min(height * 0.6f, width * 0.9f / (0.6f * Math.Max(1, text.Length)));

    var group = new SvgGroup();
    group.Children.Add(new SvgRectangle()
    {
      X = 0,
      Y = y,
      Width = width,
      Height = height,
      Fill = background
    });
    group.Children.Add(new SvgText(text)
    {
      X = [width / 2],
      Y = [y + height / 2 + fontSize * 0.35f], // y is the text's baseline, so drop it to centre the capitals
      FontSize = fontSize,
      FontFamily = "sans-serif",
      TextAnchor = SvgTextAnchor.Middle,
      Fill = foreground
    });
    return group;
  }
}
