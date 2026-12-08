using SkiaSharp;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>30. Image open tilt (reconstructed) — an image zooms open (scale 0.96→1) with a 3D tilt/bend that settles flat, fading in. ~500ms.</summary>
public sealed class Demo30ImageOpen : SkiaDemoElement, ITransitionDemo
{
    private readonly SKPaint _layer = new() { IsAntialias = true };
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _white = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = SkPalette.Card };
    // Mountain-glyph geometry is constant (drawn in local coords under a translate) — build once, not per frame.
    private static readonly SKPath Mountain = BuildMountain();

    private static SKPath BuildMountain()
    {
        var p = new SKPath();
        p.MoveTo(-16, 11); p.LineTo(-4, -2); p.LineTo(6, 6); p.LineTo(16, -3); p.LineTo(16, 11); p.Close();
        return p;
    }

    private float _scale = 0.96f, _alpha, _rotX = 18, _rotY = -28;

    public Demo30ImageOpen() : base(playOnLoaded: true)
    {
    }

    public void Play()
    {
        _scale = 0.96f; _alpha = 0; _rotX = 18; _rotY = -28;
        Anim.Start(new[]
        {
            new Track { From = 0.96, To = 1, DurationMs = 500, Apply = v => _scale = (float)v },
            new Track { From = 0, To = 1, DurationMs = 500, Apply = v => _alpha = (float)v },
            new Track { From = 18, To = 0, DurationMs = 500, Apply = v => _rotX = (float)v },
            new Track { From = -28, To = 0, DurationMs = 500, Apply = v => _rotY = (float)v },
        });
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        SkDraw.Plate(canvas, (float)area.Width, (float)area.Height);
        float w = (float)area.Width, h = (float)area.Height;
        float cx = w / 2f, cy = h / 2f;
        float cw = 150, ch = 112;

        // white glyph over the gradient card — the group fades through one layer
        using (SkFx.Layer(canvas, _layer, _alpha))
        {
            canvas.Concat(Perspective.Tilt(cx, cy, _rotX, _rotY));
            canvas.Translate(cx, cy);
            canvas.Scale(_scale);
            canvas.Translate(-cx, -cy);

            var rect = new SKRect(cx - cw / 2f, cy - ch / 2f, cx + cw / 2f, cy + ch / 2f);
            using var grad = SKShader.CreateLinearGradient(
                new SKPoint(rect.Left, rect.Top), new SKPoint(rect.Right, rect.Bottom),
                new[] { SkPalette.Ink, SkPalette.InkSoft }, new[] { 0f, 1f }, SKShaderTileMode.Clamp);
            _fill.Shader = grad;
            canvas.DrawRoundRect(rect, 14, 14, _fill);
            _fill.Shader = null;

            // simple "image" glyph: frame + sun + mountain
            canvas.Save();
            canvas.Translate(cx, cy);
            canvas.DrawRoundRect(new SKRect(-20, -15, 20, 15), 4, 4, _white);
            _fill.Color = SkPalette.Card;
            canvas.DrawCircle(-9, -5, 3.5f, _fill);
            canvas.DrawPath(Mountain, _fill);
            canvas.Restore();
        }
    }
}
