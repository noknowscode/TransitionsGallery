using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>
/// 27. Avatar group hover — hovering lifts an avatar (−4px, scale 1.05); neighbours lift less by a
/// 0.45^distance falloff. Enter uses smoothOut; leave uses a bouncy overshoot return. Replay lifts
/// the middle avatar, holds a beat, then shows off the bouncy return.
/// </summary>
public sealed class Demo27Avatars : SkiaDemoElement, ITransitionDemo
{
    private const int N = 5;
    private static readonly CubicBezier BounceStrong = CubicBezier.BackOut(3.85);
    // Warm monochrome ramp — distinct avatars without leaving the algebrica palette.
    private static readonly SKColor[] Colors =
    {
        new(0x31, 0x2F, 0x2F), new(0x5A, 0x56, 0x55), new(0x83, 0x7E, 0x7C),
        new(0xA8, 0xA2, 0xA1), new(0xC9, 0xC0, 0xBE),
    };

    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _ring = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = SkPalette.Paper };
    private readonly DispatcherTimer _replayRelease = new() { Interval = TimeSpan.FromMilliseconds(650) };
    private readonly float[] _lift = new float[N];
    private readonly float[] _scale = new float[N];
    private int _hover = -1;

    public Demo27Avatars()
    {
        for (int i = 0; i < N; i++) _scale[i] = 1f;
        PointerMoved += OnMove;
        PointerExited += (_, _) => SetHover(-1, bouncy: true);
        _replayRelease.Tick += (_, _) => { _replayRelease.Stop(); SetHover(-1, bouncy: true); };
    }

    private void OnMove(object sender, PointerRoutedEventArgs e)
    {
        var p = e.GetCurrentPoint(this).Position;
        int idx = IndexAt((float)p.X, (float)ActualWidth);
        if (idx != _hover) SetHover(idx, bouncy: false);
    }

    // Replay: lift the middle avatar, then release into the bouncy return.
    public void Play()
    {
        SetHover(2, bouncy: false);
        _replayRelease.Stop();
        _replayRelease.Start();
    }

    private int IndexAt(float x, float w)
    {
        float spacing = 40, r = 24;
        float startX = w / 2f - (N - 1) * spacing / 2f;
        for (int i = N - 1; i >= 0; i--)   // topmost (last drawn) wins
            if (Math.Abs(x - (startX + i * spacing)) <= r) return i;
        return -1;
    }

    private void SetHover(int idx, bool bouncy)
    {
        _hover = idx;
        var ease = bouncy ? BounceStrong : CubicBezier.SmoothOut;
        var tracks = new List<Track>();
        for (int i = 0; i < N; i++)
        {
            int k = i;
            float targetLift = idx < 0 ? 0 : -4f * MathF.Pow(0.45f, Math.Abs(i - idx));
            float targetScale = i == idx ? 1.05f : 1f;
            tracks.Add(new Track { From = _lift[i], To = targetLift, DurationMs = 320, Ease = ease, Apply = v => _lift[k] = (float)v });
            tracks.Add(new Track { From = _scale[i], To = targetScale, DurationMs = 320, Ease = ease, Apply = v => _scale[k] = (float)v });
        }
        Anim.Start(tracks);
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float spacing = 40, r = 22, cy = h / 2f;
        float startX = w / 2f - (N - 1) * spacing / 2f;

        // draw non-hovered first, hovered last (on top)
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < N; i++)
            {
                bool top = i == _hover;
                if ((pass == 0) == top) continue;
                canvas.Save();
                canvas.Translate(startX + i * spacing, cy + _lift[i]);
                canvas.Scale(_scale[i]);
                _fill.Color = Colors[i];
                canvas.DrawCircle(0, 0, r, _ring);
                canvas.DrawCircle(0, 0, r, _fill);
                canvas.Restore();
            }
    }
}
