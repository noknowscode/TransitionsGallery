using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>17. Success check — badge fades in, rotates 80→0, unblurs 10→0, bobs down 40→0 (back-out); the checkmark strokes on after 80ms. ~500ms.</summary>
public sealed class Demo17SuccessCheck : SkiaDemoElement, ITransitionDemo
{
    private static readonly CubicBezier BobBackOut = CubicBezier.BackOut(1.35);
    // Check geometry is constant (drawn in local coords under a translate) — build once, not per frame.
    private static readonly SKPath CheckPath = BuildCheck();

    private static SKPath BuildCheck()
    {
        var p = new SKPath();
        p.MoveTo(-13, 1);
        p.LineTo(-4, 11);
        p.LineTo(15, -10);
        return p;
    }

    private readonly SKPaint _layer = new() { IsAntialias = true };
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill, Color = SkPalette.Ink };
    private readonly SKPaint _check = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = SkPalette.Paper, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };

    private float _alpha, _rot = 80, _blur = 10, _offY = 40, _draw;

    public Demo17SuccessCheck() : base(playOnLoaded: true)
    {
    }

    public void Play()
    {
        _alpha = 0; _rot = 80; _blur = 10; _offY = 40; _draw = 0;
        Anim.Start(new[]
        {
            new Track { From = 0, To = 1, DurationMs = 500, Apply = v => _alpha = (float)v },
            new Track { From = 80, To = 0, DurationMs = 500, Apply = v => _rot = (float)v },
            new Track { From = 10, To = 0, DurationMs = 500, Apply = v => _blur = (float)v },
            new Track { From = 40, To = 0, DurationMs = 500, Ease = BobBackOut, Apply = v => _offY = (float)v },
            new Track { From = 0, To = 1, DelayMs = 80, DurationMs = 500, Apply = v => _draw = (float)v },
        });
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;

        // the paper-coloured check overlaps the ink circle, so the badge composites through one layer
        using (SkFx.Layer(canvas, _layer, _alpha, _blur))
        {
            canvas.Save();
            canvas.Translate(w / 2f, h / 2f + _offY);
            canvas.RotateDegrees(_rot);
            canvas.DrawCircle(0, 0, 32, _fill);
            StrokeDraw.DrawPartial(canvas, CheckPath, _draw, _check);
            canvas.Restore();
        }
    }
}
