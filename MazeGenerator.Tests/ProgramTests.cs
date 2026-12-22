using System.Xml.Linq;

namespace MazeGenerator.Tests;

public sealed class ProgramTests : IDisposable
{
  private readonly string directory = Directory.CreateTempSubdirectory().FullName;

  public void Dispose() => Directory.Delete(directory, recursive: true);

  private string PathOf(string name) => Path.Combine(directory, name);

  private int Run(params string[] extraArguments) =>
    Program.Main(["--input", PathOf("maze.json"), "--output-maze", PathOf("maze.svg"), .. extraArguments]);

  [Fact]
  public void Sample_WritesTheSameMazeWithAndWithoutItsSolution()
  {
    File.Copy(Path.Combine(AppContext.BaseDirectory, "sample-maze.json"), PathOf("maze.json"));

    Assert.Equal(0, Run("--output-solution", PathOf("solution.svg")));

    Assert.Equal(Find("maze.svg", "path"), Find("solution.svg", "path"));
    Assert.Empty(Find("maze.svg", "polyline"));
    Assert.Single(Find("solution.svg", "polyline"));
  }

  [Fact]
  public void Solution_IsOptional()
  {
    File.WriteAllText(PathOf("maze.json"), """{ "Width": 3, "Height": 3, "Start": [0, 0], "End": [2, 2] }""");

    Assert.Equal(0, Run());

    Assert.Equal(["maze.json", "maze.svg"], Directory.GetFiles(directory).Select(Path.GetFileName).Order());
  }

  [Theory]
  [InlineData("not json")]
  [InlineData("""{ "Width": 3, "Height": 3, "Start": [0, 0], "End": [2, 9] }""")]
  [InlineData("""{ "Width": 3, "Height": 3, "Start": [0, 0], "End": [2, 2], "Style": { "WallColour": "nope" } }""")]
  public void UnusableDefinition_IsAnError(string json)
  {
    File.WriteAllText(PathOf("maze.json"), json);

    Assert.Equal(1, Run());

    Assert.False(File.Exists(PathOf("maze.svg")));
  }

  [Fact]
  public void MissingInput_IsAnError() => Assert.Equal(1, Run());

  // Reads plain XML, as Svg can only open files where GDI+ is installed.
  private List<string> Find(string file, string element) =>
    [.. XDocument.Load(PathOf(file)).Descendants().Where(e => e.Name.LocalName == element).Select(e => e.ToString())];
}
