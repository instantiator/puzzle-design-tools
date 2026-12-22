namespace Dot2DotGenerator;

/// <summary>The colours "random" picks from. Black, white and transparent can also be named without being listed here.</summary>
public class DotPalette : List<DotColourDefinition>
{
  // Can always be used by name, but "random" and exclusions only pick them if the palette itself lists them.
  private static readonly DotColourDefinition[] BuiltInColours =
  [
      new() { Name = "black", Hex = "#000000" },
        new() { Name = "white", Hex = "#ffffff" },
        new() { Name = "transparent", Hex = "transparent" }
  ];

  /// <summary>
  /// Rules are combined, in any order: "red" allows a colour, "random" allows the whole palette, "!red" excludes one.
  /// If there are only exclusions, every other palette colour is allowed.
  /// "!random" generates a colour that need not be in the palette, and can only be used on its own.
  /// </summary>
  public DotColourDefinition ForRules(IEnumerable<string> rules)
  {
    if (!rules.Any())
    {
      throw new InvalidOperationException("Colour needs at least one entry in Rules.");
    }

    if (rules.Contains("!random", StringComparer.OrdinalIgnoreCase))
    {
      return rules.Count() == 1
          ? GenerateRandomColour()
          : throw new InvalidOperationException("The colour rule !random can't be combined with other rules.");
    }

    var excluded = rules.Where(r => r.StartsWith('!')).Select(r => FindColour(r[1..])).ToList();
    var included = rules.Where(r => !r.StartsWith('!')).ToList();
    var named = included.Where(r => !r.Equals("random", StringComparison.OrdinalIgnoreCase)).Select(FindColour).ToList();
    var allowed = named.Count == 0 || named.Count < included.Count ? this.Union(named) : named;

    var colours = allowed.Except(excluded).ToArray();
    if (colours.Length == 0)
    {
      throw new InvalidOperationException($"No colour satisfies all the rules: {string.Join(", ", rules)}");
    }
    return colours[Random.Shared.Next(colours.Length)];
  }

  private DotColourDefinition FindColour(string name) =>
      this.Concat(BuiltInColours).FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
          ?? throw new InvalidOperationException($"Colour is not in the palette: {name}");

  /// <summary>Generates any colour, named by its hex value.</summary>
  public static DotColourDefinition GenerateRandomColour()
  {
    var r = new Random();
    var hex = $"#{r.Next(0, 255):X2}{r.Next(0, 255):X2}{r.Next(0, 255):X2}";
    return new DotColourDefinition
    {
      Name = hex,
      Hex = hex
    };
  }
}

/// <summary>Pairs the name used in colour rules with the value that is drawn.</summary>
public class DotColourDefinition
{
  /// <summary>The name that colour rules refer to, ignoring case.</summary>
  public string Name { get; set; } = null!;
  /// <summary>The colour as #rrggbb, or "transparent".</summary>
  public string Hex { get; set; } = null!;
}