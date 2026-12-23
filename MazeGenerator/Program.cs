using CommandLine;
using MazeGenerator.DTO;
using PuzzleShared;

namespace MazeGenerator;

/// <summary>Command line tool that turns a maze definition into SVGs of the maze and its solution.</summary>
public class Program
{
  /// <summary>Parsed from the arguments.</summary>
  public class Options
  {
    /// <summary>Path of the JSON maze definition.</summary>
    [Option("input", Required = true, HelpText = "Path of the JSON maze definition.")]
    public string InputPath { get; set; } = null!;

    /// <summary>Path of the maze SVG to write.</summary>
    [Option("output-maze", Required = true, HelpText = "Path of the maze SVG to write.")]
    public string MazePath { get; set; } = null!;

    /// <summary>Path of the solution SVG to write, or null to leave it out.</summary>
    [Option("output-solution", HelpText = "Path of the solution SVG to write.")]
    public string? SolutionPath { get; set; }
  }

  /// <summary>Returns 0 if the maze was written, or 1 if the arguments or definition were not usable.</summary>
  public static int Main(string[] args) =>
      CommandLineHelper.Run<Options>(args, GenerateSvgs, "Could not generate the maze.");

  private static void GenerateSvgs(Options options)
  {
    var data = MazeData.FromJson(File.ReadAllText(options.InputPath));
    CsvPathIngester.Ingest(data, options.InputPath);
    var maze = MazeGenerator.Generate(data);
    Generator.Generate(maze, data, solution: false).Write(options.MazePath);
    if (options.SolutionPath != null)
    {
      Generator.Generate(maze, data, solution: true).Write(options.SolutionPath);
    }
  }
}
