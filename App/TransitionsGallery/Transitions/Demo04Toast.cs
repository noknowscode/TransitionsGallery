using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>
/// 4. Toast — rises 16px and lands with a soft back-out settle (overshoots ~1px past its resting
/// spot), scales 0.97→1, unblurs 2→0, fades in. 350ms.
/// </summary>
public sealed class Demo04Toast : SurfaceSpecimenElement, ITransitionDemo
{
    private static readonly CubicBezier SettleOut = CubicBezier.BackOut(1.35);

    public Demo04Toast() : base(playOnLoaded: true)
    {
        Alpha = 0f; OffsetY = 16f; ScaleFactor = 0.97f; BlurSigma = 2f;
    }

    public void Play() => Anim.Start(new[]
    {
        new Track { From = 16,   To = 0, DurationMs = 350, Ease = SettleOut, Apply = v => OffsetY = (float)v },
        new Track { From = 0.97, To = 1, DurationMs = 350, Apply = v => ScaleFactor = (float)v },
        new Track { From = 2,    To = 0, DurationMs = 350, Apply = v => BlurSigma = (float)v },
        new Track { From = 0,    To = 1, DurationMs = 350, Apply = v => Alpha = (float)v },
    });
}
