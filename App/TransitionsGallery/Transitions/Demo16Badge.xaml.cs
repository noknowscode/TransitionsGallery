using Microsoft.UI.Xaml.Controls;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo16Badge : UserControl, ITransitionDemo
{
    public Demo16Badge()
    {
        InitializeComponent();
        Loaded += (_, _) => PopSb.Begin();
    }

    public void Play() => PopSb.Begin();
}
