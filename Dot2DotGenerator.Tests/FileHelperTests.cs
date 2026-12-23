using PuzzleShared;

namespace Dot2DotGenerator.Tests;

public sealed class FileHelperTests : IDisposable
{
  private readonly string directory = Directory.CreateTempSubdirectory().FullName;

  public void Dispose() => Directory.Delete(directory, recursive: true);

  private string CreateFile(string name)
  {
    var path = Path.Combine(directory, name);
    File.WriteAllText(path, "");
    return path;
  }

  [Fact]
  public void AbsolutePath_IsFound()
  {
    var path = CreateFile("points.csv");
    Assert.Equal(path, FileHelper.LocateFile(path, "elsewhere/input.json"));
  }

  [Fact]
  public void RelativePath_IsFoundBesideTheInputFile()
  {
    var path = CreateFile("points.csv");
    Assert.Equal(path, FileHelper.LocateFile("points.csv", Path.Combine(directory, "input.json")));
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("missing.csv")]
  public void MissingPath_IsNull(string? path) =>
    Assert.Null(FileHelper.LocateFile(path, Path.Combine(directory, "input.json")));

  [Fact]
  public void RequiredFile_IsFound()
  {
    var path = CreateFile("points.csv");
    Assert.Equal(path, FileHelper.LocateRequiredFile("points.csv", Path.Combine(directory, "input.json"), "PointCsv"));
  }

  [Fact]
  public void MissingRequiredFile_IsExplained()
  {
    var error = Assert.Throws<FileNotFoundException>(() => FileHelper.LocateRequiredFile("missing.csv", "input.json", "PointCsv"));
    Assert.Equal("PointCsv was not found: \"missing.csv\". Correct its path, or put the file beside input.json.", error.Message);
  }

  [Theory]
  [InlineData("a,,b\n,,\n", new[] { "a", "", "b" }, new[] { "", "", "" })]
  [InlineData("a,b\n\nc,d\n", new[] { "a", "b" }, new[] { "" }, new[] { "c", "d" })]
  [InlineData("a,b,c\r\nd\r\n", new[] { "a", "b", "c" }, new[] { "d" })]
  [InlineData("\uFEFFa,b\nc,d", new[] { "a", "b" }, new[] { "c", "d" })]
  [InlineData("\"a\", b \n\"c,d\",e\n", new[] { "a", "b" }, new[] { "c,d", "e" })]
  public void ReadCsv_ReadsEveryRow(string csv, params string[][] expected)
  {
    var path = CreateFile("grid.csv");
    File.WriteAllText(path, csv);
    Assert.Equal(expected, FileHelper.ReadCsv(path));
  }
}
