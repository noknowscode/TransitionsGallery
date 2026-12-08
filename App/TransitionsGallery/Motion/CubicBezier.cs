using System;

namespace TransitionsGallery.Motion;

/// <summary>
/// Samples a CSS-style cubic-bezier(x1,y1,x2,y2) easing curve — the exact bridge the brief
/// relies on. Unlike a XAML KeySpline, the Y control points are NOT clamped to [0,1], so this
/// reproduces the overshoot curves (bounce / back-out) faithfully for Skia-driven demos.
/// </summary>
public sealed class CubicBezier
{
    private readonly double _x1, _y1, _x2, _y2;

    public CubicBezier(double x1, double y1, double x2, double y2)
    {
        _x1 = x1; _y1 = y1; _x2 = x2; _y2 = y2;
    }

    // Common curves from the brief.
    public static readonly CubicBezier SmoothOut = new(0.22, 1, 0.36, 1);
    public static readonly CubicBezier InOut = new(0.42, 0, 0.58, 1);
    public static readonly CubicBezier Out = new(0, 0, 0.58, 1);
    public static readonly CubicBezier ExpoOut = new(0.16, 1, 0.3, 1);
    public static readonly CubicBezier Material = new(0.4, 0, 0.2, 1);
    public static readonly CubicBezier Linear = new(0, 0, 1, 1);

    /// <summary>
    /// The brief's back-out family, cubic-bezier(0.34, overshoot, 0.64, 1): sails past the target by
    /// an amount set by <paramref name="overshoot"/> (1.25 gentle … 1.96 springy … 3.85 bouncy), then
    /// settles. Store the result in a static — never build curves per frame.
    /// </summary>
    public static CubicBezier BackOut(double overshoot) => new(0.34, overshoot, 0.64, 1);

    private static double Bez(double t, double a, double b)
    {
        double mt = 1 - t;
        // P0=0, P3=1 control-value form
        return 3 * mt * mt * t * a + 3 * mt * t * t * b + t * t * t;
    }

    /// <summary>Progress in [0,1] on the x axis → eased value on the y axis (may exceed [0,1]).</summary>
    public double Ease(double progress)
    {
        if (progress <= 0) return 0;
        if (progress >= 1) return 1;

        // Solve for the parametric t where x(t) == progress, then evaluate y(t).
        double t = progress;
        for (int i = 0; i < 8; i++)
        {
            double x = Bez(t, _x1, _x2) - progress;
            if (Math.Abs(x) < 1e-5) break;
            double dx = 3 * (1 - t) * (1 - t) * _x1
                        + 6 * (1 - t) * t * (_x2 - _x1)
                        + 3 * t * t * (1 - _x2);
            if (Math.Abs(dx) < 1e-6) break;
            t -= x / dx;
            t = Math.Clamp(t, 0, 1);
        }
        return Bez(t, _y1, _y2);
    }
}
