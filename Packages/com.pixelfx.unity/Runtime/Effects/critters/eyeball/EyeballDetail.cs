using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/eyeball.js. See NOTICE.txt.
    internal sealed partial class EyeballEffect
    {
        private readonly (double x, double y)[] veins = new (double, double)[35];

        private void CreateVeins()
        {
            var r = new PixelFxRandom(seed, 77);
            for (int i = 0; i < 7; i++)
            {
                double a = i / 7.0 * Tau + r.Range(-0.3, 0.3), d = Radius - 0.5;
                for (int j = 0; j < 5; j++)
                {
                    if (j > 0)
                    {
                        a += r.Range(-0.35, 0.35);
                        d -= r.Range(1.2, 2.1);
                    }
                    veins[i * 5 + j] = (Cos(a) * d, Sin(a) * d);
                }
            }
        }

        private void Eye(double t, double lx, double ly, double lid)
        {
            eye.Clear();
            for (double y = -12.5; y < Radius; y++)
            for (double x = -12.5; x < Radius; x++)
            {
                if (Dist(x, y) > Radius) continue;
                int tone = Dist(x + 2, y + 2.2) > Radius ? 2 :
                    Lit(x, y, 0.5, 4.5, Radius) ? 5 : Lit(x, y, 0.8, 4.5, Radius) ? 4 : 3;
                eye.Set(x, y, colors[tone]);
            }
            uint vein = Hex(0xc42a3a);
            double lastX = 0, lastY = 0;
            for (int i = 0; i < veins.Length; i++)
            {
                var (x, y) = veins[i];
                double tilt = 1 - Dist(x, y) / Radius;
                x += lx * 0.35 * tilt;
                y += ly * 0.35 * tilt;
                if (i % 5 != 0) eye.Line(lastX, lastY, x, y, i % 5 == 1 ? vein : Mix(vein, colors[3], 0.45));
                lastX = x;
                lastY = y;
            }

            double fx = 1 - 0.32 * Pow(Abs(lx) / Radius, 1.4) * 3, fy = 1 - 0.32 * Pow(Abs(ly) / Radius, 1.4) * 3;
            double pupil = 2 + 0.4 * Sin(t / Period * Tau * 2);
            for (double y = Floor(ly - 7.4) + 0.5; y <= ly + 7.9; y++)
            for (double x = Floor(lx - 7.4) + 0.5; x <= lx + 7.9; x++)
            {
                double dx = (x - lx) / (6.4 * fx), dy = (y - ly) / (6.4 * fy), d = Dist(dx, dy);
                if (d > 1 || Dist(x, y) > Radius - 0.5) continue;
                bool streak = Sin(Atan2(dy, dx) * 9 + d * 4) > 0.5;
                int tone = Dist((x - lx) / fx, (y - ly) / fy) < pupil ? 0 : d > 0.86 ? 11 :
                    (d < 0.5 ? 14 : d < 0.7 ? 13 : 12) + (streak ? 1 : 0);
                eye.Set(x, y, colors[tone]);
            }
            if (lid < 0.5)
            {
                eye.Set(-4, -5, colors[5]);
                eye.Set(-3, -5, colors[5]);
                eye.Set(-4, -4, colors[5]);
                eye.Set(1, -2, colors[5]);
            }

            double up = Lerp(-Radius + 3, Radius * 0.42, lid), down = Lerp(Radius - 2.2, Radius * 0.42, lid);
            for (double y = -13.5; y <= 13.5; y++)
            for (double x = -13.5; x <= 13.5; x++)
            {
                if (Dist(x, y) > Radius + 0.6) continue;
                double curve = (x / Radius) * (x / Radius), top = up + 1.8 * curve, bottom = down - 1.4 * curve;
                if (y >= top && y <= bottom) continue;
                uint tone = colors[Dist(x + 2, y + 2.2) > Radius + 0.6 ? 7 :
                    Lit(x, y, 0.55, 5, Radius + 0.6) ? 10 : Lit(x, y, 0.85, 5, Radius + 0.6) ? 9 : 8];
                if (y < top) eye.Set(x, y, y > top - 1.2 ? colors[6] : tone);
                else eye.Set(x, y, y < bottom + 1.1 ? colors[6] : tone == colors[10] ? colors[9] : tone);
            }
            eye.Outline(colors[0]);
        }

        private static bool Lit(double x, double y, double k, double offset, double r) =>
            Dist(-4 + (x + 4) / k, -offset + (y + offset) / k) <= r;
    }
}
