using CommandLine;
using PuzzleShared;

namespace Dot2DotGenerator.Tests;

public class CommandLineHelperTests
{
  public class Options
  {
    [Option("input", Required = true)]
    public string InputPath { get; set; } = null!;
  }

  [Fact]
  public void Run_PassesTheOptionsOn()
  {
    string? input = null;
    Assert.Equal(0, CommandLineHelper.Run<Options>(["--input", "a.json"], options => input = options.InputPath, "Failed."));
    Assert.Equal("a.json", input);
  }

  [Fact]
  public void Run_ReportsUnusableDefinitions() =>
    Assert.Equal(1, CommandLineHelper.Run<Options>(["--input", "a.json"], _ => throw new InvalidDataException("Bad."), "Failed."));

  [Fact]
  public void Run_ReportsUnusableArguments() =>
    Assert.Equal(1, CommandLineHelper.Run<Options>([], _ => Assert.Fail("The action should not run."), "Failed."));

  [Fact]
  public void Run_DoesNotHideBugs() =>
    Assert.Throws<InvalidOperationException>(() =>
      CommandLineHelper.Run<Options>(["--input", "a.json"], _ => throw new InvalidOperationException(), "Failed."));
}
