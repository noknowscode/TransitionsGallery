using System;
using System.Collections.Generic;
using SkiaSharp;

namespace TransitionsGallery.Skia;

/// <summary>
/// Cached blur filters and a layer scope, so no demo allocates native filter/paint objects per frame.
/// Two blur families, chosen by content:
///  - <see cref="MaskBlur"/> for single-colour geometry/text — blurs the coverage mask directly,
///    no offscreen layer, so per-glyph / per-tile blur stays cheap even at 35 tiles a frame.
///  - <see cref="ImageBlur"/> + <see cref="Layer"/> for multi-colour groups that must fade/blur as
///    one unit (a card with content on top) — those still need SaveLayer compositing.
/// Sigma is quantised to 0.1 steps so the caches stay bounded while the animation reads as smooth.
/// </summary>
public static class SkFx
{
    private static readonly Dictionary<int, SKMaskFilter> MaskCache = new();
    private static readonly Dictionary<int, SKImageFilter> ImageCache = new();

    private static int Key(float sigma) => (int)MathF.Round(sigma * 10f);

    /// <summary>Coverage-mask gaussian blur for solid-colour draws; null when sigma is negligible.</summary>
    public static SKMaskFilter? MaskBlur(float sigma)
    {
        int k = Key(sigma);
        if (k <= 0) return null;
        if (!MaskCache.TryGetValue(k, out var f))
            MaskCache[k] = f = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, k / 10f);
        return f;
    }

    /// <summary>Offscreen gaussian blur for SaveLayer groups; null when sigma is negligible.</summary>
    public static SKImageFilter? ImageBlur(float sigma)
    {
        int k = Key(sigma);
        if (k <= 0) return null;
        if (!ImageCache.TryGetValue(k, out var f))
            ImageCache[k] = f = SKImageFilter.CreateBlur(k / 10f, k / 10f);
        return f;
    }

    /// <summary>
    /// SaveLayer with group alpha + optional blur through a caller-owned pooled paint.
    /// Dispose (or `using`) restores the canvas.
    /// </summary>
    public static LayerScope Layer(SKCanvas canvas, SKPaint pooled, float alpha, float blurSigma = 0f)
    {
        pooled.Color = SKColors.Black.WithAlpha((byte)(Math.Clamp(alpha, 0f, 1f) * 255));
        pooled.ImageFilter = ImageBlur(blurSigma);
        canvas.SaveLayer(pooled);
        return new LayerScope(canvas);
    }

    public readonly ref struct LayerScope
    {
        private readonly SKCanvas _canvas;
        public LayerScope(SKCanvas canvas) => _canvas = canvas;
        public void Dispose() => _canvas.Restore();
    }
}
