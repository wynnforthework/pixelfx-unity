using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/fish-school.js. See NOTICE.txt.
    internal sealed partial class FishSchoolEffect
    {
        private readonly CritterGrid grid = new CritterGrid(-28, -12, 34, 24);
        private readonly (double x, double y)[] fin = new (double, double)[5], dorsal = new (double, double)[3];

        private void Fish(double size, double t, double phase, double dart)
        {
            grid.Clear();
            double length = 15 * size, height = 8 * size, beats = 12 + (dart > 0 ? 6 : 0);
            double wave = t / Period * Tau * beats + phase * Tau;
            double amplitude = (1.3 + 1.2 * dart) * size;
            double Bend(double u) => amplitude * Pow(u, 1.8) * Sin(wave - 4 * u);
            double Half(double u) => height / 2 * (u < 0.3 ? Sqrt(u / 0.3) : 1 - Pow((u - 0.3) / 0.7, 1.5) * 0.72);

            for (int px = (int)Floor(-length); px <= 0; px++)
            {
                double u = -(px + 0.5) / length;
                if (u < 0 || u > 1) continue;
                double bend = Bend(u), h = Half(u);
                for (int py = (int)Floor(-height); py <= height; py++)
                {
                    double dy = py + 0.5 - bend;
                    if (Abs(dy) > h) continue;
                    double v = dy / h;
                    int tone;
                    if (v > -0.12 && v < 0.12 && u > 0.22 && u < 0.92) tone = u < 0.3 ? 8 : v < 0 ? 9 : 8;
                    else if (v < -0.6) tone = u < 0.5 && v < -0.8 ? 3 : 2;
                    else tone = v < -0.12 ? 3 : v < 0.5 || v > 0.86 ? 4 : 5;
                    grid.Set(px, py, colors[tone]);
                }
            }

            double tail = Bend(1), a = Atan(amplitude * 1.8 * 0.9 * Cos(wave - 4)) * 0.8;
            double span = 6 * size, half = Half(1), ca = Cos(a), sa = Sin(a);
            (double, double) Rotate(double x, double y) => (-(length + x * ca - y * sa), tail + x * sa + y * ca);
            fin[0] = Rotate(-0.5, -half);
            fin[1] = Rotate(span, -half - 3.4 * size);
            fin[2] = Rotate(span * 0.62, 0);
            fin[3] = Rotate(span, half + 3.4 * size);
            fin[4] = Rotate(-0.5, half);
            grid.Polygon(fin, (colors, tail), static (_, y, s) => s.colors[y < s.tail - 1 ? 4 : 3], 0.88);

            const double start = 0.34, end = 0.66;
            dorsal[0] = (-start * length, Bend(start) - Half(start) + 0.5);
            dorsal[1] = (-(start + 0.08) * length, Bend(start) - Half(start) - 3.6 * size);
            dorsal[2] = (-end * length, Bend(end) - Half(end) + 0.5);
            grid.Polygon(dorsal, colors, static (x, _, c) => c[RoundPixel(x) % 2 != 0 ? 3 : 4], 0.85);
            double paddle = Sin(wave * 0.5) * 1.2;
            grid.Set(-0.34 * length, Bend(0.34) + 1.5 * size + paddle * 0.3, colors[4], 0.85);
            grid.Set(-0.34 * length - 1, Bend(0.34) + 2 * size + paddle * 0.6, colors[4], 0.85);
            for (int y = -2; y <= 1; y++) grid.Set(-0.26 * length, Bend(0.26) + y * size, colors[2]);
            double ex = -0.13 * length - 1, ey = Bend(0.13) - 0.25 * height;
            grid.Set(ex, ey, colors[0]);
            grid.Set(ex, ey + 1, colors[1]);
            grid.Set(ex + 1, ey + 1, colors[0]);
            grid.Set(ex + 1, ey, colors[6]);
            grid.Outline(colors[0]);
        }
    }
}
