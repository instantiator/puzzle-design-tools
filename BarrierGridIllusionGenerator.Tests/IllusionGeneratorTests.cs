using BarrierGridIllusionGenerator.DTO;
using SkiaSharp;

namespace BarrierGridIllusionGenerator.Tests;

public sealed class IllusionGeneratorTests : IDisposable
{
  private static readonly SKColor[] COLOURS = [SKColors.Red, SKColors.Lime, SKColors.Blue, SKColors.Yellow];
  private const int GUIDE_HEIGHT = 144; // 6mm at 24 pixels per mm, the scale for 1mm slices

  private readonly string directory = Directory.CreateTempSubdirectory().FullName;

  public void Dispose() => Directory.Delete(directory, recursive: true);

  private string InputPath => Path.Combine(directory, "input.json");

  // Each input is a solid colour, big enough to fill the picture.
  private BarrierIllusionInput CreateInput(int count = 3, decimal width = 20, decimal height = 15, string unit = "mm", decimal slice = 1, string sliceUnit = "mm") => new()
  {
    Inputs = [.. COLOURS.Take(count).Select((colour, i) => new InputData { Kind = InputType.Image, Value = CreateImage($"{i}.svg", colour) })],
    OutputWidth = width,
    OutputHeight = height,
    OutputUnit = unit,
    SliceWidth = slice,
    SliceUnit = sliceUnit
  };

  private string CreateImage(string name, SKColor colour)
  {
    File.WriteAllText(Path.Combine(directory, name), $"""
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><path fill="#{colour.ToString()[3..]}" d="M-1000-1000H1000V1000H-1000Z"/></svg>
      """);
    return name;
  }

  private Illusion Generate(BarrierIllusionInput input) => IllusionGenerator.Generate(input, InputPath);

  private static List<SKColor> Row(SKBitmap bitmap, int y) => [.. Enumerable.Range(0, bitmap.Width).Select(x => bitmap.GetPixel(x, y))];

  private static List<SKColor> Column(SKBitmap bitmap, int x) => [.. Enumerable.Range(0, bitmap.Height).Select(y => bitmap.GetPixel(x, y))];

  // The length of each run of the same colour.
  private static List<(SKColor Colour, int Length)> Runs(List<SKColor> colours)
  {
    var runs = new List<(SKColor Colour, int Length)>();
    foreach (var colour in colours)
    {
      if (runs.Count > 0 && runs[^1].Colour == colour)
      {
        runs[^1] = (colour, runs[^1].Length + 1);
      }
      else
      {
        runs.Add((colour, 1));
      }
    }
    return runs;
  }

  [Theory]
  [InlineData(2)]
  [InlineData(3)]
  [InlineData(4)]
  public void SlidingTheBarrier_ShowsOneInputAtATime(int count)
  {
    using var illusion = Generate(CreateInput(count));
    var composite = Row(illusion.Composite, 200);
    var barrier = Row(illusion.Barrier, 200);

    for (var step = 0; step < count; step++)
    {
      var offset = step * 24;
      var visible = Enumerable.Range(offset, composite.Count - offset)
        .Where(x => barrier[x - offset].Alpha == 0)
        .Select(x => composite[x]);
      Assert.Equal([COLOURS[step]], visible.Distinct());
    }
  }

  [Theory]
  [InlineData(1, "mm", 24)]
  [InlineData(0.7, "mm", 17)]
  [InlineData(0.0625, "in", 38)]
  [InlineData(0.1, "cm", 24)]
  public void EverySlice_IsTheSameWholeNumberOfPixels(double slice, string unit, int pixels)
  {
    using var illusion = Generate(CreateInput(slice: (decimal)slice, sliceUnit: unit));

    var slices = Runs(Row(illusion.Composite, 200));
    Assert.Equal((SKColors.Black, 2 * pixels), slices[0]); // the start guide
    Assert.All(slices[1..^1], run => Assert.Equal(pixels, run.Length));
    Assert.Equal([SKColors.Red, SKColors.Lime, SKColors.Blue, SKColors.Red], slices[1..5].Select(run => run.Colour));

    var bars = Runs(Row(illusion.Barrier, 200));
    Assert.All(bars[..^1], run => Assert.Equal(run.Colour == SKColors.Black ? 2 * pixels : pixels, run.Length));
    Assert.Equal(SKColors.Black, bars[0].Colour);
  }

  [Fact]
  public void Images_AreTheRequestedSize()
  {
    using var illusion = Generate(CreateInput(slice: 0.7m));
    Assert.Equal(illusion.Composite.Info.Size, illusion.Barrier.Info.Size);
    Assert.InRange(illusion.Composite.Width / illusion.PixelsPerMetre, 0.01997m, 0.02003m);
    Assert.InRange(illusion.Composite.Height / illusion.PixelsPerMetre, 0.01497m, 0.01503m);
  }

  [Theory]
  [InlineData(2, 1.5, "cm")]
  [InlineData(0.787401575, 0.590551181, "IN")]
  public void EquivalentUnits_GiveTheSameImages(double width, double height, string unit)
  {
    using var expected = Generate(CreateInput());
    using var actual = Generate(CreateInput(width: (decimal)width, height: (decimal)height, unit: unit));
    Assert.Equal(expected.Composite.Bytes, actual.Composite.Bytes);
    Assert.Equal(expected.Barrier.Bytes, actual.Barrier.Bytes);
  }

