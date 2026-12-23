using CsvHelper;

namespace PuzzleShared;

/// <summary>Finds and reads files named in a puzzle definition.</summary>
public static class FileHelper
{
  /// <summary>Looks for a file at the path as given, then beside <paramref name="sourcePath"/>, then in the working and executable directories. Returns null if it is in none of them.</summary>
  public static string? LocateFile(string? path, string sourcePath)
  {
    string? foundPath = null;
    if (!string.IsNullOrEmpty(path))
    {
      // check if a file exists at the path, absolute path
      Console.WriteLine($"Checking if file exists at absolute path: {path}");
      if (File.Exists(path))
      {
        foundPath = path;
      }

      // check if a file exists at the path, relative to the input file
      if (foundPath == null)
      {
        var inputDirectory = Path.GetDirectoryName(sourcePath);
        Console.WriteLine($"Path for input file: {inputDirectory}");
        if (!string.IsNullOrEmpty(inputDirectory))
        {
          var relativePath = Path.Combine(inputDirectory, path);
          Console.WriteLine($"Checking if file exists at path relative to input file: {relativePath}");
          if (File.Exists(relativePath))
          {
            foundPath = relativePath;
          }
        }
      }

      // check if a file exists at the path, relative to the current working directory
      if (foundPath == null)
      {
        var workingDirectoryPath = Path.Combine(Directory.GetCurrentDirectory(), path);
        Console.WriteLine($"Checking if file exists at path relative to working directory: {workingDirectoryPath}");
        if (File.Exists(workingDirectoryPath))
        {
          foundPath = workingDirectoryPath;
        }
      }

      // check if a file exists at the path, relative to the executable directory
      if (foundPath == null)
      {
        var executableDirectoryPath = Path.Combine(AppContext.BaseDirectory, path);
        Console.WriteLine($"Checking if file exists at path relative to executable directory: {executableDirectoryPath}");
        if (File.Exists(executableDirectoryPath))
        {
          foundPath = executableDirectoryPath;
        }
      }
    }
    return foundPath;
  }

  /// <summary>
  /// Finds a file as <see cref="LocateFile"/> does, or throws <see cref="FileNotFoundException"/>.
  /// <paramref name="property"/> is the part of the definition that named the file.
  /// </summary>
  public static string LocateRequiredFile(string path, string sourcePath, string property) =>
      LocateFile(path, sourcePath)
      ?? throw new FileNotFoundException($"{property} was not found: \"{path}\". Correct its path, or put the file beside {sourcePath}.");

  /// <summary>Reads every row of a CSV that has no header, without the spaces around each value. Rows may differ in length.</summary>
  public static List<string[]> ReadCsv(string path)
  {
    using var reader = CsvReader.FromFile(path, new CsvReaderOptions { HasHeader = false, SkipEmptyLines = false }); // a skipped line would move the rows below it
    var rows = new List<string[]>();
    while (reader.Read())
    {
      var row = new string[reader.FieldCount];
      for (var x = 0; x < row.Length; x++)
      {
        row[x] = reader[x].ToString().Trim();
      }
      rows.Add(row);
    }
    return rows;
  }
}
