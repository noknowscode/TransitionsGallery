using System;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>
/// 32. Pro — delete with smoky dissolve (reconstructed) — the image shreds into tiles that drift,
/// rotate and blur into smoke, then reforms. Each tile is one solid rect, so all 35 blur through
/// cheap mask filters — the per-tile SaveLayer stack this used to need is gone.
/// </summary>
public sealed class Demo32SmokyDissolve : SkiaDemoElement, ITransitionDemo
{
    private const int Cols = 7, Rows = 5;
    private const float ImgW = 168, ImgH = 120;

    private readonly Animator _in;
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly float[] _dx = new float[Cols * Rows];
    private readonly float[] _dy = new float[Cols * Rows];
    private readonly float[] _rot = new float[Cols * Rows];
    private readonly float[] _delay = new float[Cols * Rows];
    private float _p;   // 0 = whole image, 1 = fully dissolved

    public Demo32SmokyDissolve()
    {
        var rng = new Random(7);
        for (int i = 0; i < Cols * Rows; i++)
        {
            double ang = (-90 + (rng.NextDouble() * 2 - 1) * 70) * Math.PI / 180; // upward bias
            float mag = (float)(40 + rng.NextDouble() * 70);
            _dx[i] = (float)(Math.Cos(ang) * mag);
            _dy[i] = (float)(Math.Sin(ang) * mag);
            _rot[i] = (float)((rng.NextDouble() * 2 - 1) * 50);
            _delay[i] = (float)(rng.NextDouble() * 220);
        }
        _in = CreateAnimator();
        Anim.Completed += () =>
            _in.Start(new[] { new Track { From = 1, To = 0, DelayMs = 350, DurationMs = 600, Apply = v => _p = (float)v } });
    }

    public void Play() =>
        Anim.Start(new[] { new Track { From = 0, To = 1, DurationMs = 900, Apply = v => _p = (float)v } });

    private static SKColor TileColor(int c, int r)
    {
        float f = (c / (float)(Cols - 1) + r / (float)(Rows - 1)) / 2f;
        // charcoal -> warm light-grey diagonal (monochrome, algebrica palette)
        byte lerp(byte a, byte b) => (byte)(a + (b - a) * f);
        return new SKColor(lerp(0x31, 0xD7), lerp(0x2F, 0xCD), lerp(0x2F, 0xCB));
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float ox = (w - ImgW) / 2f, oy = (h - ImgH) / 2f;
        float cw = ImgW / Cols, ch = ImgH / Rows;

        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                int i = r * Cols + c;
                // per-tile local progress with stagger
                float lp = Math.Clamp((_p * (900 + 220) - _delay[i]) / 900f, 0, 1);
                byte alpha = (byte)((1 - lp) * 255);
                if (alpha <= 2) continue;

                canvas.Save();
                canvas.Translate(ox + c * cw + cw / 2f + _dx[i] * lp, oy + r * ch + ch / 2f + _dy[i] * lp);
                canvas.RotateDegrees(_rot[i] * lp);
                _fill.Color = TileColor(c, r).WithAlpha(alpha);
                _fill.MaskFilter = SkFx.MaskBlur(lp * 5f);
                float g = 0.5f; // tiny gap so tiles read as tiles once separated
                canvas.DrawRect(new SKRect(-cw / 2f + g, -ch / 2f + g, cw / 2f - g, ch / 2f - g), _fill);
                canvas.Restore();
            }
        _fill.MaskFilter = null;
    }
}
