using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>29. 3D tilt — the card tilts toward the cursor (±32°) with real perspective and a glare that tracks the pointer. Returns flat over ~1000ms.</summary>
public sealed class Demo29Tilt : SkiaDemoElement, ITransitionDemo
{
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _bar = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly DispatcherTimer _replayRelease = new() { Interval = TimeSpan.FromMilliseconds(500) };

    private float _rotX, _rotY, _glareX, _glareY, _glareA;

    public Demo29Tilt()
    {
        PointerMoved += OnMove;
        PointerExited += (_, _) => ReturnFlat();
        _replayRelease.Tick += (_, _) => { _replayRelease.Stop(); ReturnFlat(); };
    }

    private void OnMove(object sender, PointerRoutedEventArgs e)
    {
        Anim.Stop();
        var p = e.GetCurrentPoint(this).Position;
        float w = (float)ActualWidth, h = (float)ActualHeight;
        _rotY = (float)((p.X / w - 0.5) * 32);
        _rotX = (float)((0.5 - p.Y / h) * 32);
        _glareX = (float)p.X; _glareY = (float)p.Y; _glareA = 0.32f;
        Redraw();
    }

    private void ReturnFlat() => Anim.Start(new[]
    {
        new Track { From = _rotX, To = 0, DurationMs = 1000, Apply = v => _rotX = (float)v },
        new Track { From = _rotY, To = 0, DurationMs = 1000, Apply = v => _rotY = (float)v },
        new Track { From = _glareA, To = 0, DurationMs = 300, Apply = v => _glareA = (float)v },
    });

    // Replay: scripted tilt, hold half a beat, then settle.
    public void Play()
    {
        Anim.Stop();
        _rotY = 26; _rotX = -20;
        _glareX = (float)ActualWidth * 0.75f; _glareY = (float)ActualHeight * 0.25f; _glareA = 0.32f;
        Redraw();
        _replayRelease.Stop();
        _replayRelease.Start();
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float cx = w / 2f, cy = h / 2f;

        canvas.Save();
        canvas.Concat(Perspective.Tilt(cx, cy, _rotX, _rotY));

        float cw = 150, ch = 150;
        var rect = new SKRect(cx - cw / 2f, cy - ch / 2f, cx + cw / 2f, cy + ch / 2f);
        _fill.Color = SkPalette.Ink;
        canvas.DrawRoundRect(rect, 16, 16, _fill);

        _bar.Color = SkPalette.Accent;
        canvas.DrawRoundRect(new SKRect(cx - 23, cy - 40, cx + 23, cy + 6), 12, 12, _bar);
        _bar.Color = new SKColor(0xFF, 0xFF, 0xFF, 0x33);
        canvas.DrawRoundRect(new SKRect(cx - 45, cy + 20, cx + 45, cy + 28), 4, 4, _bar);
        _bar.Color = new SKColor(0xFF, 0xFF, 0xFF, 0x22);
        canvas.DrawRoundRect(new SKRect(cx - 32, cy + 36, cx + 32, cy + 44), 4, 4, _bar);
        canvas.Restore();

        // glare tracks the pointer in screen space
        if (_glareA > 0.01f)
        {
            using var shader = SKShader.CreateRadialGradient(
                new SKPoint(_glareX, _glareY), 70,
                new[] { new SKColor(0xFF, 0xFF, 0xFF, (byte)(_glareA * 255)), new SKColor(0xFF, 0xFF, 0xFF, 0) },
                new[] { 0f, 1f }, SKShaderTileMode.Clamp);
            using var gp = new SKPaint { IsAntialias = true, Shader = shader };
            var clip = new SKRect(cx - cw / 2f, cy - ch / 2f, cx + cw / 2f, cy + ch / 2f);
            canvas.Save();
            canvas.ClipRoundRect(new SKRoundRect(clip, 16, 16), antialias: true);
            canvas.DrawRect(clip, gp);
            canvas.Restore();
        }
    }
}
