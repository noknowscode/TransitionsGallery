using System;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>
/// 15. Organic shimmer (reconstructed) — a wavy, phase-locked tonal wash, richer than the linear
/// sweep: the ink band waves diagonally as it orbits the word on a 4000ms loop.
/// </summary>
public sealed class Demo15OrganicShimmer : SkiaLoopElement, ITransitionDemo
{
    private const string Text = "Generating";

    private readonly SKFont _font = SkPalette.Font(26, bold: true);
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly float _tw;

    public Demo15OrganicShimmer() : base(periodMs: 4000)
        => _tw = _font.MeasureText(Text);

    public void Play() => Restart();

    protected override void RenderOverride(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float x = (w - _tw) / 2f;
        float y = h / 2f + _font.Size * 0.35f;

        float wave = (float)Math.Sin(Phase * Math.PI * 2) * 10f;   // diagonal waving band
        // Warm monochrome wash — the band waves diagonally through the ink scale (algebrica has no hue).
        using var shader = SKShader.CreateLinearGradient(
            new SKPoint(x, y - 20 + wave),
            new SKPoint(x + _tw, y + 10 - wave),
            new[] { SkPalette.InkFaint, SkPalette.Ink, SkPalette.InkFaint },
            new[] { 0f, 0.5f, 1f },
            SKShaderTileMode.Mirror);

        _paint.Shader = shader;
        canvas.DrawText(Text, x, y, SKTextAlign.Left, _font, _paint);
        _paint.Shader = null;
    }
}
