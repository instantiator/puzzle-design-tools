using CsvHelper;
using ExCSS;
using Svg;

namespace Dot2DotGenerator;

/// <summary>Draws a dot to dot puzzle as an SVG, from its definition.</summary>
public class Generator
{
  /// <summary>Draws the whole puzzle. Relative CSV paths are looked up from <paramref name="inputPath"/>, the definition's own path.</summary>
  public static SvgDocument Generate(InputDefinition inputs, string inputPath)
  {
    var w = inputs.Columns * inputs.ColumnWidth;
    var gridHeight = inputs.Rows * inputs.RowHeight;
    var h = inputs.Label == null ? gridHeight : gridHeight + inputs.RowHeight;
    var svg = new SvgDocument()
    {
      // 1 grid unit = 1cm; without a unit, viewers treat these as pixels and preview a tiny image
      Width = new SvgUnit(SvgUnitType.Centimeter, w),
      Height = new SvgUnit(SvgUnitType.Centimeter, h),
      ViewBox = new SvgViewBox(0, 0, w, h),
    };

    var allPoints = new List<int[]>();
    foreach (var dotset in inputs.DotSets)
    {
      var dotSetPoints = GetDotSetPoints(dotset, inputPath);
      var dotGroup = GenerateDotSet(dotSetPoints, dotset, inputs.Palette, inputs.ColumnWidth, inputs.RowHeight);
      svg.Children.Add(dotGroup);
      allPoints.AddRange(dotSetPoints);

    }

    var remainderGroup = GenerateRemainder(inputs, allPoints);
    svg.Children.Add(remainderGroup);

    if (inputs.Outlines != null)
    {
      svg.Children.Add(new Outliner(allPoints).AsSvg(inputs.Outlines, inputs.Palette, inputs.ColumnWidth, inputs.RowHeight));
    }

    if (inputs.Label != null)
    {
      svg.Children.Add(GenerateLabel(inputs.Label, inputs.Palette, gridHeight, w, inputs.RowHeight));
    }

    return svg;
  }

  /// <summary>Draws the label as a full-width band with its top at <paramref name="y"/>, shrinking the text to fit.</summary>
  public static SvgGroup GenerateLabel(LabelData label, DotPalette palette, float y, float width, float height)
  {
    // ponytail: assumes an average character is 0.6 x font size wide; measure the text if labels fit badly
    var fontSize = Math.Min(height * 0.6f, width * 0.9f / (0.6f * Math.Max(1, label.Text.Length)));

    var group = new SvgGroup();
    group.Children.Add(new SvgRectangle()
    {
      X = 0,
      Y = y,
      Width = width,
      Height = height,
      Fill = label.BackgroundColour.AsPaint(palette)
    });
    group.Children.Add(new SvgText(label.Text)
    {
      X = [width / 2],
      Y = [y + height / 2 + fontSize * 0.35f], // y is the text's baseline, so drop it to centre the capitals
      FontSize = fontSize,
      FontFamily = "sans-serif",
      TextAnchor = SvgTextAnchor.Middle,
      Fill = label.ForegroundColour.AsPaint(palette)
    });
    return group;
  }

  /// <summary>Gets every [column, row] cell in a dot set: its listed points, then each cell of its CSV that holds a positive number.</summary>
  public static List<int[]> GetDotSetPoints(DotSet dotset, string inputPath)
  {
    var foundPoints = dotset.Points ?? new List<int[]>();

    // read the CSV file, if provided
    string? foundCsvPath = null;
    if (!string.IsNullOrEmpty(dotset.PointCsv))
    {
      foundCsvPath = FileHelper.LocateFile(dotset.PointCsv, inputPath);
      // throw if foundCsvPath is null or empty at this point: the path info wasn't sufficient to locate it
      if (foundCsvPath == null)
      {
        throw new FileNotFoundException($"Could not find CSV file with path: {dotset.PointCsv}");
      }
    }

    if (!string.IsNullOrEmpty(foundCsvPath))
    {
      using var reader = CsvReader.FromFile(foundCsvPath, new CsvReaderOptions { HasHeader = false });
      var ry = 0;
      while (reader.Read())
      {
        for (int rx = 0; rx < reader.FieldCount; rx++)
        {
          var field = reader[rx];
          if (!field.IsEmpty)
          {
            // check for a value > 0 and add to foundPoints using rx and ry as the coordinates
            if (int.TryParse(field.ToString(), out int value) && value > 0)
            {
              foundPoints.Add(new int[] { rx, ry });
            }
          }
        }
        ry++;
      }
    }

    return foundPoints;
  }

  /// <summary>Draws a dot in each of the given cells, styled by the dot set.</summary>
  public static SvgGroup GenerateDotSet(List<int[]> dotSetPoints, DotSet dotset, DotPalette palette, float columnWidth, float rowHeight)
  {
    var offsetX = columnWidth / 2;
    var offsetY = rowHeight / 2;
    var group = new SvgGroup();

    // generate the dots for the found points
    foreach (var point in dotSetPoints)
    {
      var jx = GetRandomSize(dotset.MinJitter, dotset.MaxJitter);
      var jy = GetRandomSize(dotset.MinJitter, dotset.MaxJitter);
      var x = offsetX + point[0] * columnWidth + jx;
      var y = offsetY + point[1] * rowHeight + jy;
      var dot = DotShape.WithRandomRotation(dotset.Shape.AsSvg(x, y, dotset.MinSize, dotset.MaxSize), x, y);
      dot.Fill = dotset.Colour.AsPaint(palette);
      group.Children.Add(dot);
    }
    return group;
  }

  /// <summary>Draws a dot in every cell that is not in <paramref name="allPoints"/>, or nothing if no remainder is defined.</summary>
  public static SvgGroup GenerateRemainder(InputDefinition inputs, List<int[]> allPoints)
  {
    var offsetX = inputs.ColumnWidth / 2;
    var offsetY = inputs.RowHeight / 2;
    var group = new SvgGroup();
    if (inputs.Remainder == null)
    {
      return group;
    }

    for (int cx = 0; cx < inputs.Columns; cx++)
    {
      for (int cy = 0; cy < inputs.Rows; cy++)
      {
        if (!allPoints.Any(p => p[0] == cx && p[1] == cy))
        {
          var jx = GetRandomSize(inputs.Remainder.MinJitter, inputs.Remainder.MaxJitter);
          var jy = GetRandomSize(inputs.Remainder.MinJitter, inputs.Remainder.MaxJitter);
          var x = offsetX + cx * inputs.ColumnWidth + jx;
          var y = offsetY + cy * inputs.RowHeight + jy;
          var dot = DotShape.WithRandomRotation(inputs.Remainder.Shape.AsSvg(x, y, inputs.Remainder.MinSize, inputs.Remainder.MaxSize), x, y);
          dot.Fill = inputs.Remainder.Colour.AsPaint(inputs.Palette);
          group.Children.Add(dot);
        }
      }
    }
    return group;
  }

  /// <summary>Picks a random value between <paramref name="min"/> and <paramref name="max"/>.</summary>
  public static float GetRandomSize(float min, float max)
  {
    var random = new Random();
    return (float)random.NextDouble() * (max - min) + min;
  }

}