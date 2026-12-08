using Microsoft.UI.Xaml.Input;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>28. Card stack hover (reconstructed) — a stack fans out on hover with a spring (offset + rotation overshoot), and springs back on leave.</summary>
public sealed class Demo28CardStack : SkiaDemoElement, ITransitionDemo
{
    private const int N = 4;
    private static readonly CubicBezier Spring = CubicBezier.BackOut(1.6);
    private static readonly float[] FanRot = { -20, -7, 7, 20 };
    private static readonly float[] FanDx = { -60, -20, 20, 60 };
    private static readonly SKColor[] Tint =
    {
        new(0xFF, 0xFF, 0xFF), new(0xFD, 0xF3, 0xEF), new(0xFF, 0xFF, 0xFF), new(0xFD, 0xF3, 0xEF),
    };

    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SkPalette.Hairline };
    private readonly SKPaint _bar = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private float _fan;
    private bool _open;

    public Demo28CardStack()
    {
        PointerEntered += (_, _) => SetFan(true);
        PointerExited += (_, _) => SetFan(false);
    }

    public void Play() => SetFan(!_open);

    private void SetFan(bool open)
    {
        _open = open;
        Anim.Start(new[]
        {
            new Track { From = _fan, To = open ? 1 : 0, DurationMs = 420, Ease = Spring, Apply = v => _fan = (float)v },
        });
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float cx = w / 2f, cy = h / 2f;
        float cardW = 78, cardH = 104;

        for (int i = 0; i < N; i++)
        {
            canvas.Save();
            canvas.Translate(cx + FanDx[i] * _fan, cy + cardH * 0.35f);   // pivot near bottom, like a hand of cards
            canvas.RotateDegrees(FanRot[i] * _fan);
            var rect = new SKRect(-cardW / 2f, -cardH, cardW / 2f, 0);
            _fill.Color = Tint[i];
            canvas.DrawRoundRect(rect, 10, 10, _fill);
            canvas.DrawRoundRect(rect, 10, 10, _stroke);
            _bar.Color = i % 2 == 0 ? SkPalette.Accent : SkPalette.InkFaint;
            canvas.DrawRoundRect(new SKRect(-cardW / 2f + 12, -cardH + 16, -cardW / 2f + 34, -cardH + 24), 4, 4, _bar);
            _bar.Color = SkPalette.Hairline;
            canvas.DrawRoundRect(new SKRect(-cardW / 2f + 12, -cardH + 34, cardW / 2f - 12, -cardH + 40), 3, 3, _bar);
            canvas.DrawRoundRect(new SKRect(-cardW / 2f + 12, -cardH + 48, cardW / 2f - 20, -cardH + 54), 3, 3, _bar);
            canvas.Restore();
        }
    }
}
