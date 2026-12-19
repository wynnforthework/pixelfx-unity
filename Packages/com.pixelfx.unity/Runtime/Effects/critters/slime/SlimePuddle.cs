using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/slime.js. See NOTICE.txt.
    internal sealed partial class SlimeEffect
    {
        private static readonly (double x, double y)[] Flecks =
            { (1, 0), (-1, 0), (0.6, -0.7), (-0.6, -0.7), (0, -1) };

        private void Ground(double t, double radius)
        {
            double Noise(int frequency, double offset, int key) =>
                SciFiNoise.TileNoise(t / Period * frequency + offset, 0.5, frequency, 0, key);
            double h = Min(2.4, 0.9 + radius * 0.06);
            for (int x = (int)Floor(-radius); x <= Ceiling(radius); x++)
            {
                double d = Abs(x + 0.5) / radius;
                if (d > 1) continue;
                int top = -1 - RoundPixel(Sqrt(1 - d * d) * h);
                for (int y = top; y <= 0; y++)
                {
                    int tone = y == top ? 5 : y == 0 ? 2 : 4;
                    if (d > 0.88) tone = y == top ? 4 : 3;
                    if (y == top && d < 0.88)
                    {
                        if (Noise(7, x * 0.18, 3) + Noise(4, x * 0.07, 4) * 0.6 > 0.55) tone = 6;
                    }
                    else if (y == top + 1 && d < 0.8 && Noise(3, x * 0.12, 5) > 0.3) tone = 5;
                    painter.Dot(x, y, colors[tone]);
                }
                if (d > 0.96) painter.Dot(x, top - 1, colors[1]);
            }
            if (full)
            {
                Bubbles(t, radius, h);
                Drops(true);
            }

            if (t >= Lift && t < Snap)
            {
                double u = (t - Lift) / (Snap - Lift);
                for (int y = (int)Floor(bottom); y < 0; y++)
                {
                    double m = Sin((y - bottom) / -bottom * PI);
                    painter.Dot(-1, y, colors[4]);
                    if (m * u < 0.45) painter.Dot(0, y, colors[3]);
                }
            }
            else if (t >= Snap && t < Snap + 0.3)
            {
                double elapsed = t - Snap;
                var f = CritterMotion.Toss(-1, (Rise(Snap) - 1) * 0.45, 0, 0, elapsed, 640 * 1.3, -2);
                if (!f.landed)
                {
                    painter.Dot(-1, f.y, colors[5]);
                    painter.Dot(-1, f.y - 1, colors[3]);
                }
                for (int j = 0; j < 3 * (1 - elapsed / 0.12); j++)
                    painter.Dot(-1, by + j, colors[j == 0 ? 3 : 4]);
            }
        }

        private void Bubbles(double t, double radius, double h)
        {
            int key = unchecked(seed * 17 + 3);
            for (int i = 0; i < 4; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double elapsed = CycleAge(t, Period, ref timing), life = timing.Range(0.45, 0.75);
                if (elapsed >= life) continue;
                var r = new PixelFxRandom(key, i);
                double x = r.Range(-0.85, 0.85) * radius, k = elapsed / life;
                if (Abs(x) < width / 2 + 1 && flight < 0) continue;
                double rb = r.Range(1.4, 2.6) * (0.3 + 0.7 * Cubic(Min(1, k * 1.25)));
                int sy = -1 - RoundPixel(Sqrt(Max(0, 1 - Sq(x / radius))) * h);
                if (k < 0.85)
                {
                    for (int y = (int)Floor(sy - rb); y <= sy; y++)
                    for (int px = (int)Floor(x - rb - 1); px <= Ceiling(x + rb + 1); px++)
                    {
                        double dx = px + 0.5 - x, dy = y + 0.5 - sy, d = Sqrt(dx * dx + dy * dy);
                        if (d > rb + 0.5) continue;
                        if (d > rb - 0.7) painter.Dot(px, y, colors[dx < 0 && dy < -rb * 0.3 ? 6 : 4]);
                        else painter.BlendPixel(px, y, colors[5], 0.3);
                    }
                    painter.Glow(x, sy - rb * 0.5, rb * 2 + 3, colors[5], 0.2);
                }
                else
                {
                    double q = (k - 0.85) / 0.15;
                    foreach (var f in Flecks)
                        painter.Dot(x + f.x * (2 + 3 * q), sy + f.y * (2 + 3 * q), colors[6], 1.2 - q);
                }
            }
        }
    }
}
