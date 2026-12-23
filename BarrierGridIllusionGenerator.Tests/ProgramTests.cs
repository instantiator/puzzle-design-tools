using SkiaSharp;

namespace BarrierGridIllusionGenerator.Tests;

public sealed class ProgramTests : IDisposable
{
  private readonly string directory = Directory.CreateTempSubdirectory().FullName;

  public void Dispose() => Directory.Delete(directory, recursive: true);

  private string PathOf(string name) => Path.Combine(directory, name);

  private int Run(string input, string barrier = "barrier.png") =>
    Program.Main(["--input", input, "--output-composite", PathOf("composite.png"), "--output-barrier", PathOf(barrier)]);

  private int RunJson(string json, string barrier = "barrier.png")
  {
    File.WriteAllText(PathOf("input.json"), json);
    return Run(PathOf("input.json"), barrier);
  }

  private static string CreateJson(string inputs) => $$"""
    { "inputs": [{{inputs}}], "outputWidth": 10, "outputHeight": 10, "outputUnit": "mm", "sliceWidth": 1, "sliceUnit": "mm" }
    """;

  private const string SYMBOLS = """{ "kind": "symbol", "value": "A" }, { "kind": "symbol", "value": "B" }""";

  [Theory]
  [InlineData("sample-barrier-SEA.json", 2880, 2880)]
  [InlineData("sample-barrier-images.json", 3600, 2400)]
  public void Sample_WritesTwoImagesOfTheSameSize(string sample, int width, int height)
  {
    Assert.Equal(0, Run(Path.Combine(AppContext.BaseDirectory, sample)));

    foreach (var name in new[] { "composite.png", "barrier.png" })
    {
      Assert.Equal(new SKSizeI(width, height), SKBitmap.DecodeBounds(PathOf(name)).Size);
    }
  }

  [Fact]
  public void Formats_CanBeMixed()
  {
    Assert.Equal(0, RunJson(CreateJson(SYMBOLS), "barrier.jpg"));
    using var codec = SKCodec.Create(PathOf("barrier.jpg"));
    Assert.Equal(SKEncodedImageFormat.Jpeg, codec.EncodedFormat);
  }

  [Theory]
  [InlineData("not json", "barrier.png")]
  [InlineData("{}", "barrier.png")]
  [InlineData(SYMBOLS + ", null", "barrier.png")]
  [InlineData(SYMBOLS + """, { "kind": "sound", "value": "A" }""", "barrier.png")]
  [InlineData(SYMBOLS + """, { "kind": "image", "value": "missing.png" }""", "barrier.png")]
  [InlineData(SYMBOLS, "barrier.gif")]
  public void UnusableInput_IsAnErrorAndWritesNothing(string content, string barrier)
  {
    var json = content.StartsWith(SYMBOLS, StringComparison.Ordinal) ? CreateJson(content) : content;

    Assert.Equal(1, RunJson(json, barrier));

    Assert.Equal(["input.json"], Directory.GetFiles(directory).Select(Path.GetFileName));
  }

  [Fact]
  public void MissingInput_IsAnError() => Assert.Equal(1, Run(PathOf("missing.json")));
}
