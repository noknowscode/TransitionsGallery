using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>14. Shimmer text — a highlight band sweeps across muted text on a 2000ms linear loop (masked gradient).</summary>
public sealed class Demo14Shimmer : SkiaLoopElement, ITransitionDemo
{
    private const string Text = "Loading assets…";

    private readonly SKFont _font = SkPalette.Font(22, bold: true);
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly float _tw;

    public Demo14Shimmer() : base(periodMs: 2000)
        => _tw = _font.MeasureText(Text);

    public void Play() => Restart();

    protected override void RenderOverride(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float x = (w - _tw) / 2f;
        float y = h / 2f + _font.Size * 0.35f;

        float band = 130f;
        float sweep = Phase * (_tw + band * 2) - band;   // travel across the word
        using var shader = SKShader.CreateLinearGradient(
            new SKPoint(x + sweep, 0),
            new SKPoint(x + sweep + band, 0),
            new[] { SkPalette.InkFaint, SkPalette.Ink, SkPalette.InkFaint },
            new[] { 0f, 0.5f, 1f },
            SKShaderTileMode.Clamp);

        _paint.Shader = shader;
        canvas.DrawText(Text, x, y, SKTextAlign.Left, _font, _paint);
        _paint.Shader = null;
    }
}
