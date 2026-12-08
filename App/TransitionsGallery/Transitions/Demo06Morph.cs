using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>
/// 6. Dropdown menu morph. Open size uses a gentle back-out; the plus fades/slides/rotates out; the
/// menu rows cascade in off one master progress (per-row stagger lives in <see cref="MorphElement"/>).
/// Replay closes (quick) then re-opens, ending in the menu state.
/// </summary>
public sealed class Demo06Morph : MorphElement, ITransitionDemo
{
    private static readonly CubicBezier SizeBackOut = CubicBezier.BackOut(1.25);
    private readonly Animator _close;

    public Demo06Morph() : base(playOnLoaded: false)
    {
        _close = CreateAnimator();
        // 200ms beat between close landing and the reopen, so the replay cycle breathes;
        // the first open waits 400ms for the card entrances to land.
        _close.Completed += () => OpenAfter(200);
        Loaded += (_, _) => OpenAfter(400);
    }

    private void OpenAfter(double beatMs)
    {
        var tracks = new[]
        {
            new Track { From = 40, To = 183, DurationMs = 350, Ease = SizeBackOut, Apply = v => CardW = (float)v },
            new Track { From = 40, To = 172, DurationMs = 350, Ease = SizeBackOut, Apply = v => CardH = (float)v },
            new Track { From = 40, To = 20,  DurationMs = 350, Apply = v => Radius = (float)v },
            // plus out
            new Track { From = 1, To = 0,    DurationMs = 200, Apply = v => PlusAlpha = (float)v },
            new Track { From = 0, To = -40,  DurationMs = 250, Apply = v => PlusDX = (float)v },
            new Track { From = 0, To = 45,   DurationMs = 250, Apply = v => PlusRot = (float)v },
            new Track { From = 0, To = 2,    DurationMs = 250, Apply = v => PlusBlur = (float)v },
            new Track { From = 1, To = 0.97, DurationMs = 250, Apply = v => PlusScale = (float)v },
            // rows cascade in once the plus is leaving; the element staggers each row off this master
            new Track { From = 0, To = 1, DelayMs = 120, DurationMs = 320, Apply = v => ContentProgress = (float)v },
        };
        foreach (var t in tracks) t.DelayMs += beatMs;
        Anim.Start(tracks);
    }

    public void Play() => _close.Start(new[]
    {
        new Track { From = 183, To = 40, DurationMs = 250, Apply = v => CardW = (float)v },
        new Track { From = 172, To = 40, DurationMs = 250, Apply = v => CardH = (float)v },
        new Track { From = 20,  To = 40, DurationMs = 250, Apply = v => Radius = (float)v },
        new Track { From = 1, To = 0, DurationMs = 180, Apply = v => ContentProgress = (float)v },
        new Track { From = 0, To = 1, DelayMs = 100, DurationMs = 150, Apply = v => PlusAlpha = (float)v },
        new Track { From = -40, To = 0, DurationMs = 250, Apply = v => PlusDX = (float)v },
        new Track { From = 45, To = 0,  DurationMs = 250, Apply = v => PlusRot = (float)v },
        new Track { From = 2, To = 0,   DurationMs = 250, Apply = v => PlusBlur = (float)v },
        new Track { From = 0.97, To = 1, DurationMs = 250, Apply = v => PlusScale = (float)v },
    });
}
