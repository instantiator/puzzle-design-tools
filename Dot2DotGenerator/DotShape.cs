using System.Data;
using System.Drawing;
using System.Globalization;
using System.Text.Json.Serialization;
using Svg;
using Svg.Transforms;

namespace Dot2DotGenerator;

/// <summary>Chooses and draws a shape by rule.</summary>
public class DotShape
{
  private static float STROKE_WIDTH = 0.02f; // thin, so the outline does not hide the fill of narrow shapes
  // Stars fill little of their bounds, so enlarge them (beyond MaxSize) to look as big as the other shapes.
  private static float STAR5_SCALE = 1.3f;
  private static float HOLIDAY_STAR_SCALE = 1.4f;

  /// <summary>The shapes that rules can refer to, ignoring case.</summary>
  public enum KnownShape
  {
    /// <summary>Its diameter is the dot size.</summary>
    Circle,
    /// <summary>Its sides are the dot size.</summary>
    Square,
    /// <summary>Isosceles, as wide and as tall as the dot size, and points down until it is rotated.</summary>
    Triangle,
    /// <summary>A star with 4 points, taller than it is wide.</summary>
    HolidayStar,
    /// <summary>Drawn 1.3 times larger than the dot size, as it fills so little of its bounds.</summary>
    Star5,
    /// <summary>Has four equal arms, each about a third as wide as the whole shape.</summary>
    Cross,
    /// <summary>Follows an N-like path that is wider than it is tall.</summary>
    ZigZag,
    /// <summary>A ring, whose hole is half the diameter of the whole shape.</summary>
    CircleOutline,
    /// <summary>A frame, whose hole is half the width of the whole shape.</summary>
    SquareOutline,
    /// <summary>A frame that is equally thick on all three sides.</summary>
    TriangleOutline,
    /// <summary>Any of the other shapes.</summary>
    Random
  }

  /// <summary>
  /// Rules are combined, in any order: "circle" allows a shape, "random" allows every shape, "!circle" excludes one.
  /// If there are only exclusions, every other shape is allowed.
  /// </summary>
  public IEnumerable<string> Rules { get; set; } = new List<string>();

  /// <summary>Picks a shape that satisfies the rules.</summary>
  public KnownShape AsShape()
  {
    if (!Rules.Any())
    {
      throw new InvalidOperationException("Shape needs at least one entry in Rules.");
    }

    var excluded = Rules.Where(r => r.StartsWith('!')).Select(r => Enum.Parse<KnownShape>(r[1..], true));
    var allowed = Rules.Where(r => !r.StartsWith('!')).Select(r => Enum.Parse<KnownShape>(r, true)).ToList();
    if (allowed.Count == 0 || allowed.Contains(KnownShape.Random))
    {
      allowed = Enum.GetValues<KnownShape>().ToList();
    }

    var shapes = allowed.Except(excluded).Where(s => s != KnownShape.Random).ToArray();
    if (shapes.Length == 0)
    {
      throw new InvalidOperationException($"No shape satisfies all the rules: {string.Join(", ", Rules)}");
    }
    return shapes[Random.Shared.Next(shapes.Length)];
  }

  /// <summary>Draws a shape that satisfies the rules, centred on (<paramref name="x"/>, <paramref name="y"/>), at a random size in the given range.</summary>
  public SvgPathBasedElement AsSvg(float x, float y, float minSize, float maxSize)
  {
    return AsSvg(AsShape(), x, y, minSize, maxSize);
  }

  /// <summary>Turns an element by a random angle about the given centre.</summary>
  public static SvgPathBasedElement WithRandomRotation(SvgPathBasedElement element, float centreX, float centreY)
  {
    element.Transforms ??= new SvgTransformCollection();
    element.Transforms.Add(new SvgRotate(Generator.GetRandomSize(0, 360), centreX, centreY));
    return element;
  }

