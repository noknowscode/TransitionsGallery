using System;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>
/// 33. Radial action menu (ported from github.com/mtmattei/radial-action-menu) — the FAB's plus rotates
/// to a cross while five items spring out along a quarter-arc with an elastic overshoot and a 50ms
/// per-item stagger; a pulse ring expands from the trigger on open. Replay toggles; close retracts on a
/// faster reverse-stagger without the wobble. Elastic easing is the WinUI ElasticEase (osc 1, spring 5/6).
/// </summary>
public sealed class Demo33RadialMenu : SkiaDemoElement, ITransitionDemo
{
    private const int N = 5;
    private const float Radius = 72f;   // arc radius (stage-scaled from the source's 90)
    private const float Fab = 22f;      // trigger radius
    private const float Item = 15f;     // item radius
    private const float Edge = 30f;

    private const double Stagger = 50;      // per-item, ms
    private const double ItemDur = 500;     // per-item open, ms
    private const double TotalOpen = Stagger * (N - 1) + ItemDur;   // 700ms timeline

    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };
    private readonly float[] _angles = new float[N];

    private float _p;       // master: 0 = closed, 1 = open
    private bool _open;

    // Triangle glyph is constant local geometry — build once, not per frame.
    private static readonly SKPath TriGlyph = BuildTri();

    private static SKPath BuildTri()
    {
        var p = new SKPath();
        p.MoveTo(0, -6); p.LineTo(6, 5); p.LineTo(-6, 5); p.Close();
        return p;
    }

    public Demo33RadialMenu() : base(playOnLoaded: true)   // fan out on load
    {
        // quarter arc 180°→270° (bottom-right corner), items spread evenly across it
        for (int i = 0; i < N; i++)
            _angles[i] = (float)((180 + 90.0 / (N - 1) * i) * Math.PI / 180);
    }

    public void Play() => Toggle();

    private void Toggle()
    {
        _open = !_open;
        // continue from the current value so a mid-flight toggle doesn't snap
        Anim.Start(new[]
        {
            new Track
            {
                From = _p,
                To = _open ? 1 : 0,
                DurationMs = _open ? TotalOpen : Stagger * (N - 1) + 300,
                Ease = CubicBezier.Linear,   // per-property easing is computed per frame below
                Apply = v => _p = (float)v,
            }
        });
    }

    // WinUI ElasticEase, EaseOut — oscillations o, springiness s. Overshoots then settles with one wobble.
    private static double ElasticOut(double t, double o, double s)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        double it = 1 - t;
        double expo = s == 0 ? it : (Math.Exp(s * it) - 1) / (Math.Exp(s) - 1);
        return 1 - expo * Math.Sin((Math.PI * 2 * o + Math.PI / 2) * it);
    }

    private static double QuadOut(double t) { t = Math.Clamp(t, 0, 1); return 1 - (1 - t) * (1 - t); }
    private static double QuadInOut(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float fx = w - Edge - Fab, fy = h - Edge - Fab;   // FAB centre, near bottom-right

        double elapsed = _p * TotalOpen;   // read the timeline in open-ms space

        // ---- items (behind the FAB) ----
        for (int i = 0; i < N; i++)
        {
            double lp = Math.Clamp((elapsed - i * Stagger) / ItemDur, 0, 1);
            if (lp <= 0.001) continue;

            float reach = _open ? (float)ElasticOut(lp, 1, 5) : (float)QuadOut(lp);
            float scl = _open ? (float)ElasticOut(lp, 1, 6) : (float)QuadOut(lp);
            float op = (float)QuadOut(lp / 0.3);                       // fade in over first ~150ms
            float rot = (float)(-180 * (1 - QuadOut(lp / 0.8)));       // -180°→0 over ~400ms
            byte a = (byte)(op * 255);

            float ix = fx + (float)Math.Cos(_angles[i]) * Radius * reach;
            float iy = fy + (float)Math.Sin(_angles[i]) * Radius * reach;

            canvas.Save();
            canvas.Translate(ix, iy);
            canvas.RotateDegrees(rot);
            canvas.Scale(scl);

            _fill.Color = SkPalette.Card.WithAlpha(a);
            canvas.DrawCircle(0, 0, Item, _fill);
            _stroke.StrokeWidth = 1.5f;
            _stroke.Color = SkPalette.Hairline.WithAlpha(a);
            canvas.DrawCircle(0, 0, Item, _stroke);
            DrawGlyph(canvas, i, SkPalette.Ink.WithAlpha(a));

            canvas.Restore();
        }

        // ---- pulse ring (open only, first 400ms) ----
        if (_open)
        {
            double pr = elapsed / 400.0;
            if (pr > 0 && pr < 1)
            {
                float rs = 1 + 1.5f * (float)QuadOut(pr);
                _stroke.StrokeWidth = 2f;
                _stroke.Color = SkPalette.Ink.WithAlpha((byte)(0.45 * (1 - pr) * 255));
                canvas.DrawCircle(fx, fy, Fab * rs, _stroke);
            }
        }

        // ---- FAB trigger ----
        canvas.Save();
        canvas.Translate(fx, fy);
        canvas.Scale(1 - 0.1f * _p);            // dips to 0.9 while open
        _fill.Color = SkPalette.Ink;
        canvas.DrawCircle(0, 0, Fab, _fill);

        // plus rotates 0°→135° (× / close), stroked in warm paper
        canvas.RotateDegrees(135f * (float)QuadInOut(_p));
        _stroke.StrokeWidth = 3f;
        _stroke.StrokeCap = SKStrokeCap.Round;
        _stroke.Color = SkPalette.Paper;
        canvas.DrawLine(-9, 0, 9, 0, _stroke);
        canvas.DrawLine(0, -9, 0, 9, _stroke);
        canvas.Restore();
    }

    /// <summary>Tiny monochrome item glyphs, centred at the origin (~±6px).</summary>
    private void DrawGlyph(SKCanvas canvas, int index, SKColor color)
    {
        _stroke.Color = color;
        _stroke.StrokeWidth = 2f;
        _stroke.StrokeCap = SKStrokeCap.Round;
        switch (index)
        {
            case 0:   // plus
                canvas.DrawLine(-6, 0, 6, 0, _stroke);
                canvas.DrawLine(0, -6, 0, 6, _stroke);
                break;
            case 1:   // square
                canvas.DrawRect(new SKRect(-5, -5, 5, 5), _stroke);
                break;
            case 2:   // circle
                canvas.DrawCircle(0, 0, 5.5f, _stroke);
                break;
            case 3:   // triangle
                canvas.DrawPath(TriGlyph, _stroke);
                break;
            default:  // list / three lines
                canvas.DrawLine(-6, -4, 6, -4, _stroke);
                canvas.DrawLine(-6, 0, 6, 0, _stroke);
                canvas.DrawLine(-6, 4, 6, 4, _stroke);
                break;
        }
    }
}