  [Fact]
  public void StartGuide_MatchesTheFirstBar()
  {
    var input = CreateInput();
    using var shown = Generate(input);
    input.ShowStartGuide = false;
    using var hidden = Generate(input);

    for (var y = GUIDE_HEIGHT; y < shown.Barrier.Height; y++)
    {
      Assert.Equal(Row(shown.Barrier, y)[..48], Row(shown.Composite, y)[..48]);
      Assert.All(Row(hidden.Composite, y)[..48], pixel => Assert.Equal(SKColors.White, pixel));
      Assert.Equal(Row(shown.Composite, y)[48..], Row(hidden.Composite, y)[48..]);
    }
  }

  [Theory]
  [InlineData(false, false)]
  [InlineData(true, false)]
  [InlineData(false, true)]
  [InlineData(true, true)]
  public void Guides_AreOnlyInTheirOwnSpace(bool top, bool bottom)
  {
    var input = CreateInput();
    input.ShowTopGuide = top;
    input.ShowBottomGuide = bottom;
    using var illusion = Generate(input);
    var height = illusion.Composite.Height;
    var pictureTop = top ? GUIDE_HEIGHT : 0;
    var pictureBottom = height - (bottom ? GUIDE_HEIGHT : 0);

    // the first gap shows red for the height of the picture, and nothing else
    var gap = Column(illusion.Composite, 48 + 10);
    Assert.All(gap[pictureTop..pictureBottom], pixel => Assert.Equal(SKColors.Red, pixel));
    Assert.DoesNotContain(SKColors.Red, gap[..pictureTop].Concat(gap[pictureBottom..]));

    if (top)
    {
      AssertGuide(illusion, 0);
    }
    if (bottom)
    {
      AssertGuide(illusion, height - GUIDE_HEIGHT);
    }
  }

  private static void AssertGuide(Illusion illusion, int top)
  {
    // away from the chevron, the composite has two lines
    var lines = Runs(Column(illusion.Composite, illusion.Composite.Width - 1)[top..(top + GUIDE_HEIGHT)]);
    Assert.Equal([SKColors.White, SKColors.Black, SKColors.White, SKColors.Black, SKColors.White], lines.Select(run => run.Colour));

    // the barrier has a dash as wide as its first bar
    var dash = Runs(Column(illusion.Barrier, 0)[top..(top + GUIDE_HEIGHT)]);
    Assert.Equal([SKColors.Empty, SKColors.Black, SKColors.Empty], dash.Select(run => run.Colour));
    Assert.Equal((SKColors.Black, 48), Runs(Row(illusion.Barrier, top + dash[0].Length))[0]);

    // the dash fits between the lines, with space on both sides
    var gapTop = lines[0].Length + lines[1].Length;
    Assert.InRange(dash[0].Length, gapTop + 10, gapTop + lines[2].Length);
    Assert.InRange(dash[0].Length + dash[1].Length, gapTop, gapTop + lines[2].Length - 10);

    // the chevron is after the dash, and its border breaks the lines
    var upperLine = Row(illusion.Composite, top + lines[0].Length + 1);
    Assert.All(upperLine[..48], pixel => Assert.Equal(SKColors.Black, pixel));
    Assert.Contains(SKColors.White, upperLine);
    var between = Runs(Row(illusion.Composite, top + GUIDE_HEIGHT / 2));
    Assert.Equal(SKColors.White, between[0].Colour);
    Assert.True(between[0].Length > 48);
    Assert.Equal(2, between.Count(run => run.Colour == SKColors.Black));
  }

  [Fact]
  public void Symbols_AreDrawn()
  {
    var input = CreateInput();
    input.Inputs = [new() { Kind = InputType.Symbol, Value = "S" }, new() { Kind = InputType.Symbol, Value = "E" }];
    input.ShowStartGuide = false;
    using var illusion = Generate(input);
    Assert.Contains(SKColors.Black, Row(illusion.Composite, 250));
  }

  private void AssertRejected(BarrierIllusionInput input, string problem)
  {
    var error = Assert.Throws<InvalidDataException>(() => Generate(input));
    Assert.Contains(problem, error.Message);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  public void TooFewInputs_IsAnError(int count) => AssertRejected(CreateInput(count), "at least 2");

  [Theory]
  [InlineData(0, 15, 1, "OutputWidth is 0")]
  [InlineData(20, -1, 1, "OutputHeight is -1")]
  [InlineData(20, 15, 0, "SliceWidth is 0")]
  [InlineData(1e20, 15, 1, "OutputWidth is 1")]
  [InlineData(20, 15, 0.001, "too thin")]
  [InlineData(20, 700, 1, "no more than 68cm")]
  [InlineData(4.9, 15, 1, "at least 5 times")]
  [InlineData(20, 6, 1, "no space")]
  public void UnusableSize_IsAnError(double width, double height, double slice, string problem) =>
    AssertRejected(CreateInput(width: (decimal)width, height: (decimal)height, slice: (decimal)slice), problem);

  [Fact]
  public void NarrowestOutput_ShowsASliceOfEachInput()
  {
    using var illusion = Generate(CreateInput(width: 5));
    Assert.Equal([SKColors.Black, .. COLOURS[..3]], Runs(Row(illusion.Composite, 200)).Select(run => run.Colour));
  }

  [Theory]
  [InlineData("px", "mm", "OutputUnit is not recognised: \"px\"")]
  [InlineData("mm", "", "SliceUnit is not recognised: \"\"")]
  public void UnknownUnit_IsAnError(string unit, string sliceUnit, string problem) =>
    AssertRejected(CreateInput(unit: unit, sliceUnit: sliceUnit), problem);

  [Fact]
  public void MissingImage_IsAnError()
  {
    var input = CreateInput();
    input.Inputs = [.. input.Inputs, new() { Kind = InputType.Image, Value = "missing.png" }];
    var error = Assert.Throws<FileNotFoundException>(() => Generate(input));
    Assert.Contains("missing.png", error.Message);
  }
}
