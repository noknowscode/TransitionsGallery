using System;
using System.Collections.Generic;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>
/// 13. Spinning counter — each digit is a clipped vertical reel; on animate the strip translates up
/// (3 full spins + the target digit) with a left-to-right 90ms column cascade. 1400ms, expo-out.
/// </summary>
public sealed class Demo13Counter : SkiaDemoElement, ITransitionDemo
{
    private const string Value = "48,205";
    private const int Spins = 3;
    private const float CellH = 44f;

    private static readonly string[] DigitGlyphs = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

    private readonly SKFont _font = SkPalette.Font(34, bold: true);
    private readonly SKPaint _paint = new() { IsAntialias = true, Color = SkPalette.Ink };
    private readonly float[] _off;      // per-column strip offset
    private readonly float _digitW, _commaW, _total;

    public Demo13Counter() : base(playOnLoaded: true)
    {
        _digitW = _font.MeasureText("0") + 3;
        _commaW = _font.MeasureText(",") + 2;
        foreach (char c in Value) _total += char.IsDigit(c) ? _digitW : _commaW;

        _off = new float[Value.Length];
        for (int i = 0; i < Value.Length; i++)
            _off[i] = FinalOffset(Value[i]);   // rest showing the value
    }

    private static float FinalOffset(char c) =>
        char.IsDigit(c) ? -(CellH * (Spins * 10 + (c - '0'))) : 0;

    public void Play()
    {
        var tracks = new List<Track>();
        for (int i = 0; i < Value.Length; i++)
        {
            if (!char.IsDigit(Value[i])) continue;
            int idx = i;
            _off[i] = 0;
            tracks.Add(new Track
            {
                From = 0,
                To = FinalOffset(Value[i]),
                DelayMs = 90 * i,
                DurationMs = 1400,
                Ease = CubicBezier.ExpoOut,
                Apply = v => _off[idx] = (float)v,
            });
        }
        Anim.Start(tracks);
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float x = (w - _total) / 2f;
        float top = (h - CellH) / 2f;

        for (int i = 0; i < Value.Length; i++)
        {
            char c = Value[i];
            float colW = char.IsDigit(c) ? _digitW : _commaW;
            if (!char.IsDigit(c))
            {
                canvas.DrawText(",", x + colW / 2f, top + CellH / 2f + _font.Size * 0.35f, SKTextAlign.Center, _font, _paint);
                x += colW;
                continue;
            }

            canvas.Save();
            canvas.ClipRect(new SKRect(x, top, x + colW, top + CellH));
            float cx = x + colW / 2f;
            // only the 1–2 reel cells that intersect the window: cellTop = top + off + k·CellH
            // is visible while off + k·CellH ∈ (−CellH, CellH).
            int kMin = Math.Max(0, (int)MathF.Ceiling((-_off[i] - CellH) / CellH));
            int kMax = Math.Min(Spins * 10 + 9, (int)MathF.Floor((-_off[i] + CellH) / CellH));
            for (int k = kMin; k <= kMax; k++)
            {
                float by = top + _off[i] + k * CellH + CellH / 2f + _font.Size * 0.35f;
                canvas.DrawText(DigitGlyphs[k % 10], cx, by, SKTextAlign.Center, _font, _paint);
            }
            canvas.Restore();
            x += colW;
        }
    }
}
