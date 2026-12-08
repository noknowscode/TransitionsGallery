using SkiaSharp;

namespace TransitionsGallery.Skia;

/// <summary>Progressive stroke reveal — the Skia analogue of animating SVG stroke-dashoffset → 0.</summary>
public static class StrokeDraw
{
    /// <summary>Draws the first <paramref name="progress"/> (0..1) fraction of <paramref name="path"/>.</summary>
    public static void DrawPartial(SKCanvas canvas, SKPath path, float progress, SKPaint paint)
    {
        if (progress <= 0) return;
        if (progress >= 1) { canvas.DrawPath(path, paint); return; }

        using var measure = new SKPathMeasure(path, false);
        using var dst = new SKPath();
        float len = measure.Length;
        if (measure.GetSegment(0, len * progress, dst, true))
            canvas.DrawPath(dst, paint);
    }
}
