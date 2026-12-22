using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;
using CommandLine;
using Svg;

namespace Dot2DotGenerator;

/// <summary>Command line tool that turns a puzzle definition into an SVG.</summary>
public class Program
{
  /// <summary>Parsed from the arguments. Both paths are required.</summary>
  public class Options
  {
    /// <summary>Path of the JSON puzzle definition.</summary>
    [Option('i', "input", Required = true, HelpText = "Input definitions path.")]
    public string InputPath { get; set; } = null!;

    /// <summary>Path of the SVG to write.</summary>
    [Option('o', "output", Required = true, HelpText = "Output path.")]
    public string OutputPath { get; set; } = null!;
  }

  /// <summary>Reads the options and writes the puzzle.</summary>
  public static void Main(string[] args)
  {
    Parser.Default.ParseArguments<Options>(args).WithParsed<Options>(GenerateSvg);
  }

  private static void GenerateSvg(Options options)
  {
    var definitions = JsonSerializer.Deserialize<InputDefinition>(File.ReadAllText(options.InputPath))!;

    var svg = Generator.Generate(definitions, options.InputPath);
    svg.Write(options.OutputPath);
  }
}
