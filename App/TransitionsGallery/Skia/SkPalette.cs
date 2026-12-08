using SkiaSharp;

namespace TransitionsGallery.Skia;

/// <summary>Shared Skia colours + fonts matching MotionTokens, so every Skia demo reads the same.</summary>
public static class SkPalette
{
    public static readonly SKColor Paper = new(0xF4, 0xEF, 0xEE);      // algebrica warm paper
    public static readonly SKColor Card = new(0xFF, 0xFF, 0xFF);
    public static readonly SKColor Ink = new(0x31, 0x2F, 0x2F);        // warm charcoal
    public static readonly SKColor InkSoft = new(0x70, 0x6E, 0x6E);    // ink-60
    public static readonly SKColor InkFaint = new(0x8F, 0x89, 0x87);   // ink-38 (darkened for line-work on grey)
    public static readonly SKColor Hairline = new(0xBD, 0xB3, 0xB1);   // rule (darkened for line-work on grey)
    public static readonly SKColor RuleSoft = new(0xE9, 0xE3, 0xE2);   // rule-soft (grid)
    public static readonly SKColor Accent = new(0x31, 0x2F, 0x2F);     // charcoal = the emphasis colour

    // Typefaces resolved once — FromFamilyName does a fontconfig lookup per call.
    private static readonly SKTypeface RegularFace = SKTypeface.Default;
    private static readonly SKTypeface BoldFace = SKTypeface.FromFamilyName(null, SKFontStyle.Bold);

    public static SKFont Font(float size, bool bold = false) =>
        new(bold ? BoldFace : RegularFace, size);
}
