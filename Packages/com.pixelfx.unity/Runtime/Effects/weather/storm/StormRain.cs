using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/storm.js and weather/_lib.js.
    // Sprite Fusion lightning and rain, MIT, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class StormEffect
    {
        private static readonly double Ux = Slant / Sqrt(Slant * Slant + 1), Uy = 1 / Sqrt(Slant * Slant + 1);

        private static int RainLight(double x, double flash)
        {
            double light = flash * (0.3 + 0.7 * Max(0, 1 - Abs(x - HitX) / 170));
            return light > 0.45 ? 2 : light > 0.15 ? 1 : 0;
        }

        private void Rain(double t, double flash, bool near)
        {
            int key = unchecked(seed * 7 + (near ? 2 : 1));
            for (int i = 0; i < (near ? 84 : 300); i += full ? 1 : 2)
            {
                var (u, k, m) = Trip(t, Period, key, i, near ? 30 : 22, near ? 38 : 28);
                int j = Wrap(k, m);
                double z = near ? 1 + PixelFxRandom.At(seed, i, j, 1) * 4 : -14 - PixelFxRandom.At(seed, i, j, 1) * 90;
                double start = near ? -180 : -176, y = start + (z - start) * u;
                double x = (near ? -175 : -170) + PixelFxRandom.At(seed, i, j, 2) * (near ? 370 : 360) - (z - y) * Slant;
                double length = (near ? 9 : 3) + PixelFxRandom.At(seed, i, j, 3) * (near ? 5 : 2);
                int lit = RainLight(x, flash);
                double mx = x - Ux * length * (near ? 0.55 : 0.4), my = y - Uy * length * (near ? 0.55 : 0.4);
                if (!near)
                {
                    painter.Line(x - Ux * length, y - Uy * length, mx, my, colors[lit == 2 ? 5 : 4]);
                    painter.Line(mx, my, x, y, colors[lit == 0 ? 5 : 6]);
                    continue;
                }
                painter.Line(x - Ux * length, y - Uy * length, mx, my, lit == 2 ? bolt[3] : colors[4 + lit]);
                painter.Line(mx, my, x - Ux, y - Uy, lit == 2 ? bolt[4] : colors[6]);
                painter.Dot(x, y, lit == 0 ? colors[7] : White);
                double age = u * (Period / m);
                if (!full || age >= 0.4) continue;
                int prior = Wrap(k - 1, m);
                double zp = 1 + PixelFxRandom.At(seed, i, prior, 1) * 4;
                double xp = -175 + PixelFxRandom.At(seed, i, prior, 2) * 370;
                int impact = RainLight(xp, flash);
                Splash(xp, zp, age, 0.25 + (zp - 1) / 5.3, impact == 0 ? colors[7] : White,
                    impact == 2 ? bolt[4] : colors[5 + impact], PixelFxRandom.At(seed, i, prior, 4));
            }
        }

        private void Splash(double x, double z, double age, double size, uint hot, uint cool, double drop)
        {
            double u = age / (0.3 + 0.12 * size);
            if (u >= 1) return;
            if (age < 0.07)
            {
                painter.Dot(x, z - 1, hot);
                if (size > 0.3)
                {
                    double y = z - 1 - (age > 0.035 ? 1 : 0);
                    painter.Dot(x - 1, y, hot);
                    painter.Dot(x + 1, y, hot);
                }
                if (size > 0.65 && age > 0.03)
                {
                    painter.Dot(x - 2, z - 2, cool);
                    painter.Dot(x + 2, z - 2, cool);
                }
            }
            double rx = 1 + (1.2 + 3.6 * size) * Sqrt(u), ry = Max(0.5, rx * 0.26);
            int count = (int)Ceiling(rx * 6.5);
            for (int i = 0; i < count; i++)
            {
                double a = i / (double)count * Tau, s = Sin(a);
                if (s < -0.25) continue;
                double alpha = u < 0.45 ? (s > 0.2 ? 1 : 0.7) : (1 - u) * 1.6 * (s > 0.2 ? 1 : 0.6);
                painter.Dot(x + Cos(a) * rx, z + s * ry, u < 0.3 && s > 0 ? hot : cool, alpha);
            }
            int key = (int)Floor(drop * 1e6);
            for (int i = 0; i < (size > 0.55 ? 3 : 2); i++)
            {
                double vx = (PixelFxRandom.At(key, i, 1) - 0.5) * 2 * (25 + 35 * size);
                double vy = -(55 + PixelFxRandom.At(key, i, 2) * 70 * (0.5 + size));
                double y = z - 1 + vy * age + 475 * age * age;
                if (y > z - 0.5 || age > 0.34) continue;
                double px = x + vx * age;
                painter.Dot(px, y, age < 0.12 ? hot : cool);
                if (vy + 950 * age < -40) painter.Dot(px - vx * 0.012, y + 1, cool, 0.7);
            }
        }

        private bool Pool(double x, double y) => floor.Sample(x * 1.3 + 31, y * 9) > 0.6 - y * 0.006;

        private void WetFloor(double t, double flash)
        {
            if (full)
            {
                double wind = 256 * 3 * t / Period;
                uint haze = flash > 0.1 ? Mix(colors[4], bolt[3], flash) : colors[4];
                for (int y = -14; y <= 0; y++)
                for (int x = -OriginX; x < Width - OriginX; x++)
                {
                    double m = mist.Sample((x + 0.5) * 1.1 - wind, (y + 0.5) * 4 + 9) - 0.4;
                    if (m > 0) painter.BlendPixel(x, y, haze, Min(0.3, m * 0.9) * (1 + (y + 0.5) / 14));
                }
            }
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                double cx = x + 0.5;
                painter.Dot(x, 0, colors[floor.Sample(cx * 2, 50) > 0.5 ? 4 : 3]);
                for (int y = 1; y < Height - OriginY; y++)
                {
                    if (!Pool(cx, y + 0.5))
                    {
                        painter.BlendPixel(x, y, colors[1], 0.5);
                        continue;
                    }
                    bool lip = !Pool(cx, y - 0.5);
                    double d = Abs(cx - HitX) / 150;
                    if (flash > 0.06)
                    {
                        uint ink = bolt[(d < 0.25 && flash > 0.5) || lip ? 4 : 3];
                        painter.Dot(x, y, ink, Unit(flash * (1.35 - d) * (lip ? 1.4 : 1)));
                    }
                    else painter.BlendPixel(x, y, colors[lip ? 5 : 3], lip ? 1 : 0.7);
                    painter.Light(x, y, bolt[3], flash * 0.25 * Max(0, 1 - d));
                }
            }
            if (flash > 0.2)
                for (int y = 1; y < 10; y++)
                    if (PixelFxRandom.At(y, (int)Floor(t * 30), 3) < 0.8)
                        painter.Dot(HitX + Sin(y * 1.7 + t * 40) * 1.2, y, y < 4 ? White : bolt[4], flash * (1.1 - y / 12.0));
        }
    }
}
