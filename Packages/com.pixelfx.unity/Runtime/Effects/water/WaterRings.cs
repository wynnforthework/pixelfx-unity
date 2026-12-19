using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/_lib.js. Beads adapted from Sprite Fusion blood. See NOTICE.txt.
    internal abstract partial class WaterEffect
    {
        protected void Bead(double x, double y, double vx, double vy, int size, double alpha = 1, uint[] ramp = null)
        {
            var c = ramp ?? colors;
            double speed = Sqrt(vx * vx + vy * vy);
            if (speed == 0) speed = 1;
            double ux = vx / speed, uy = vy / speed, tail = Min(5, speed * 0.011);
            if (tail >= 1)
                painter.Line(x - ux * (tail + 1), y - uy * (tail + 1), x - ux * 1.2, y - uy * 1.2,
                    (c, size, alpha), static (u, s) => (s.c[u < 0.45 ? 3 : s.size > 1 ? 5 : 4], s.alpha));
            if (size >= 3)
            {
                painter.Circle(x, y, 1.75, c[4], alpha);
                painter.Circle(x - 0.25, y - 0.25, 1.15, c[6], alpha);
                painter.Dot(x - 0.7, y - 0.7, White, alpha);
            }
            else if (size >= 2)
            {
                x = Floor(x);
                y = Floor(y);
                painter.Dot(x, y, White, alpha);
                painter.Dot(x + 1, y, c[6], alpha);
                painter.Dot(x, y + 1, c[5], alpha);
                painter.Dot(x + 1, y + 1, c[4], alpha);
            }
            else painter.Dot(x, y, c[speed > 160 ? 6 : 5], alpha);
        }

        protected void Ring(double cx, double cy, double radius, double ratio, double strength, int count = 2,
            double gap = 3, int half = 0, bool hot = false, double glint = 0, int pattern = 0, double wobble = 0)
        {
            if (strength <= 0.02 || radius < 0.5) return;
            for (int j = 0; j < count; j++)
            {
                double r = radius - j * gap;
                if (r < 0.6) break;
                double k = strength * (1 - j * 0.42), need = 1.15 - 2.3 * Min(1, k * 1.25);
                int steps = Max(6, (int)Ceiling(r * Tau * 1.3));
                for (int i = 0; i < steps; i++)
                {
                    double a = i / (double)steps * Tau, sa = Sin(a);
                    bool near = sa > 0;
                    if ((half > 0 && !near) || (half < 0 && near)) continue;
                    if (FireDrawing.Noise(a * 4.7 + pattern * 13.1 + j * 5.3, pattern) * 0.65
                        + FireDrawing.Noise(a * 11.3 + pattern * 7.7, pattern + 3) * 0.35 < need) continue;
                    double ca = Cos(a), lit = k * (near ? 1 : 0.7) * (0.88 - 0.12 * ca);
                    uint c = hot && near && j == 0 ? White : colors[lit > 0.7 ? 6 : lit > 0.38 ? 5 : 4];
                    double ra = wobble == 0 ? r : r + wobble * FireDrawing.Noise(a * 2.6 + pattern * 1.9 + j, pattern + 11);
                    double x = cx + ca * ra, y = cy + sa * ra * ratio;
                    painter.Dot(x, y, c);
                    if (j == 0) painter.Light(x, y, colors[4], 0.3 * lit);
                }
            }
            if (glint <= 0 || half < 0) return;
            double gx = cx + Cos(2.05) * radius, gy = cy + Sin(2.05) * radius * ratio;
            painter.Dot(gx, gy, White);
            painter.Glow(gx, gy, 3 + glint * 2, colors[5], 0.35 * glint);
        }
    }
}
