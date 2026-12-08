using System;
using System.Collections.Generic;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>
/// 20. Like button — heart fills (150ms), the button springs (1→0.82→1, strong back-out 1.96),
/// and 8 dots burst radially with per-particle randomized angle / magnitude / delay / size, so no two match.
/// </summary>
public sealed class Demo20Like : SkiaDemoElement, ITransitionDemo
{
    private const int N = 8;
    private static readonly CubicBezier PopBackOut = CubicBezier.BackOut(1.96);
    // Heart geometry is constant (drawn in local coords under translate/scale) — build once, not per frame.
    private static readonly SKPath HeartPath = BuildHeart();

    private static SKPath BuildHeart()
    {
        var p = new SKPath();
        p.MoveTo(0, 10);
        p.CubicTo(-18, -7, -11, -22, 0, -11);
        p.CubicTo(11, -22, 18, -7, 0, 10);
        return p;
    }

    private readonly Random _rng = new(1234);
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly SKPaint _heartStroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = SkPalette.InkFaint };

    private float _scale = 1, _fill;
    private readonly float[] _p = new float[N];
    private readonly float[] _ang = new float[N];
    private readonly float[] _mag = new float[N];
    private readonly float[] _size = new float[N];

    public void Play()
    {
        _fill = 0; _scale = 1;
        var tracks = new List<Track>
        {
            new() { From = 0, To = 1, DurationMs = 150, Apply = v => _fill = (float)v },
            new() { From = 1, To = 0.82, DurationMs = 120, Apply = v => _scale = (float)v },
            new() { From = 0.82, To = 1, DelayMs = 120, DurationMs = 230, Ease = PopBackOut, ChainAfterDelay = true, Apply = v => _scale = (float)v },
        };
        for (int i = 0; i < N; i++)
        {
            int idx = i;
            _ang[i] = (float)((360.0 / N * i + (_rng.NextDouble() * 2 - 1) * 16) * Math.PI / 180);
            _mag[i] = (float)(22 * (0.68 + _rng.NextDouble() * 0.5));
            _size[i] = (float)(0.35 + _rng.NextDouble() * 0.4);
            _p[i] = 0;
            tracks.Add(new Track
            {
                From = 0, To = 1,
                DelayMs = _rng.Next(0, 70),
                DurationMs = 600 * (0.78 + _rng.NextDouble() * 0.44),
                Apply = v => _p[idx] = (float)v,
            });
        }
        Anim.Start(tracks);
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float cx = (float)area.Width / 2f, cy = (float)area.Height / 2f;

        // particles
        for (int i = 0; i < N; i++)
        {
            float p = _p[i];
            if (p <= 0.001f || p >= 0.999f) continue;
            float a = p < 0.2f ? p / 0.2f : 1 - (p - 0.2f) / 0.8f;
            float d = _mag[i] * p;
            _paint.Color = SkPalette.Accent.WithAlpha((byte)(Math.Clamp(a, 0, 1) * 255));
            canvas.DrawCircle(cx + MathF.Cos(_ang[i]) * d, cy + MathF.Sin(_ang[i]) * d, 3.4f * _size[i] * 2f, _paint);
        }

        // heart
        canvas.Save();
        canvas.Translate(cx, cy);
        canvas.Scale(_scale);
        if (_fill > 0.01f)
        {
            _paint.Color = SkPalette.Accent.WithAlpha((byte)(_fill * 255));
            canvas.DrawPath(HeartPath, _paint);
        }
        canvas.DrawPath(HeartPath, _heartStroke);
        canvas.Restore();
    }
}
