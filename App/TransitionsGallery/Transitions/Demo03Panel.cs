using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>3. Panel reveal — rises 28px, unblurs 2→0, fades in. slow 400ms, smoothOut.</summary>
public sealed class Demo03Panel : SurfaceSpecimenElement, ITransitionDemo
{
    public Demo03Panel() : base(playOnLoaded: true)
    {
        Alpha = 0f; OffsetY = 28f; BlurSigma = 2f;
    }

    public void Play() => Anim.Start(new[]
    {
        new Track { From = 28, To = 0, DurationMs = 400, Apply = v => OffsetY = (float)v },
        new Track { From = 2,  To = 0, DurationMs = 400, Apply = v => BlurSigma = (float)v },
        new Track { From = 0,  To = 1, DurationMs = 400, Apply = v => Alpha = (float)v },
    });
}
