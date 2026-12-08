using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>10. Text states swap — old string drops 4px + blurs out, a 120ms beat, then the new one rises 4px + unblurs. 220ms/phase, ease-in-out.</summary>
public sealed class Demo10TextSwap : SkiaDemoElement, ITransitionDemo
{
    private static readonly string[] States = { "Saving…", "Saved", "Synced", "Up to date" };
    private static readonly SKColor[] Dots = { SkPalette.InkFaint, SkPalette.Accent, SkPalette.Accent, SkPalette.Accent };

    private readonly Animator _in;
    private readonly SKFont _font = SkPalette.Font(22, bold: true);
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly float[] _widths;   // per-state text width, measured once
    private int _i;
    private float _offsetY, _blur, _alpha = 1f;

    public Demo10TextSwap()
    {
        _widths = new float[States.Length];
        for (int i = 0; i < States.Length; i++) _widths[i] = _font.MeasureText(States[i]);

        _in = CreateAnimator();
        Anim.Completed += () =>
        {
            _i = (_i + 1) % States.Length;
            _in.Start(new[]
            {
                new Track { From = 4, To = 0, DelayMs = 120, DurationMs = 220, Ease = CubicBezier.InOut, Apply = v => _offsetY = (float)v },
                new Track { From = 2, To = 0, DelayMs = 120, DurationMs = 220, Ease = CubicBezier.InOut, Apply = v => _blur = (float)v },
                new Track { From = 0, To = 1, DelayMs = 120, DurationMs = 220, Ease = CubicBezier.InOut, Apply = v => _alpha = (float)v },
            });
        };
    }

    public void Play() => Anim.Start(new[]
    {
        new Track { From = 0, To = 4, DurationMs = 220, Ease = CubicBezier.InOut, Apply = v => _offsetY = (float)v },
        new Track { From = 0, To = 2, DurationMs = 220, Ease = CubicBezier.InOut, Apply = v => _blur = (float)v },
        new Track { From = 1, To = 0, DurationMs = 220, Ease = CubicBezier.InOut, Apply = v => _alpha = (float)v },
    });

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;

        // status dot + label, centred as a group — disjoint solid shapes, so per-draw
        // alpha + mask blur composite the same as a layer, minus the layer.
        string text = States[_i];
        float dot = 9;
        float gap = 12;
        float groupW = dot + gap + _widths[_i];
        float x = (w - groupW) / 2f;
        float cy = h / 2f + _offsetY;
        byte a = (byte)(_alpha * 255);

        _paint.MaskFilter = SkFx.MaskBlur(_blur);
        _paint.Color = Dots[_i].WithAlpha(a);
        canvas.DrawCircle(x + dot / 2f, cy, dot / 2f, _paint);
        _paint.Color = SkPalette.Ink.WithAlpha(a);
        canvas.DrawText(text, x + dot + gap, cy + _font.Size * 0.35f, SKTextAlign.Left, _font, _paint);
        _paint.MaskFilter = null;
    }
}
