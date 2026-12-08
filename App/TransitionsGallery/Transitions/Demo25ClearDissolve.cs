using System.Collections.Generic;
using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>25. Input clear with dissolve — each word flies up 12px, blurs 3.5, fades out (staggered); new text flies in on the slow clock.</summary>
public sealed class Demo25ClearDissolve : SkiaDemoElement, ITransitionDemo
{
    private static readonly string[][] Sentences =
    {
        new[] { "Type", "your", "message" },
        new[] { "Draft", "saved", "to", "cloud" },
        new[] { "Ready", "when", "you", "are" },
    };

    private readonly Animator _in;
    private readonly SKFont _font = SkPalette.Font(20, bold: false);
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly float _space;
    private int _si;
    private string[] _words = System.Array.Empty<string>();
    private float[] _offY = System.Array.Empty<float>();
    private float[] _blur = System.Array.Empty<float>();
    private float[] _alpha = System.Array.Empty<float>();
    private float[] _widths = System.Array.Empty<float>();
    private float _total;

    public Demo25ClearDissolve()
    {
        _space = _font.MeasureText(" ") + 4;
        PrepareSentence(0);
        _in = CreateAnimator();
        Anim.Completed += StartIn;
    }

    /// <summary>Swap in sentence <paramref name="index"/>: reset per-word state, measure once.</summary>
    private void PrepareSentence(int index)
    {
        _si = index;
        _words = Sentences[index];
        int n = _words.Length;
        _offY = new float[n];
        _blur = new float[n];
        _alpha = new float[n];
        _widths = new float[n];
        _total = 0;
        for (int i = 0; i < n; i++)
        {
            _alpha[i] = 1f;
            _widths[i] = _font.MeasureText(_words[i]);
            _total += _widths[i] + (i < n - 1 ? _space : 0);
        }
    }

    public void Play()
    {
        var t = new List<Track>();
        for (int i = 0; i < _words.Length; i++)
        {
            int idx = i;
            double delay = 60 * i;
            t.Add(new Track { From = 0, To = -12, DelayMs = delay, DurationMs = 400, Apply = v => _offY[idx] = (float)v });
            t.Add(new Track { From = 0, To = 3.5, DelayMs = delay, DurationMs = 400, Apply = v => _blur[idx] = (float)v });
            t.Add(new Track { From = 1, To = 0, DelayMs = delay, DurationMs = 400, Apply = v => _alpha[idx] = (float)v });
        }
        Anim.Start(t);
    }

    private void StartIn()
    {
        PrepareSentence((_si + 1) % Sentences.Length);
        var t = new List<Track>();
        for (int i = 0; i < _words.Length; i++)
        {
            int idx = i;
            _offY[i] = 12; _blur[i] = 3.5f; _alpha[i] = 0;
            double delay = 150 + 40 * i;   // 150ms beat after the clear, then the per-word stagger
            t.Add(new Track { From = 12, To = 0, DelayMs = delay, DurationMs = 400, Apply = v => _offY[idx] = (float)v });
            t.Add(new Track { From = 3.5, To = 0, DelayMs = delay, DurationMs = 400, Apply = v => _blur[idx] = (float)v });
            t.Add(new Track { From = 0, To = 1, DelayMs = delay, DurationMs = 400, Apply = v => _alpha[idx] = (float)v });
        }
        _in.Start(t);
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float x = (w - _total) / 2f;
        float y = h / 2f + _font.Size * 0.35f;

        for (int i = 0; i < _words.Length; i++)
        {
            // one solid-colour word per draw — mask blur + colour alpha, no layer
            _paint.Color = SkPalette.Ink.WithAlpha((byte)(_alpha[i] * 255));
            _paint.MaskFilter = SkFx.MaskBlur(_blur[i]);
            canvas.DrawText(_words[i], x, y + _offY[i], SKTextAlign.Left, _font, _paint);
            x += _widths[i] + _space;
        }
        _paint.MaskFilter = null;
    }
}
