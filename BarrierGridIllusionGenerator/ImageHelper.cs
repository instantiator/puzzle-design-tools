using SkiaSharp;

namespace BarrierGridIllusionGenerator;

/// <summary>Creates the images that illusions are built from.</summary>
public class ImageHelper
{
  /// <summary>Draws text on a transparent bitmap that is just big enough for it. The caller disposes of the bitmap.</summary>
  public static SKBitmap CreateBitmapFromText(string text)
  {
    using (SKPaint textPaint = new SKPaint())
    using (SKFont font = new SKFont(SKTypeface.Default, 48) { Edging = SKFontEdging.Alias })
    {
      font.MeasureText(text, out SKRect bounds);

      var bitmap = new SKBitmap((int)bounds.Right,
                                  (int)bounds.Height);

      using (SKCanvas bitmapCanvas = new SKCanvas(bitmap))
      {
        bitmapCanvas.Clear();
        bitmapCanvas.DrawText(text, 0, -bounds.Top, SKTextAlign.Left, font, textPaint);
        bitmapCanvas.Save();
      }

      return bitmap;
    }

    // SKCanvasView canvasView = new SKCanvasView();
    // canvasView.PaintSurface += OnCanvasViewPaintSurface;
    // Content = canvasView;
  }
}