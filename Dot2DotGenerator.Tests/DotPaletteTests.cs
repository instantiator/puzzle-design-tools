namespace Dot2DotGenerator.Tests;

public class DotPaletteTests
{
  private readonly DotPalette palette =
  [
    new() { Name = "red", Hex = "#ff0000" },
    new() { Name = "green", Hex = "#00ff00" },
    new() { Name = "blue", Hex = "#0000ff" }
  ];

  // Colours are picked at random, so sample enough to see every allowed one.
  private string[] PickedNames(params string[] rules) =>
    Enumerable.Range(0, 500).Select(_ => palette.ForRules(rules).Name).Distinct().Order().ToArray();

  [Fact]
  public void NamedColour_IgnoresCase() => Assert.Equal(["red"], PickedNames("RED"));

  [Fact]
  public void SeveralNames_AllowOnlyThose() => Assert.Equal(["blue", "red"], PickedNames("red", "blue"));

  [Fact]
  public void Random_AllowsWholePaletteButNotBuiltIns() => Assert.Equal(["blue", "green", "red"], PickedNames("random"));

  [Fact]
  public void OnlyExclusions_AllowTheRest() => Assert.Equal(["blue", "green"], PickedNames("!red"));

  [Fact]
  public void RandomWithNameAndExclusion_CombinesInAnyOrder() =>
    Assert.Equal(["black", "blue", "green"], PickedNames("!red", "black", "random"));

  [Theory]
  [InlineData("black", "#000000")]
  [InlineData("white", "#ffffff")]
  [InlineData("transparent", "transparent")]
  public void BuiltInColours_NeedNoPaletteEntry(string name, string hex) =>
    Assert.Equal(hex, new DotPalette().ForRules([name]).Hex);

  [Fact]
  public void PaletteColour_OverridesBuiltIn()
  {
    palette.Add(new() { Name = "black", Hex = "#111111" });
    Assert.Equal("#111111", palette.ForRules(["black"]).Hex);
  }

  [Fact]
  public void NotRandom_GeneratesAHexColour() => Assert.Matches("^#[0-9A-F]{6}$", palette.ForRules(["!random"]).Hex);

  [Theory]
  [InlineData()]
  [InlineData("mauve")]
  [InlineData("!mauve")]
  [InlineData("red", "!red")]
  [InlineData("!random", "red")]
  public void UnusableRules_Throw(params string[] rules) =>
    Assert.Throws<InvalidOperationException>(() => palette.ForRules(rules));
}
