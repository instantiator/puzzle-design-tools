using System.Buffers.Binary;
using SkiaSharp;

namespace BarrierGridIllusionGenerator;

/// <summary>Encodes images with the size to print them at, which SkiaSharp leaves out.</summary>
public static class ImageWriter
{
  private const int PNG_HEADER_LENGTH = 33; // the signature and IHDR chunk, which always come first
  private const int JPEG_DENSITY_OFFSET = 13; // within the JFIF header, which always comes first

  /// <summary>
  /// Encodes an image in the format that <paramref name="path"/> ends with. Clear areas become white in a JPEG.
  /// Throws <see cref="InvalidDataException"/> if it is not a PNG or JPEG.
  /// </summary>
  public static byte[] Encode(SKBitmap bitmap, string path, decimal pixelsPerMetre) =>
      Path.GetExtension(path).ToLowerInvariant() switch
      {
        ".png" => EncodePng(bitmap, pixelsPerMetre),
        ".jpg" or ".jpeg" => EncodeJpeg(bitmap, pixelsPerMetre),
        _ => throw new InvalidDataException($"The output format is not supported: {path}. Use .png, .jpg or .jpeg.")
      };

  private static byte[] EncodePng(SKBitmap bitmap, decimal pixelsPerMetre)
  {
    using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
    var density = (uint)Math.Round(pixelsPerMetre);

    // a pHYs chunk: the length of its content, its name, the content, then a checksum of the name and content
    var chunk = new byte[21];
    BinaryPrimitives.WriteInt32BigEndian(chunk, 9);
    "pHYs"u8.CopyTo(chunk.AsSpan(4));
    BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8), density);
    BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(12), density);
    chunk[16] = 1; // per metre
    BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(17), Crc32(chunk.AsSpan(4, 13)));

    var png = data.AsSpan();
    return [.. png[..PNG_HEADER_LENGTH], .. chunk, .. png[PNG_HEADER_LENGTH..]];
  }

  private static byte[] EncodeJpeg(SKBitmap bitmap, decimal pixelsPerMetre)
  {
    using var opaque = new SKBitmap(bitmap.Width, bitmap.Height);
    using (var canvas = new SKCanvas(opaque))
    {
      canvas.Clear(SKColors.White);
      canvas.DrawBitmap(bitmap, 0, 0, SKSamplingOptions.Default);
    }

    using var data = opaque.Encode(SKEncodedImageFormat.Jpeg, 100);
    var jpeg = data.ToArray();
    var density = (ushort)Math.Round(pixelsPerMetre * 0.0254m);
    jpeg[JPEG_DENSITY_OFFSET] = 1; // per inch
    BinaryPrimitives.WriteUInt16BigEndian(jpeg.AsSpan(JPEG_DENSITY_OFFSET + 1), density);
    BinaryPrimitives.WriteUInt16BigEndian(jpeg.AsSpan(JPEG_DENSITY_OFFSET + 3), density);
    return jpeg;
  }

  // The checksum that PNG uses. .NET only has it in a separate package.
  private static uint Crc32(ReadOnlySpan<byte> bytes)
  {
    var crc = uint.MaxValue;
    foreach (var b in bytes)
    {
      crc ^= b;
      for (var bit = 0; bit < 8; bit++)
      {
        crc = (crc & 1) == 0 ? crc >> 1 : (crc >> 1) ^ 0xEDB88320;
      }
    }
    return ~crc;
  }
}
