using System.Drawing;
using Svg;
using Svg.Pathing;
using static Dot2DotGenerator.DotShape;

namespace Dot2DotGenerator.Tests;

public class DotShapeTests
{
  public static TheoryData<KnownShape> DrawableShapes => new(Enum.GetValues<KnownShape>().Where(s => s != KnownShape.Random));

  // Reads coordinates directly, as measuring with System.Drawing needs libgdiplus on a Mac.
  private static List<PointF> GetPoints(SvgPathBasedElement element) => element switch
  {
    SvgCircle c => [new(c.CenterX - c.Radius, c.CenterY), new(c.CenterX + c.Radius, c.CenterY)],
    SvgRectangle r => [new(r.X, r.Y), new(r.X + r.Width, r.Y + r.Height)],
    SvgPolygon p => p.Points.Chunk(2).Select(xy => new PointF(xy[0], xy[1])).ToList(),
    SvgPath p => p.PathData.Where(s => s is not SvgClosePathSegment).Select(s => s.End).ToList(),
    _ => throw new NotSupportedException(element.GetType().Name)
  };

  // Shapes are picked at random, so sample enough to see every allowed one.
  private static HashSet<KnownShape> PickedShapes(params string[] rules)
  {
    var shape = new DotShape { Rules = rules };
    return Enumerable.Range(0, 2000).Select(_ => shape.AsShape()).ToHashSet();
  }

  [Fact]
  public void NamedShapes_IgnoreCaseAndAllowOnlyThose() =>
    Assert.Equal([KnownShape.Circle, KnownShape.Star5], PickedShapes("CIRCLE", "star5"));

  [Fact]
  public void Random_AllowsEveryDrawableShape() =>
    Assert.Equal(Enum.GetValues<KnownShape>().Where(s => s != KnownShape.Random).ToHashSet(), PickedShapes("random"));

  [Theory]
  [InlineData("!star5")]
  [InlineData("random", "!star5")]
  public void Exclusion_AllowsEveryOtherShape(params string[] rules)
  {
    var shapes = PickedShapes(rules);
    Assert.DoesNotContain(KnownShape.Star5, shapes);
    Assert.Equal(Enum.GetValues<KnownShape>().Length - 2, shapes.Count);
  }

  [Theory]
  [InlineData()]
  [InlineData("circle", "!circle")]
  public void UnsatisfiableRules_Throw(params string[] rules) =>
    Assert.Throws<InvalidOperationException>(() => new DotShape { Rules = rules }.AsShape());

  [Fact]
  public void UnknownShape_Throws() =>
    Assert.Throws<ArgumentException>(() => new DotShape { Rules = ["blob"] }.AsShape());

  [Theory]
  [MemberData(nameof(DrawableShapes))]
  public void AsSvg_DrawsAroundTheRequestedPoint(KnownShape shape)
  {
    var points = GetPoints(new DotShape { Rules = [shape.ToString()] }.AsSvg(5, 7, 1, 1));

    // stars are deliberately enlarged, by up to 1.4
    Assert.All(points, p => Assert.InRange(MathF.Sqrt(MathF.Pow(p.X - 5, 2) + MathF.Pow(p.Y - 7, 2)), 0, 0.71f));
    Assert.InRange(5 - points.Min(p => p.X), 0.4f, 0.71f);
    Assert.InRange(points.Max(p => p.X) - 5, 0.4f, 0.71f);
  }

  [Fact]
  public void WithRandomRotation_TurnsAboutTheGivenPoint()
  {
    var element = DotShape.WithRandomRotation(new SvgCircle(), 3, 4);
    var rotation = Assert.IsType<Svg.Transforms.SvgRotate>(Assert.Single(element.Transforms));
    Assert.Equal((3f, 4f), (rotation.CenterX, rotation.CenterY));
    Assert.InRange(rotation.Angle, 0, 360);
  }
}
