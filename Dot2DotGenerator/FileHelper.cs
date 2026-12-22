public static class FileHelper
{
  public static string? LocateFile(string? path, string sourcePath)
  {
    string? foundPath = null;
    if (!string.IsNullOrEmpty(path))
    {
      // check if a file exists at dotset.PointCsv, absolute path
      Console.WriteLine($"Checking if file exists at absolute path: {path}");
      if (File.Exists(path))
      {
        foundPath = path;
      }

      // check if a file exists at dotset.PointCsv, relative to the input file
      if (foundPath == null)
      {
        var inputDirectory = Path.GetDirectoryName(sourcePath);
        Console.WriteLine($"Path for input file: {inputDirectory}");
        if (!string.IsNullOrEmpty(inputDirectory))
        {
          var relativeCsvPath = Path.Combine(inputDirectory, path);
          Console.WriteLine($"Checking if file exists at path relative to input file: {relativeCsvPath}");
          if (File.Exists(relativeCsvPath))
          {
            foundPath = relativeCsvPath;
          }
        }
      }

      // check if a file exists at dotset.PointCsv, relative to the current working directory
      if (foundPath == null)
      {
        var workingDirectoryCsvPath = Path.Combine(Directory.GetCurrentDirectory(), path);
        Console.WriteLine($"Checking if file exists at path relative to working directory: {workingDirectoryCsvPath}");
        if (File.Exists(workingDirectoryCsvPath))
        {
          foundPath = workingDirectoryCsvPath;
        }
      }

      // check if a file exists at dotset.PointCsv, relative to the executable directory
      if (foundPath == null)
      {
        var executableDirectoryCsvPath = Path.Combine(AppContext.BaseDirectory, path);
        Console.WriteLine($"Checking if file exists at path relative to executable directory: {executableDirectoryCsvPath}");
        if (File.Exists(executableDirectoryCsvPath))
        {
          foundPath = executableDirectoryCsvPath;
        }
      }
    }
    return foundPath;
  }

}