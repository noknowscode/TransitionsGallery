using System.Collections.Generic;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>11. Texts reveal — lines rise 12px, unblur, fade in with a 40ms per-line stagger. verySlow 500ms.</summary>
public sealed class Demo11TextsReveal : SkiaDemoElement, ITransitionDemo
{
    private static readonly (string Text, float Size, bool Bold)[] Lines =
    {
        ("Ship with confidence.", 21f, true),
        ("Every frame, native.", 15f, false),
    };

    // Fonts and widths are static per line — build/measure once, not every frame.
    private static readonly SKFont[] Fonts =
        { SkPalette.Font(Lines[0].Size, Lines[0].Bold), SkPalette.Font(Lines[1].Size, Lines[1].Bold) };
    private static readonly float[] Widths =
        { Fonts[0].MeasureText(Lines[0].Text), Fonts[1].MeasureText(Lines[1].Text) };

    private readonly float[] _offY = { 12, 12 };
    private readonly float[] _blur = { 5, 5 };
    private readonly float[] _alpha = { 0, 0 };
    private readonly SKPaint _paint = new() { IsAntialias = true };

    public Demo11TextsReveal() : base(playOnLoaded: true)
    {
    }

    public void Play()
    {
        var tracks = new List<Track>();
        for (int i = 0; i < Lines.Length; i++)
        {
            int idx = i;
            double delay = 40 * i;
            tracks.Add(new Track { From = 12, To = 0, DelayMs = delay, DurationMs = 500, Apply = v => _offY[idx] = (float)v });
            tracks.Add(new Track { From = 5, To = 0, DelayMs = delay, DurationMs = 500, Apply = v => _blur[idx] = (float)v });
            tracks.Add(new Track { From = 0, To = 1, DelayMs = delay, DurationMs = 500, Apply = v => _alpha[idx] = (float)v });
        }
        Anim.Start(tracks);
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float y = h / 2f - 14;

        for (int i = 0; i < Lines.Length; i++)
        {
            // one solid-colour draw per line — mask blur + colour alpha, no layer
            _paint.Color = (i == 0 ? SkPalette.Ink : SkPalette.InkSoft).WithAlpha((byte)(_alpha[i] * 255));
            _paint.MaskFilter = SkFx.MaskBlur(_blur[i]);
            canvas.DrawText(Lines[i].Text, (w - Widths[i]) / 2f, y + _offY[i], SKTextAlign.Left, Fonts[i], _paint);
            y += Lines[i].Size + 16;
        }
        _paint.MaskFilter = null;
    }
}
