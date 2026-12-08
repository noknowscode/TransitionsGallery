using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo08Accordion : UserControl, ITransitionDemo
{
    private bool _expanded;

    public Demo08Accordion()
    {
        InitializeComponent();
        Loaded += (_, _) => { MeasureContent(); _expanded = true; ExpandSb.Begin(); };
    }

    private void MeasureContent()
    {
        // Separate measurement from the animation target: the inner panel is measured,
        // the outer host's Height is what animates.
        Inner.Measure(new Size(216, double.PositiveInfinity));
        ExpandKey.Value = Inner.DesiredSize.Height;
    }

    public void Play()
    {
        _expanded = !_expanded;
        if (_expanded) { MeasureContent(); ExpandSb.Begin(); }
        else CollapseSb.Begin();
    }

    private void OnContentSizeChanged(object sender, SizeChangedEventArgs e)
        => ContentClip.Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height);
}
