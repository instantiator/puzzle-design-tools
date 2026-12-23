using System.Text.Json;
using CommandLine;

namespace PuzzleShared;

/// <summary>Runs command line tools that turn a definition into files.</summary>
public static class CommandLineHelper
{
  /// <summary>
  /// Parses the arguments and passes them to <paramref name="action"/>.
  /// Returns 0 if it succeeds, or 1 if the arguments, definition or files are not usable.
  /// The reason is printed after <paramref name="failureMessage"/>.
  /// </summary>
  public static int Run<TOptions>(string[] args, Action<TOptions> action, string failureMessage) =>
      Parser.Default.ParseArguments<TOptions>(args).MapResult(options => Attempt(() => action(options), failureMessage), _ => 1);

  private static int Attempt(Action action, string failureMessage)
  {
    try
    {
      action();
      return 0;
    }
    catch (Exception e) when (e is JsonException or InvalidDataException or IOException or UnauthorizedAccessException)
    {
      Console.Error.WriteLine($"{failureMessage} {e.Message}");
      return 1;
    }
  }
}
