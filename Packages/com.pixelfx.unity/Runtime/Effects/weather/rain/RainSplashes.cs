using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/rain.js and weather/_lib.js.
    // Adapted from Sprite Fusion rain, MIT, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class RainEffect
    {
        private bool PuddleRings(double x, double z, double age)
        {
            foreach (var pool in pools)
            {
                if (x < pool.Left + 2 || x > pool.Right - 2 || Abs(z - pool.Y) >= 1.5) continue;
                int center = RoundPixel(x);
                if (age < 0.05) painter.Dot(center, pool.Y, colors[7]);
                for (int ring = 0; ring < (full ? 2 : 1); ring++)
                {
                    double u = (age - ring * 0.16) / 0.5;
                    if (u <= 0 || u >= 1) continue;
                    int width = RoundPixel(1 + 7 * Sqrt(u));
                    uint ink = colors[u < 0.4 && ring == 0 ? 6 : 5];
                    for (int side = -1; side <= 1; side += 2)
                    for (int d = 0; d < (u < 0.6 ? 2 : 1); d++)
                    {
                        int px = center + side * (width - d);
                        if (px > pool.Left && px < pool.Right) painter.Dot(px, pool.Y, ink);
                    }
                }
                return true;
            }
            return false;
        }

        private bool Crown(double x, double z, double age, double size, double drop)
        {
            double u = age / (0.22 + 0.14 * size);
            if (u >= 1) return false;
            int px = RoundPixel(x), py = RoundPixel(z);
            if (age < 0.1)
            {
                int up = age < 0.033 ? 1 : age < 0.067 ? 2 : 2 + (size > 0.5 ? 1 : 0);
                painter.Dot(px, py - 1, age < 0.05 ? White : colors[6]);
                for (int d = 1; d <= Min(up, size > 0.5 ? 3 : 1); d++)
                {
                    uint ink = colors[d == 1 ? 6 : 4];
                    painter.Dot(px - d, py - d, ink);
                    painter.Dot(px + d, py - d, ink);
                }
            }
            if (u > 0.15)
            {
                int width = RoundPixel(1 + (1.5 + 3.5 * size) * Sqrt(u));
                int gap = u > 0.55 ? Max(0, width - 2) : -1;
                for (int d = -width; d <= width; d++)
                    if (Abs(d) > gap) painter.Dot(px + d, py, colors[Abs(d) >= width - 1 && u < 0.6 ? 6 : 4]);
            }
            if (!full || age >= 0.3) return true;
            int key = (int)Floor(drop * 1e6);
            for (int i = 0; i < (size > 0.5 ? 2 : 1); i++)
            {
                double vx = (PixelFxRandom.At(key, i, 1) - 0.5) * 2 * (20 + 30 * size);
                double vy = -(50 + PixelFxRandom.At(key, i, 2) * 60 * (0.4 + size));
                double y = py - 1 + vy * age + 475 * age * age;
                if (y < py - 0.5) painter.Dot(x + vx * age, y, age < 0.1 ? White : colors[6]);
            }
            return true;
        }
    }
}
