using SkiaSharp;

namespace BarrierGridIllusionGenerator;

/// <summary>A pair of images of the same size, that show the illusion when the barrier slides across the composite.</summary>
public sealed record Illusion(SKBitmap Composite, SKBitmap Barrier, decimal PixelsPerMetre) : IDisposable
{
  /// <summary>Releases both images.</summary>
  public void Dispose()
  {
    Composite.Dispose();
    Barrier.Dispose();
  }
}
