using System.Drawing;
using Svg;

namespace Dot2DotGenerator.Tests;

public class OutlinerTests
{
  private static List<List<(int X, int Y)>> Outlines(params int[][] cells) => new Outliner(cells).GetOutlines();

  [Fact]
  public void NoCells_NoOutlines() => Assert.Empty(Outlines());

  [Fact]
  public void SingleCell_IsASquare() =>
    Assert.Equivalent(new[] { (2, 3), (3, 3), (3, 4), (2, 4) }, Assert.Single(Outlines([2, 3])), strict: true);

  [Fact]
  public void AdjacentCells_ShareOneOutlineWithoutRedundantCorners() =>
    Assert.Equivalent(new[] { (0, 0), (2, 0), (2, 1), (0, 1) }, Assert.Single(Outlines([0, 0], [1, 0])), strict: true);

  [Fact]
  public void CellsTouchingAtACorner_ShareOneOutline() => Assert.Equal(8, Assert.Single(Outlines([0, 0], [1, 1])).Count);

  [Fact]
  public void SeparateCells_HaveSeparateOutlines() => Assert.Equal(2, Outlines([0, 0], [2, 0]).Count);

  [Fact]
  public void RepeatedCell_IsOutlinedOnce() => Assert.Single(Outlines([0, 0], [0, 0]));

  [Fact]
  public void Hole_HasItsOwnOutline()
  {
    var outlines = Outlines([0, 0], [1, 0], [2, 0], [0, 1], [2, 1], [0, 2], [1, 2], [2, 2]);
    Assert.Equal(2, outlines.Count);
    Assert.Contains(outlines, o => o.ToHashSet().SetEquals([(0, 0), (3, 0), (3, 3), (0, 3)]));
    Assert.Contains(outlines, o => o.ToHashSet().SetEquals([(1, 1), (2, 1), (2, 2), (1, 2)]));
  }

  [Fact]
  public void AsSvg_AppliesStyleAndCellSize()
  {
    var palette = new DotPalette { new() { Name = "blue", Hex = "#a0c4ff" } };
    var style = new OutlineData { Colour = "blue", Width = 0.1m };

    var group = new Outliner([[1, 1]]).AsSvg(style, palette, 2, 3);

    var polygon = Assert.IsType<SvgPolygon>(Assert.Single(group.Children));
    Assert.Equal(0.1f, polygon.StrokeWidth.Value);
    Assert.Equal(ColorTranslator.FromHtml("#a0c4ff").ToArgb(), Assert.IsType<SvgColourServer>(polygon.Stroke).Colour.ToArgb());
    Assert.Equal(SvgPaintServer.None, polygon.Fill);
    Assert.Equivalent(
      new[] { (2f, 3f), (4f, 3f), (4f, 6f), (2f, 6f) },
      polygon.Points.Chunk(2).Select(xy => (xy[0].Value, xy[1].Value)),
      strict: true);
  }
}
