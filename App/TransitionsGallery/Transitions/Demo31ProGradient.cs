using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>31. Pro — gradient text (reconstructed) — monochrome washes orbit the letters as a sweep gradient rotates on a 5000ms loop.</summary>
public sealed class Demo31ProGradient : SkiaLoopElement, ITransitionDemo
{
    private const string Text = "Upgrade to Pro";

    // Warm monochrome sweep — charcoal-to-light washes orbit the word (algebrica has no hue).
    private static readonly SKColor[] SweepColors =
    {
        SkPalette.Ink, SkPalette.InkFaint, SkPalette.Hairline, SkPalette.InkFaint, SkPalette.Ink,
    };

    private readonly SKFont _font = SkPalette.Font(24, bold: true);
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly float _tw;

    public Demo31ProGradient() : base(periodMs: 5000)
        => _tw = _font.MeasureText(Text);

    public void Play() => Restart();

    protected override void RenderOverride(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float x = (w - _tw) / 2f, y = h / 2f + _font.Size * 0.35f;

        // sweep gradient orbits the word's centre
        var center = new SKPoint(w / 2f, y - _font.Size * 0.3f);
        using var shader = SKShader.CreateSweepGradient(center, SweepColors, null);
        using var rotated = shader.WithLocalMatrix(SKMatrix.CreateRotationDegrees(Phase * 360f, center.X, center.Y));

        _paint.Shader = rotated;
        canvas.DrawText(Text, x, y, SKTextAlign.Left, _font, _paint);
        _paint.Shader = null;
    }
}
