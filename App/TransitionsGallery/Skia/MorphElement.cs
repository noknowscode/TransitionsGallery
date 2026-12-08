using System;
using SkiaSharp;
using Windows.Foundation;

namespace TransitionsGallery.Skia;

/// <summary>
/// 6. Dropdown menu morph — a 40×40 plus-button grows into a 183×172 menu: width/height/radius tween;
/// the plus icon slides out, blurs, scales and rotates 45°, while menu rows cascade in, sliding from
/// the right and unblurring, each row trailing the one above. Every one of those (size, corner radius,
/// blur) is trivially animatable in Skia and awkward in XAML. Everything here is single-colour, so all
/// blur is cheap mask blur — no offscreen layers at all.
/// </summary>
public abstract class MorphElement : SkiaDemoElement
{
    public float CardW = 183, CardH = 172, Radius = 20;
    public float PlusAlpha, PlusDX, PlusRot, PlusBlur, PlusScale = 1f;

    /// <summary>Master 0→1 for the menu rows; each row derives its own staggered progress.</summary>
    public float ContentProgress = 1f;

    private const int RowCount = 5;          // title + 4 lines
    private const float RowSlide = 40f;      // px each row travels in from the right
    private const float RowBlur = 2f;        // sigma at rest state 0

    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SkPalette.Hairline };

    // The plus is one path (union of two bars) so per-draw alpha can't double-darken the overlap.
    private static readonly SKPath PlusPath = BuildPlus();

    private static SKPath BuildPlus()
    {
        var p = new SKPath();
        p.AddRoundRect(new SKRoundRect(new SKRect(-8, -1.5f, 8, 1.5f), 1.5f));
        p.AddRoundRect(new SKRoundRect(new SKRect(-1.5f, -8, 1.5f, 8), 1.5f));
        return p;
    }

    protected MorphElement(bool playOnLoaded) : base(playOnLoaded)
    {
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        float w = (float)area.Width, h = (float)area.Height;
        SkDraw.Plate(canvas, w, h);

        // top-left anchor so the surface grows from the button corner; final menu ends centred.
        float ax = (w - 183) / 2f;
        float ay = (h - 172) / 2f;

        var rect = new SKRect(ax, ay, ax + CardW, ay + CardH);
        _fill.Color = SkPalette.Card;
        canvas.DrawRoundRect(rect, Radius, Radius, _fill);
        canvas.DrawRoundRect(rect, Radius, Radius, _stroke);

        // menu rows — staggered cascade off the single master progress
        if (ContentProgress > 0.001f)
        {
            float px = ax + 18, py = ay + 22;
            for (int i = 0; i < RowCount; i++)
            {
                // row i runs over [0.08i, 0.08i + 0.6] of the master — bottom rows trail in,
                // and on close (master reversing) they clear out first.
                float rowP = Math.Clamp((ContentProgress - 0.08f * i) / 0.6f, 0f, 1f);
                if (rowP > 0.001f)
                {
                    float dx = RowSlide * (1f - rowP);
                    _fill.Color = (i == 0 ? SkPalette.InkFaint : SkPalette.Hairline).WithAlpha((byte)(rowP * 255));
                    _fill.MaskFilter = SkFx.MaskBlur(RowBlur * (1f - rowP));
                    var row = i == 0
                        ? new SKRect(px + dx, py, px + dx + 120, py + 9)
                        : new SKRect(px + dx, py, px + dx + (110 - (i - 1) * 8), py + 8);
                    canvas.DrawRoundRect(row, 4, 4, _fill);
                    _fill.MaskFilter = null;
                }
                py += 24;
            }
        }

        // plus icon (fades / slides / blurs / scales / rotates out)
        if (PlusAlpha > 0.01f)
        {
            canvas.Save();
            canvas.Translate(ax + 20 + PlusDX, ay + 20);
            canvas.RotateDegrees(PlusRot);
            canvas.Scale(PlusScale);
            _fill.Color = SkPalette.Ink.WithAlpha((byte)(PlusAlpha * 255));
            _fill.MaskFilter = SkFx.MaskBlur(PlusBlur);
            canvas.DrawPath(PlusPath, _fill);
            _fill.MaskFilter = null;
            canvas.Restore();
        }
    }
}
