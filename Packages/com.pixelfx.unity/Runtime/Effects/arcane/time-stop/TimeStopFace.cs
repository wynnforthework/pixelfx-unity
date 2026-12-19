using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/time-stop.js. See NOTICE.txt.
    internal sealed partial class TimeStopEffect
    {
        private void Face(double t, uint[] ramp, double scale, double cracked)
        {
            double r = Radius * scale;
            if (r < 1) return;
            int extent = (int)Ceiling(r);
            for (int y = -extent; y < extent; y++)
            for (int x = -extent; x < extent; x++)
            {
                double dx = x + 0.5, dy = y + 0.5, d = Sqrt(dx * dx + dy * dy) / r;
                if (d <= 1) painter.BlendPixel(x, CenterY + y, ramp[1], 0.3 + 0.35 * d * d);
            }
            Ring(0, CenterY, r + 0.5, 1, ramp[6], 1);
            Ring(0, CenterY, r - 1.5, 1, ramp[4], 1);
            Ring(0, CenterY, r + 2, 1, ramp[3], 0.6);
            for (int i = 0; i < 60; i++)
            {
                double a = i / 60.0 * Tau, dx = Cos(a), dy = Sin(a);
                if (i % 5 != 0)
                {
                    painter.Dot(dx * (r - 3.5), CenterY + dy * (r - 3.5), ramp[4], 0.8);
                    continue;
                }
                bool quarter = i % 15 == 0;
                double start = r - (quarter ? 8 : 6.5);
                painter.Line(dx * start, CenterY + dy * start, dx * (r - 3), CenterY + dy * (r - 3), quarter ? ramp[7] : ramp[6]);
            }
            Ring(0, CenterY, r * 0.3, 1, ramp[4], 0.8);
            Hands(t, ramp, r);
            if (cracked <= 0) return;
            foreach (var path in simulation.Cracks)
            {
                int count = (int)Floor(path.Length * cracked);
                for (int i = 0; i < count; i++)
                {
                    var (x, y) = path[i];
                    bool fresh = i > count - 3 && cracked < 1;
                    painter.Dot(x, CenterY + y, fresh ? White : ramp[7]);
                    if (!fresh) painter.Dot(x, CenterY + y - 1, ramp[2]);
                }
            }
        }

        private void Hands(double t, uint[] ramp, double radius)
        {
            double a = Hand(t), hour = -PI / 2 + (a + PI / 2) / 12 + 0.9;
            double dx = Cos(hour) * radius * 0.48, dy = CenterY + Sin(hour) * radius * 0.48 - CenterY;
            painter.Shade(Min(0, dx) - 1.3, CenterY + Min(0, dy) - 1.3, Max(0, dx) + 1.3, CenterY + Max(0, dy) + 1.3,
                (dx, dy, length: dx * dx + dy * dy, ramp), static (x, y, s) =>
                {
                    double u = Unit((x * s.dx + (y - CenterY) * s.dy) / s.length);
                    double px = s.dx * u - x, py = CenterY + s.dy * u - y, distance = Sqrt(px * px + py * py);
                    return (distance > 1.3 ? 0u : s.ramp[distance / 1.3 < 0.5 ? 6 : 4], 1.0);
                });
            double second = a + (t >= Freeze ? Sin(t * 70) * 0.012 : 0), ca = Cos(second), sa = Sin(second);
            painter.Line(-ca * 5, CenterY - sa * 5, ca * (radius - 4), CenterY + sa * (radius - 4),
                ramp, static (u, c) => (u > 0.75 ? c[7] : c[6], 1.0));
            painter.Line(-ca * 5 + 0.5, CenterY - sa * 5, -ca * 2, CenterY - sa * 2, ramp[5]);
            painter.Circle(0, CenterY, 2.2, ramp[5]);
            painter.Circle(0, CenterY, 1.2, ramp[7]);
        }
    }
}
