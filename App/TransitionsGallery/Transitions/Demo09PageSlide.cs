using TransitionsGallery.Motion;
using TransitionsGallery.Skia;

namespace TransitionsGallery.Transitions;

/// <summary>9. Page side-by-side — outgoing slides out + blurs, incoming settles in from ±8px + unblurs. 350ms.</summary>
public sealed class Demo09PageSlide : PageSlideElement, ITransitionDemo
{
    private bool _showA = true;
    private int _num = 1;
    private int _dir = 1;

    public void Play()
    {
        _num++;
        var outgoing = _showA ? LayerA : LayerB;
        var incoming = _showA ? LayerB : LayerA;
        incoming.Num = _num;
        float from = 8 * _dir;   // incoming starts offset in nav direction
        float to = -8 * _dir;    // outgoing leaves the opposite way
        _showA = !_showA;
        _dir = -_dir;

        Anim.Start(new[]
        {
            new Track { From = 0, To = to,   DurationMs = 350, Apply = v => outgoing.Dx = (float)v },
            new Track { From = 0, To = 3,    DurationMs = 350, Apply = v => outgoing.Blur = (float)v },
            new Track { From = 1, To = 0,    DurationMs = 350, Apply = v => outgoing.Alpha = (float)v },
            new Track { From = from, To = 0, DurationMs = 350, Apply = v => incoming.Dx = (float)v },
            new Track { From = 3, To = 0,    DurationMs = 350, Apply = v => incoming.Blur = (float)v },
            new Track { From = 0, To = 1,    DurationMs = 350, Apply = v => incoming.Alpha = (float)v },
        });
    }
}
