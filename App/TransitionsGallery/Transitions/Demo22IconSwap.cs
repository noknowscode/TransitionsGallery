using System.Collections.Generic;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>22. Icon swap — the outgoing icon scales down to 0.25 and blurs out while the incoming one scales up and unblurs. 350ms, ease-in-out.</summary>
public sealed class Demo22IconSwap : SkiaDemoElement, ITransitionDemo
{
    /// <summary>One icon's animated state (scale / blur / alpha).</summary>
    private sealed class IconState
    {
        public float Scale, Blur, Alpha;
    }

    // Play-triangle geometry is constant (drawn in local coords under translate/scale) — build once, not per frame.
    private static readonly SKPath PlayTri = BuildTri();

    private static SKPath BuildTri()
    {
        var p = new SKPath();
        p.MoveTo(-14, -18);
        p.LineTo(18, 0);
        p.LineTo(-14, 18);
        p.Close();
        return p;
    }

    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly IconState _play = new() { Scale = 1, Alpha = 1 };
    private readonly IconState _pause = new() { Scale = 0.25f, Blur = 2 };
    private bool _showPause;

    public void Play()
    {
        _showPause = !_showPause;
        var outgoing = _showPause ? _play : _pause;
        var incoming = _showPause ? _pause : _play;

        Anim.Start(new[]
        {
            new Track { From = 1, To = 0.25, DurationMs = 350, Ease = CubicBezier.InOut, Apply = v => outgoing.Scale = (float)v },
            new Track { From = 0, To = 2,    DurationMs = 350, Ease = CubicBezier.InOut, Apply = v => outgoing.Blur = (float)v },
            new Track { From = 1, To = 0,    DurationMs = 350, Ease = CubicBezier.InOut, Apply = v => outgoing.Alpha = (float)v },
            new Track { From = 0.25, To = 1, DurationMs = 350, Ease = CubicBezier.InOut, Apply = v => incoming.Scale = (float)v },
            new Track { From = 2, To = 0,    DurationMs = 350, Ease = CubicBezier.InOut, Apply = v => incoming.Blur = (float)v },
            new Track { From = 0, To = 1,    DurationMs = 350, Ease = CubicBezier.InOut, Apply = v => incoming.Alpha = (float)v },
        });
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float cx = (float)area.Width / 2f, cy = (float)area.Height / 2f;

        DrawIcon(canvas, cx, cy, _play, isPlay: true);
        DrawIcon(canvas, cx, cy, _pause, isPlay: false);
    }

    private void DrawIcon(SKCanvas canvas, float cx, float cy, IconState icon, bool isPlay)
    {
        if (icon.Alpha <= 0.01f) return;
        canvas.Save();
        canvas.Translate(cx, cy);
        canvas.Scale(icon.Scale);

        // solid-ink glyphs (disjoint shapes) — colour alpha + mask blur, no layer
        _fill.Color = SkPalette.Ink.WithAlpha((byte)(icon.Alpha * 255));
        _fill.MaskFilter = SkFx.MaskBlur(icon.Blur);
        if (isPlay)
        {
            canvas.DrawPath(PlayTri, _fill);
        }
        else
        {
            canvas.DrawRoundRect(new SKRect(-15, -18, -4, 18), 3, 3, _fill);
            canvas.DrawRoundRect(new SKRect(4, -18, 15, 18), 3, 3, _fill);
        }
        _fill.MaskFilter = null;

        canvas.Restore();
    }
}
