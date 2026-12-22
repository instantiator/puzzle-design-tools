using System.Text.Json;
using System.Text.Json.Serialization;

namespace MazeGenerator.DTO;

/// <summary>A cell's position, counted from (0, 0) at the top left. Written in JSON as [x, y].</summary>
[JsonConverter(typeof(CoordinateConverter))]
public readonly record struct Coordinate(int X, int Y)
{
  /// <summary>Shown as [x, y], to match the JSON.</summary>
  public override string ToString() => $"[{X}, {Y}]";
}

/// <summary>Reads and writes a <see cref="Coordinate"/> as [x, y].</summary>
public class CoordinateConverter : JsonConverter<Coordinate>
{
  /// <inheritdoc/>
  public override Coordinate Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
      JsonSerializer.Deserialize<int[]>(ref reader, options) is [var x, var y]
          ? new Coordinate(x, y)
          : throw new JsonException("A coordinate must be written as [x, y].");

  /// <inheritdoc/>
  public override void Write(Utf8JsonWriter writer, Coordinate value, JsonSerializerOptions options) =>
      JsonSerializer.Serialize<int[]>(writer, [value.X, value.Y], options);
}
