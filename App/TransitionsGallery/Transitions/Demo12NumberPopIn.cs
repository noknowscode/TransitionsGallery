using System.Collections.Generic;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>12. Number pop-in — digits fly up 8px, unblur 3.5, fade, scaling with a back-out overshoot. 70ms/digit stagger, 500ms.</summary>
public sealed class Demo12NumberPopIn : SkiaDemoElement, ITransitionDemo
{
    private static readonly CubicBezier PopBackOut = CubicBezier.BackOut(1.45);
    private const string Value = "$12,840";

    private readonly SKFont _font = SkPalette.Font(34, bold: true);
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly float[] _offY, _blur, _alpha, _scale;
    private readonly string[] _glyphs;  // per-char strings, so the render loop never allocates
    private readonly float[] _widths;   // per-glyph advance, measured once
    private readonly float _total;

    public Demo12NumberPopIn() : base(playOnLoaded: true)
    {
        int n = Value.Length;
        _offY = new float[n]; _blur = new float[n]; _alpha = new float[n]; _scale = new float[n];
        _glyphs = new string[n];
        _widths = new float[n];
        for (int i = 0; i < n; i++)
        {
            _glyphs[i] = Value[i].ToString();
            _widths[i] = _font.MeasureText(_glyphs[i]);
            _total += _widths[i];
        }
    }

    public void Play()
    {
        var tracks = new List<Track>();
        for (int i = 0; i < Value.Length; i++)
        {
            int idx = i;
            _offY[i] = 8; _blur[i] = 3.5f; _alpha[i] = 0; _scale[i] = 0.6f;
            double delay = 70 * i;
            tracks.Add(new Track { From = 8, To = 0, DelayMs = delay, DurationMs = 500, Ease = PopBackOut, Apply = v => _offY[idx] = (float)v });
            tracks.Add(new Track { From = 3.5, To = 0, DelayMs = delay, DurationMs = 500, Apply = v => _blur[idx] = (float)v });
            tracks.Add(new Track { From = 0, To = 1, DelayMs = delay, DurationMs = 400, Apply = v => _alpha[idx] = (float)v });
            tracks.Add(new Track { From = 0.6, To = 1, DelayMs = delay, DurationMs = 500, Ease = PopBackOut, Apply = v => _scale[idx] = (float)v });
        }
        Anim.Start(tracks);
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;

        float x = (w - _total) / 2f;
        float baseY = h / 2f + _font.Size * 0.35f;

        for (int i = 0; i < Value.Length; i++)
        {
            float gw = _widths[i];
            if (_alpha[i] > 0.004f)
            {
                canvas.Save();
                canvas.Translate(x + gw / 2f, baseY + _offY[i]);
                canvas.Scale(_scale[i]);
                // single solid glyph — colour alpha + mask blur replace the per-glyph layer
                _paint.Color = SkPalette.Ink.WithAlpha((byte)(_alpha[i] * 255));
                _paint.MaskFilter = SkFx.MaskBlur(_blur[i]);
                canvas.DrawText(_glyphs[i], 0, 0, SKTextAlign.Center, _font, _paint);
                canvas.Restore();
            }
            x += gw;
        }
        _paint.MaskFilter = null;
    }
}
