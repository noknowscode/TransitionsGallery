using System;
using SkiaSharp;

namespace TransitionsGallery.Skia;

/// <summary>
/// 3D-tilt perspective as an SKMatrix homography. PlaneProjection is NOT implemented on Uno, so the
/// brief's rotateX/rotateY are reproduced here with genuine perspective (SKMatrix perspective terms),
/// which the Skia renderer honours. Rotations are about the given centre; focal ≈ CSS perspective(px).
/// </summary>
public static class Perspective
{
    public static SKMatrix Tilt(float cx, float cy, float rotXDeg, float rotYDeg, float focal = 1000f)
    {
        float ax = rotXDeg * MathF.PI / 180f;
        float ay = rotYDeg * MathF.PI / 180f;

        // Y-axis rotation homography (normalised so Persp2 = 1; identity at 0°).
        var my = SKMatrix.CreateIdentity();
        my.ScaleX = MathF.Cos(ay);
        my.Persp0 = MathF.Sin(ay) / focal;

        // X-axis rotation homography.
        var mx = SKMatrix.CreateIdentity();
        mx.ScaleY = MathF.Cos(ax);
        mx.Persp1 = -MathF.Sin(ax) / focal;

        var rot = SKMatrix.Concat(mx, my);
        // apply about (cx,cy): T(c) * R * T(-c)
        var toOrigin = SKMatrix.CreateTranslation(-cx, -cy);
        var back = SKMatrix.CreateTranslation(cx, cy);
        return SKMatrix.Concat(back, SKMatrix.Concat(rot, toOrigin));
    }
}
