using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/_lib.js. Sprite Fusion pickup, MIT, copyright (c) 2026 Hugo Duprez.
    // See NOTICE.txt.
    internal static class PickupDrawing
    {
        private static readonly uint Ink = Hex(0x0b0814);

        internal static void Shadow(PixelPainter p, double x, double radius, double strength = 1, double y = 0)
        {
            if (radius < 0.8 || strength <= 0) return;
            for (int i = (int)Floor(x - radius); i <= Ceiling(x + radius); i++)
            {
                double u = Abs(i + 0.5 - x) / radius;
                if (u > 1) continue;
                double a = strength * (1 - u * u);
                p.Dot(i, y, Ink, a * 1.1);
                if (u < 0.6) p.Dot(i, y + 1, Ink, a * 0.6);
            }
        }

        internal static void Glint(PixelPainter p, double x, double y, double arm, uint color, double glow = 0.4, uint tip = 0)
        {
            int n = (int)Floor(arm + 0.5), cx = (int)Floor(x), cy = (int)Floor(y);
            if (n < 0) return;
            if (tip == 0) tip = Scale(color, 0.8);
            for (int d = 1; d <= n; d++)
            {
                uint ink = d == n && n > 1 ? tip : color;
                p.Dot(cx + d, cy, ink);
                p.Dot(cx - d, cy, ink);
                p.Dot(cx, cy + d, ink);
                p.Dot(cx, cy - d, ink);
            }
            p.Dot(cx, cy, n > 0 ? White : color);
            p.Glow(cx + 0.5, cy + 0.5, 3 + n * 2.5, color, glow);
        }

        internal static void Pool(PixelPainter p, double x, double y, double rx, double ry, uint color, double k)
        {
            if (k <= 0.004 || rx < 1) return;
            for (int j = (int)Ceiling(y - ry - 0.5); j + 0.5 <= y + ry; j++)
            for (int i = (int)Ceiling(x - rx - 0.5); i + 0.5 <= x + rx; i++)
            {
                double dx = (i + 0.5 - x) / rx, dy = (j + 0.5 - y) / ry, d = dx * dx + dy * dy;
                if (d >= 1) continue;
                double f = 1 - Sqrt(d);
                p.Light(i, j, color, f * f * k);
            }
        }

        internal static void Ring(PixelPainter p, double x, double y, double r, double width, uint ink, double alpha)
        {
            double inner = Max(0, r - width);
            p.Shade(x - r, y - r, x + r, y + r, (x, y, outer: r * r, inner: inner * inner, ink, alpha),
                static (px, py, s) =>
                {
                    double dx = px - s.x, dy = py - s.y, d = dx * dx + dy * dy;
                    return (d >= s.inner && d <= s.outer ? s.ink : 0u, s.alpha);
                });
        }
    }
}
