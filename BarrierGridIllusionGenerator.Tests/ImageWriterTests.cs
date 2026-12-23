using System.Buffers.Binary;
using SkiaSharp;

namespace BarrierGridIllusionGenerator.Tests;

public class ImageWriterTests
{
  // Half black, half clear.
  private static SKBitmap CreateBitmap()
  {
    var bitmap = new SKBitmap(20, 10);
    bitmap.Erase(SKColors.Transparent);
    bitmap.Erase(SKColors.Black, new SKRectI(0, 0, 10, 10));
    return bitmap;
  }

  [Fact]
  public void Png_KeepsItsPixelsAndStoresItsSize()
  {
    using var bitmap = CreateBitmap();
    var png = ImageWriter.Encode(bitmap, "a.PNG", 24000);

    using var decoded = SKBitmap.Decode(png);
    Assert.Equal(bitmap.Pixels, decoded.Pixels);

    var chunk = png.AsSpan(33, 21);
    Assert.Equal("pHYs"u8, chunk[4..8]);
    Assert.Equal(24000u, BinaryPrimitives.ReadUInt32BigEndian(chunk[8..]));
    Assert.Equal(24000u, BinaryPrimitives.ReadUInt32BigEndian(chunk[12..]));
    Assert.Equal(1, chunk[16]);
    Assert.Equal(0x1611eacau, BinaryPrimitives.ReadUInt32BigEndian(chunk[17..]));
  }

  [Theory]
  [InlineData("a.jpg")]
  [InlineData("a.JPEG")]
  public void Jpeg_IsWhiteWhereClearAndStoresItsSize(string path)
  {
    using var bitmap = CreateBitmap();
    var jpeg = ImageWriter.Encode(bitmap, path, 24000);

    using var decoded = SKBitmap.Decode(jpeg);
    Assert.Equal(SKColors.Black, decoded.GetPixel(1, 5));
    Assert.Equal(SKColors.White, decoded.GetPixel(18, 5));

    Assert.Equal("JFIF"u8, jpeg.AsSpan(6, 4));
    Assert.Equal([1, 610 >> 8, 610 & 0xFF, 610 >> 8, 610 & 0xFF], jpeg[13..18]);
  }

  [Theory]
  [InlineData("a.webp")]
  [InlineData("a")]
  public void OtherFormats_AreAnError(string path)
  {
    using var bitmap = CreateBitmap();
    var error = Assert.Throws<InvalidDataException>(() => ImageWriter.Encode(bitmap, path, 24000));
    Assert.Contains($"{path}. Use .png", error.Message);
  }
}
