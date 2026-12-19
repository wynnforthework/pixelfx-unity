using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/tornado.js. See NOTICE.txt.
    internal sealed partial class TornadoEffect
    {
        private readonly (double x, double y)[] bolt = new (double, double)[9];
        private readonly (double X, double Y)[] polygon = new (double, double)[5];
        private readonly NatureStone facets;

        private void Lightning(double t, double flash, double cx)
        {
            double y = -height;
            var rng = new PixelFxRandom(seed, 99, (int)Floor(t / Period * 7));
            bolt[0] = (cx - 18, y - 6);
            bolt[8] = (cx + 16, y + 2);
            // Subdivide breadth first, preserving the order in core/shapes.js.
            for (int step = 8; step > 1; step /= 2)
            for (int i = 0; i < 8; i += step)
            {
                var a = bolt[i];
                var b = bolt[i + step];
                double dx = b.x - a.x, dy = b.y - a.y, length = Sqrt(dx * dx + dy * dy);
                double offset = rng.Range(-1, 1) * 0.3 * length;
                if (length == 0) length = 1;
                bolt[i + step / 2] = ((a.x + b.x) / 2 - dy / length * offset, (a.y + b.y) / 2 + dx / length * offset);
            }
            for (int i = 1; i < bolt.Length; i++)
                painter.Line(bolt[i - 1].x, bolt[i - 1].y, bolt[i].x, bolt[i].y,
                    flash > 0.6 ? White : colors[7], Min(1, flash * 1.5));
            painter.Glow(cx, y - 2, 70, colors[7], 0.45 * flash);
        }

        private void Debris(double t, int key, bool back)
        {
            for (int i = 0; i < 24; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(1.3, 1.95);
                if (age >= life) continue;
                var rng = new PixelFxRandom(key, i);
                double k = age / life, skid = rng.Range(0.15, 0.3), q = Unit((k - skid) / (1 - skid));
                double u = Lerp(0.03, 0.98, Pow(q, 0.85));
                double a = rng.Range(0, Tau) + rng.Range(2, 3.2) * Tau * k, sn = Sin(a);
                if ((sn > 0) == back) continue;
                double fling = Smooth(0.78, 1, q), inward = 1 - Smooth(0, skid, k), far = rng.Range(26, 44);
                double r = Lerp(Min(68, Radius(u) * (1.12 + fling * 1.1) + rng.Range(2, 7)), far, inward);
                double x = Axis(u) + r * Cos(a), y = Min(-1, -u * height + r * Tilt * sn - fling * 8);
                double alpha = Min(1, k * 8) * (1 - Smooth(0.85, 1, k)), kind = rng.Range(0, 1);
                double spin = rng.Range(-14, 14) * age;
                if (kind < 0.62)
                {
                    int o = rng.Range(0, 1) < 0.5 ? 13 : 17, dim = back ? 1 : 0;
                    NatureLeaf.Draw(painter, x, y, rng.Range(6, 9), rng.Range(1.8, 2.6), spin, age * rng.Range(5, 10),
                        (colors[o], colors[o + 1], colors[o + 2 - dim], colors[o + 3 - dim]), alpha);
                }
                else if (kind < 0.8)
                {
                    double dx = Cos(spin) * 2.5, dy = Sin(spin) * 2.5;
                    painter.Line(x - dx, y - dy, x + dx, y + dy, colors[back ? 13 : 14], alpha);
                    painter.Dot(x + dx, y + dy, colors[15], alpha);
                }
                else
                {
                    double size = rng.Range(1.6, 2.6);
                    NatureStone.Shape(ref rng, polygon, 5);
                    facets.Draw(painter, colors, x, y, size, spin, polygon, 5, alpha);
                }
            }
        }

        private void Skirt(double t, int key, bool back)
        {
            double cx = Axis(0);
            for (int i = 0; i < 40; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(0.7, 1.3);
                if (age >= life) continue;
                var rng = new PixelFxRandom(key, i);
                double k = age / life, a = rng.Range(0, Tau) + rng.Range(5, 9) * age, sn = Sin(a);
                if ((sn > 0) == back) continue;
                double r = 4 + k * rng.Range(14, 28), x = cx + r * Cos(a), y = -1.5 - k * rng.Range(4, 16) + r * 0.3 * sn;
                double size = rng.Range(3, 6) * (0.6 + 0.8 * k), alpha = Min(1, k * 6) * (1 - k) * 0.6;
                painter.SoftDisc(x, y + size * 0.2, size, colors[back ? 9 : 10], alpha, 0);
                painter.SoftDisc(x - size * 0.2, y - size * 0.3, size * 0.55, colors[back ? 10 : 11], alpha * 0.8, 0);
            }
            if (back) return;
            for (int i = 0; i < 16; i++)
            {
                var timing = new PixelFxRandom(key + 7, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(0.35, 0.6);
                if (age >= life) continue;
                var rng = new PixelFxRandom(key + 7, i);
                double a = rng.Range(0, Tau), v = rng.Range(25, 55), x = cx + Cos(a) * (4 + v * age);
                double y = Sin(a) * 2 - rng.Range(40, 80) * age + 260 * age * age;
                if (y < 0.5) painter.Dot(x, Min(0, y), colors[rng.Range(0, 1) < 0.5 ? 11 : 12], 1 - age / life);
            }
            for (int i = 0; i < 7; i++)
            {
                var rng = new PixelFxRandom(key + 3, i);
                double r = rng.Range(12, 28), start = rng.Range(0, Tau) + Tau * 3 * t / Period;
                double span = rng.Range(0.5, 1.1);
                for (double s = 0; s < span; s += 0.6 / r)
                {
                    double a = start - s;
                    painter.Dot(cx + r * Cos(a), 0.5 + r * 0.18 * Sin(a), colors[s < span * 0.4 ? 11 : 10], 1 - s / span);
                }
            }
        }
    }
}
