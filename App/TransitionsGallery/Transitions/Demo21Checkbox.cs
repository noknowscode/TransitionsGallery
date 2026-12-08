using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>
/// 21. Checkbox — the box dips to 0.94 as the fill lands (150ms), pops back with a back-out settle,
/// and the checkmark strokes on (350ms, smoothOut); uncheck reverses in 150ms without the pop.
/// </summary>
public sealed class Demo21Checkbox : SkiaDemoElement, ITransitionDemo
{
    private static readonly CubicBezier PopBackOut = CubicBezier.BackOut(1.8);
    // Check geometry is constant — build once in local coords and draw under a translate, not per frame.
    private static readonly SKPath CheckPath = BuildCheck();

    private static SKPath BuildCheck()
    {
        var p = new SKPath();
        p.MoveTo(-13, 1);
        p.LineTo(-4, 11);
        p.LineTo(15, -11);
        return p;
    }

    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _box = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = SkPalette.Hairline };
    private readonly SKPaint _check = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = SkPalette.Card, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };

    private float _fillP, _draw, _pop = 1f;
    private bool _checked;

    public void Play()
    {
        _checked = !_checked;
        Anim.Start(_checked
            ? new[]
            {
                new Track { From = 0, To = 1, DurationMs = 150, Apply = v => _fillP = (float)v },
                new Track { From = 0, To = 1, DurationMs = 350, Apply = v => _draw = (float)v },
                // tactile pop: dip, then settle past 1 and back (value overshoot, not a curve)
                new Track { From = 1, To = 0.94, DurationMs = 90, Apply = v => _pop = (float)v },
                new Track { From = 0.94, To = 1, DelayMs = 90, DurationMs = 280, Ease = PopBackOut, ChainAfterDelay = true, Apply = v => _pop = (float)v },
            }
            : new[]
            {
                new Track { From = 1, To = 0, DelayMs = 60, DurationMs = 150, Apply = v => _fillP = (float)v },
                new Track { From = 1, To = 0, DurationMs = 150, Apply = v => _draw = (float)v },
            });
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        const float s = 30;
        var rect = new SKRect(-s, -s, s, s);

        canvas.Save();
        canvas.Translate((float)area.Width / 2f, (float)area.Height / 2f);
        canvas.Scale(_pop);

        canvas.DrawRoundRect(rect, 8, 8, _box);
        if (_fillP > 0.01f)
        {
            _fill.Color = SkPalette.Accent.WithAlpha((byte)(_fillP * 255));
            canvas.DrawRoundRect(rect, 8, 8, _fill);
        }
        StrokeDraw.DrawPartial(canvas, CheckPath, _draw, _check);

        canvas.Restore();
    }
}
