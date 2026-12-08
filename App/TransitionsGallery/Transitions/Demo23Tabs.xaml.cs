using System;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml;
using Windows.Foundation;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo23Tabs : UserControl, ITransitionDemo
{
    private int _active;

    public Demo23Tabs()
    {
        InitializeComponent();
        Loaded += (_, _) => SetActive(0, animate: false);
    }

    private void OnTab(object sender, TappedRoutedEventArgs e)
    {
        var border = (Border)sender;
        SetActive(int.Parse((string)border.Tag), animate: true);
    }

    public void Play() => SetActive((_active + 1) % Tabs.Children.Count, animate: true);

    private void SetActive(int index, bool animate)
    {
        _active = index;
        var tab = (Border)Tabs.Children[index];
        var origin = tab.TransformToVisual(Tabs).TransformPoint(new Point(0, 0));

        // active tab ink, others soft
        var ink = (Brush)Application.Current.Resources["InkBrush"];
        var soft = (Brush)Application.Current.Resources["InkSoftBrush"];
        for (int i = 0; i < Tabs.Children.Count; i++)
        {
            var tb = (TextBlock)((Border)Tabs.Children[i]).Child;
            tb.Foreground = i == index ? ink : soft;
        }

        if (animate)
        {
            // overshoot 3px in the travel direction, then settle on the target
            double dir = Math.Sign(origin.X - PillXf.X);
            SlideXOver.Value = origin.X + 3 * dir;
            SlideXEnd.Value = origin.X;
            SlideWEnd.Value = tab.ActualWidth;
            SlideSb.Begin();
        }
        else
        {
            PillXf.X = origin.X;
            Pill.Width = tab.ActualWidth;
        }
    }
}
