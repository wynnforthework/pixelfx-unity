using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/slime.js. See NOTICE.txt.
    internal sealed partial class SlimeEffect
    {
        private void Drops(bool grounded)
        {
            for (int i = 0; i < 12; i++)
            {
                var r = new PixelFxRandom(seed, i, 7);
                double a = -PI / 2 + r.Range(-1.2, 1.2), speed = r.Range(60, 118);
                int size = r.Range(0, 1) < 0.35 ? 1 : r.Range(0, 1) < 0.7 ? 2 : 3;
                double x0 = Sin(a + PI / 2) * 21, y0 = -1 - Cos(a + PI / 2) * 12.5;
                var f = CritterMotion.Toss(x0, y0, Cos(a) * speed * 0.75, Sin(a) * speed, age, 640, -1);
                if (f.landed != grounded) continue;
                if (grounded)
                {
                    ReturnDrop(f.x, age - f.at, size);
                    continue;
                }
                if (Inside(f.x, f.y)) continue;
                double v = Sqrt(Sq(f.vx) + Sq(f.vy)), length = Min(2.5, v / 50);
                painter.Line(f.x - f.vx / v * length, f.y - f.vy / v * length, f.x, f.y, colors[3]);
                if (size >= 2)
                {
                    painter.Dot(f.x - 1, f.y, colors[4]);
                    painter.Dot(f.x - 1, f.y + 1, colors[3]);
                    painter.Dot(f.x, f.y + 1, colors[2]);
                }
                if (size >= 3)
                {
                    painter.Dot(f.x + 1, f.y, colors[3]);
                    painter.Dot(f.x - 1, f.y - 1, colors[4]);
                    painter.Dot(f.x, f.y - 1, colors[5]);
                }
                painter.Dot(f.x, f.y, colors[size >= 2 ? 6 : 5]);
                painter.Glow(f.x, f.y, 5 + size, colors[4], 0.32);
            }
        }

        private void ReturnDrop(double start, double elapsed, int size)
        {
            double home = start < 0 ? -13 : 13, duration = Min(0.55, 0.22 + Abs(start - home) / 60);
            double u = Unit((elapsed - 0.14) / duration);
            if (u >= 1) return;
            double position = Lerp(start, home, Ease(u));
            int x = RoundPixel(position), w = size + (elapsed < 0.14 ? 1 : 0);
            for (int j = 0; j < w; j++) painter.Dot(x - (w >> 1) + j, -1, colors[j == 0 ? 5 : 4]);
            if (size >= 2 && elapsed >= 0.14)
            {
                painter.Dot(x, -2, colors[5]);
                painter.Dot(x - 1, -2, colors[4]);
            }
            painter.Dot(x, 0, colors[3]);
            int direction = Sign(start - position);
            for (int j = 1; j < Min(8, Abs(start - position)); j++)
                painter.Dot(x + direction * j, 0, colors[2], 0.7 - j * 0.08);
            painter.Glow(x, -1, 5, colors[4], 0.25 * (1 - u) + 0.1);
        }

        private void Spores(double t)
        {
            int key = unchecked(seed * 13 + 1);
            for (int i = 0; i < 7; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double elapsed = CycleAge(t, Period, ref timing), life = timing.Range(1.2, 1.8);
                if (elapsed >= life) continue;
                var r = new PixelFxRandom(key, i);
                double k = elapsed / life, x = r.Range(-24, 24) + Sin(elapsed * 2.1 + i * 1.7) * 3;
                double y = -2 - r.Range(9, 17) * elapsed - 5 * elapsed * elapsed;
                double a = Min(1, k * 4) * Min(1, (1 - k) * 2.5), tw = 0.6 + 0.4 * Sin(elapsed * 7 + i * 2.3);
                bool big = r.Range(0, 1) < 0.35;
                painter.Dot(x, y, colors[tw > 0.8 ? 6 : 5], a);
                if (big)
                {
                    painter.Dot(x + 1, y, colors[5], a);
                    painter.Dot(x, y + 1, colors[4], a);
                    painter.Dot(x + 1, y + 1, colors[4], a * 0.6);
                }
                painter.Glow(x, y, big ? 9 : 6, colors[5], (big ? 0.45 : 0.32) * a * tw);
            }
        }

        private void Drip(double t, double born, int dx)
        {
            double elapsed = Wrap(t - born, Period);
            if (elapsed > 0.6) return;
            var f = CritterMotion.Toss(dx, Rise(born) - 0.5, 0, 12, elapsed, 640, -1);
            if (!f.landed)
            {
                painter.Dot(dx, f.y, colors[5]);
                painter.Dot(dx, f.y - 1, colors[4]);
                painter.Glow(dx, f.y, 4, colors[4], 0.3);
            }
            else if (elapsed - f.at < 0.14)
            {
                double k = (elapsed - f.at) / 0.14;
                for (int s = -1; s <= 1; s += 2)
                    painter.Dot(dx + s * (1 + k * 3), -2 - k * 3 + k * k * 3, colors[5], 1.2 - k);
            }
        }
    }
}
