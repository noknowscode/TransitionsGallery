using Microsoft.UI.Xaml.Controls;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo07CardResize : UserControl, ITransitionDemo
{
    private bool _big;

    public Demo07CardResize() => InitializeComponent();

    public void Play()
    {
        _big = !_big;
        if (_big) GrowSb.Begin(); else ShrinkSb.Begin();
    }
}
