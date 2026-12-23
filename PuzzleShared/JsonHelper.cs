using System.Text.Json;
using System.Text.Json.Serialization;

namespace PuzzleShared;

/// <summary>Reads puzzle definitions from JSON.</summary>
public static class JsonHelper
{
  private static readonly JsonSerializerOptions OPTIONS = new()
  {
    PropertyNameCaseInsensitive = true,
    RespectNullableAnnotations = true, // so that null is only accepted where the puzzle can do without the value
    Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
  };

  /// <summary>Reads a definition, ignoring the case of property names. Enums are written as names. Throws <see cref="JsonException"/> if it is malformed.</summary>
  public static T Parse<T>(string json) where T : class =>
      JsonSerializer.Deserialize<T>(json, OPTIONS) ?? throw new JsonException("The definition is empty.");
}
