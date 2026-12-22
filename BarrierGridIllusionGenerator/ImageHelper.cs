using SkiaSharp;

namespace BarrierGridIllusionGenerator;

public class ImageHelper
{
    public static void CreateBitmapFromText(string text)
    {
        // Create bitmap and draw on it
        using (SKPaint textPaint = new SKPaint { TextSize = 48 })
        {
            SKRect bounds = new SKRect();
            textPaint.MeasureText(text, ref bounds);

            var bitmap = new SKBitmap((int)bounds.Right,
                                        (int)bounds.Height);

            using (SKCanvas bitmapCanvas = new SKCanvas(bitmap))
            {
                bitmapCanvas.Clear();
                bitmapCanvas.DrawText(text, 0, -bounds.Top, textPaint);
                bitmapCanvas.Save();
            }


        }

        // SKCanvasView canvasView = new SKCanvasView();
        // canvasView.PaintSurface += OnCanvasViewPaintSurface;
        // Content = canvasView;
    }
}