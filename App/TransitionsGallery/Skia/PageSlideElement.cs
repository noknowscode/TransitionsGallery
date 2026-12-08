using SkiaSharp;
using Windows.Foundation;

namespace TransitionsGallery.Skia;

/// <summary>One page layer's animated state: alpha, x-offset, blur, and the page number it shows.</summary>
public sealed class PageLayer
{
    public float Alpha;
    public float Dx;
    public float Blur;
    public int Num;
}

/// <summary>
/// 9. Page side-by-side — two page layers cross-fade with a small ±8px settle and a 3→0 motion blur.
/// Each layer carries its own alpha / x-offset / blur so an outgoing page can blur out while the
/// incoming one unblurs in. A page is opaque overlapping content (bars over a card), so each layer
/// still composites through one SaveLayer; the paint and blur filters are pooled, not per-frame.
/// </summary>
public abstract class PageSlideElement : SkiaDemoElement
{
    public PageLayer LayerA { get; } = new() { Alpha = 1, Num = 1 };
    public PageLayer LayerB { get; } = new() { Num = 2 };

    private readonly SKPaint _layer = new() { IsAntialias = true };
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SkPalette.Hairline };
    private readonly SKFont _numFont = new(SKTypeface.Default, 34);

    protected override void Render(SKCanvas canvas, Size area)
    {
        float w = (float)area.Width, h = (float)area.Height;
        SkDraw.Plate(canvas, w, h);
        DrawPage(canvas, w, h, LayerA);
        DrawPage(canvas, w, h, LayerB);
    }

    private void DrawPage(SKCanvas canvas, float w, float h, PageLayer page)
    {
        if (page.Alpha <= 0.01f) return;
        using (SkFx.Layer(canvas, _layer, page.Alpha, page.Blur))
        {
            canvas.Save();
            canvas.Translate(page.Dx, 0);

            float m = 20;
            var rect = new SKRect(m, m, w - m, h - m);
            _fill.Color = SkPalette.Card;
            canvas.DrawRoundRect(rect, 12, 12, _fill);
            canvas.DrawRoundRect(rect, 12, 12, _stroke);

            // header accent strip
            _fill.Color = SkPalette.Accent;
            canvas.DrawRoundRect(new SKRect(m + 16, m + 16, m + 16 + 40, m + 16 + 8), 4, 4, _fill);
            // title + lines
            _fill.Color = SkPalette.InkFaint;
            canvas.DrawRoundRect(new SKRect(m + 16, m + 34, w - m - 30, m + 34 + 9), 4, 4, _fill);
            _fill.Color = SkPalette.Hairline;
            canvas.DrawRoundRect(new SKRect(m + 16, m + 54, w - m - 44, m + 54 + 7), 3, 3, _fill);
            canvas.DrawRoundRect(new SKRect(m + 16, m + 68, w - m - 60, m + 68 + 7), 3, 3, _fill);
            // big page number, bottom-right
            _fill.Color = SkPalette.Ink;
            canvas.DrawText(page.Num.ToString(), w - m - 34, h - m - 20, SKTextAlign.Left, _numFont, _fill);

            canvas.Restore();
        }
    }
}
