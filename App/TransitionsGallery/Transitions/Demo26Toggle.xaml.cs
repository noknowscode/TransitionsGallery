using Microsoft.UI.Xaml.Controls;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo26Toggle : UserControl, ITransitionDemo
{
    private bool _on;

    public Demo26Toggle() => InitializeComponent();

    public void Play()
    {
        _on = !_on;
        if (_on) OnSb.Begin(); else OffSb.Begin();
    }
}