  private static SvgPathBasedElement AsSvg(KnownShape shape, float x, float y, float minSize, float maxSize)
  {
    switch (shape)
    {
      case KnownShape.Circle:
        return new SvgCircle()
        {
          CenterX = x,
          CenterY = y,
          Radius = Generator.GetRandomSize(minSize, maxSize) / 2,
          StrokeWidth = STROKE_WIDTH,
          Stroke = new SvgColourServer(Color.Black)
        };

      case KnownShape.Square:
        var squareSide = Generator.GetRandomSize(minSize, maxSize);
        return new SvgRectangle()
        {
          X = x - squareSide / 2,
          Y = y - squareSide / 2,
          Width = squareSide,
          Height = squareSide,
          StrokeWidth = STROKE_WIDTH,
          Stroke = new SvgColourServer(Color.Black)
        };

      case KnownShape.Triangle:
        var triSide = Generator.GetRandomSize(minSize, maxSize);
        return new SvgPolygon()
        {
          Points = new SvgPointCollection()
                    {
                        x - triSide / 2, y - triSide / 2,
                        x + triSide / 2, y - triSide / 2,
                        x, y + triSide / 2
                    },
          StrokeWidth = STROKE_WIDTH,
          Stroke = new SvgColourServer(Color.Black)
        };

      case KnownShape.Star5:
        return CreateStar(x, y, Generator.GetRandomSize(minSize, maxSize) * STAR5_SCALE, 5, [1f, 0.382f]);

      case KnownShape.HolidayStar:
        // 4 points: vertical axis longer than horizontal
        return CreateStar(x, y, Generator.GetRandomSize(minSize, maxSize) * HOLIDAY_STAR_SCALE, 4, [1f, 0.35f, 0.65f, 0.35f]);

      case KnownShape.Cross:
        return CreatePath(ToPathData(x, y, Generator.GetRandomSize(minSize, maxSize), [
          (-0.17f, -0.5f), (0.17f, -0.5f), (0.17f, -0.17f), (0.5f, -0.17f), (0.5f, 0.17f), (0.17f, 0.17f),
          (0.17f, 0.5f), (-0.17f, 0.5f), (-0.17f, 0.17f), (-0.5f, 0.17f), (-0.5f, -0.17f), (-0.17f, -0.17f)]));

      case KnownShape.ZigZag:
        return CreatePath(ToPathData(x, y, Generator.GetRandomSize(minSize, maxSize), [
          (-0.5f, 0f), (-0.17f, -0.4f), (0.17f, 0f), (0.5f, -0.4f),
          (0.5f, 0f), (0.17f, 0.4f), (-0.17f, 0f), (-0.5f, 0.4f)]));

      case KnownShape.CircleOutline:
        var outerRadius = Generator.GetRandomSize(minSize, maxSize) / 2;
        return CreatePath(ToCirclePathData(x, y, outerRadius) + ToCirclePathData(x, y, outerRadius / 2));

      case KnownShape.SquareOutline:
        var outlineSide = Generator.GetRandomSize(minSize, maxSize);
        (float, float)[] square = [(-0.5f, -0.5f), (0.5f, -0.5f), (0.5f, 0.5f), (-0.5f, 0.5f)];
        return CreatePath(ToPathData(x, y, outlineSide, square) + ToPathData(x, y, outlineSide / 2, square));

      case KnownShape.TriangleOutline:
        var outlineTriSide = Generator.GetRandomSize(minSize, maxSize);
        (float, float)[] triangle = [(-0.5f, -0.5f), (0.5f, -0.5f), (0f, 0.5f)];
        // shrink the hole towards the triangle's incentre, so the band is equally wide on every side
        const float holeScale = 0.4f;
        var holeY = y - 0.191f * outlineTriSide * (1 - holeScale);
        return CreatePath(ToPathData(x, y, outlineTriSide, triangle) + ToPathData(x, holeY, outlineTriSide * holeScale, triangle));

      default:
        return AsSvg(KnownShape.Circle, x, y, minSize, maxSize);

    }
  }

  // Vertices run clockwise from the top; radii (as a fraction of size / 2) repeat around the star.
  private static SvgPolygon CreateStar(float x, float y, float size, int tips, float[] radii)
  {
    var points = new SvgPointCollection();
    for (var i = 0; i < tips * 2; i++)
    {
      var angle = MathF.PI * i / tips;
      var radius = radii[i % radii.Length] * size / 2;
      points.Add(x + radius * MathF.Sin(angle));
      points.Add(y - radius * MathF.Cos(angle));
    }

    return new SvgPolygon()
    {
      Points = points,
      StrokeWidth = STROKE_WIDTH,
      StrokeLineJoin = SvgStrokeLineJoin.Round,
      Stroke = new SvgColourServer(Color.Black)
    };
  }

  // Vertices are relative to the centre, as fractions of size.
  private static string ToPathData(float x, float y, float size, (float X, float Y)[] vertices) =>
    "M" + string.Join("L", vertices.Select(v => string.Create(CultureInfo.InvariantCulture, $"{x + v.X * size},{y + v.Y * size}"))) + "Z";

  private static string ToCirclePathData(float x, float y, float radius) =>
    string.Create(CultureInfo.InvariantCulture,
      $"M{x - radius},{y}A{radius},{radius} 0 1 1 {x + radius},{y}A{radius},{radius} 0 1 1 {x - radius},{y}Z");

  // Even-odd fill, so an outline nested inside another becomes a hole.
  private static SvgPath CreatePath(string pathData)
  {
    return new SvgPath()
    {
      PathData = SvgPathBuilder.Parse(pathData),
      FillRule = SvgFillRule.EvenOdd,
      StrokeWidth = STROKE_WIDTH,
      StrokeLineJoin = SvgStrokeLineJoin.Round,
      Stroke = new SvgColourServer(Color.Black)
    };
  }
}
