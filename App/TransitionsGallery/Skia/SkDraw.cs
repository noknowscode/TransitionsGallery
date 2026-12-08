using SkiaSharp;

namespace TransitionsGallery.Skia;

/// <summary>Shared drafting primitives so every illustration reads as a clean figure on paper.</summary>
public static class SkDraw
{
    /// <summary>Clear the stage to the warm paper background — flat, like algebrica's figure cards (no grid).</summary>
    public static void Plate(SKCanvas canvas, float w, float h)
        => canvas.Clear(SkPalette.Paper);
}
