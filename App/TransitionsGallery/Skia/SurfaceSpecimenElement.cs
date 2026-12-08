using SkiaSharp;
using Windows.Foundation;

namespace TransitionsGallery.Skia;

/// <summary>
/// A Skia-drawn "surface" specimen (rounded card + placeholder content) whose transform, opacity
/// and Gaussian blur are all animatable. Blur is a genuine SKImageFilter — the native answer to the
/// brief's "biggest platform gap" (XAML has no animatable blur, and Win2D is absent on Uno Skia).
/// The card's content overlaps its background, so fade/blur must composite through one layer.
/// Used by Panel reveal and Toast.
/// </summary>
public abstract class SurfaceSpecimenElement : SkiaDemoElement
{
    // Animated state — written on the UI thread by the Animator, read in RenderOverride.
    public float OffsetX;
    public float OffsetY;
    public float ScaleFactor = 1f;
    public float Alpha = 1f;
    public float BlurSigma;

    private readonly SKPaint _layer = new() { IsAntialias = true };
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SkPalette.Hairline };

    protected SurfaceSpecimenElement(bool playOnLoaded) : base(playOnLoaded)
    {
    }

    protected override void Render(SKCanvas canvas, Size area)
    {
        float w = (float)area.Width;
        float h = (float)area.Height;
        SkDraw.Plate(canvas, w, h);

        float cardW = w * 0.66f;
        float cardH = h * 0.52f;
        float cx = w / 2f + OffsetX;
        float cy = h / 2f + OffsetY;

        using (SkFx.Layer(canvas, _layer, Alpha, BlurSigma))
        {
            canvas.Save();
            canvas.Translate(cx, cy);
            canvas.Scale(ScaleFactor);
            canvas.Translate(-cardW / 2f, -cardH / 2f);

            var rect = new SKRect(0, 0, cardW, cardH);
            _fill.Color = SkPalette.Card;
            canvas.DrawRoundRect(rect, 5, 5, _fill);
            canvas.DrawRoundRect(rect, 5, 5, _stroke);

            // placeholder content: title bar + two lines + an accent chip
            float padX = 18, y = 20, barH = 9;
            _fill.Color = SkPalette.InkFaint;
            canvas.DrawRoundRect(new SKRect(padX, y, padX + cardW * 0.52f, y + barH), 4, 4, _fill);
            _fill.Color = SkPalette.Hairline;
            y += barH + 12;
            canvas.DrawRoundRect(new SKRect(padX, y, padX + cardW * 0.7f, y + 7), 3, 3, _fill);
            y += 7 + 9;
            canvas.DrawRoundRect(new SKRect(padX, y, padX + cardW * 0.6f, y + 7), 3, 3, _fill);
            _fill.Color = SkPalette.Accent;
            canvas.DrawRoundRect(new SKRect(padX, cardH - 26, padX + 46, cardH - 26 + 16), 6, 6, _fill);

            canvas.Restore();
        }
    }
}
