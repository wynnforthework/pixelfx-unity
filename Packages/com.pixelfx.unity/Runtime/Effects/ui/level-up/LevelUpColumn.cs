using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Light strands and ascending bands adapted from Sprite Fusion holy light. See NOTICE.txt.
    internal sealed partial class LevelUpEffect
    {
        private readonly struct Strand
        {
            internal readonly double X, Speed, Period, Duty, Phase, End;
            internal readonly int Level;

            internal Strand(int i)
            {
                X = (i / 8.0 - 0.5) * 1.5 + (PixelFxRandom.At(i, 1) - 0.5) * 0.16;
                Speed = 170 + PixelFxRandom.At(i, 2) * 170;
                Period = 10 + PixelFxRandom.At(i, 3) * 16;
                Duty = 0.3 + PixelFxRandom.At(i, 4) * 0.35;
                Phase = PixelFxRandom.At(i, 5);
                Level = PixelFxRandom.At(i, 6) < 0.35 ? 1 : 2;
                End = 0.5 + PixelFxRandom.At(i, 7) * 0.42;
            }
        }

        private readonly Strand[] strands = new Strand[9];
        private static double Fraction(double x) => x - Floor(x);

        private static double Noise(double x, double y, int seed)
        {
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double u = Fraction(x), v = Fraction(y);
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            double a = PixelFxRandom.At(ix, iy, seed), b = PixelFxRandom.At(ix + 1, iy, seed);
            double c = PixelFxRandom.At(ix, iy + 1, seed), d = PixelFxRandom.At(ix + 1, iy + 1, seed);
            double top = a + (b - a) * u, bottom = c + (d - c) * u;
            return (top + (bottom - top) * v) * 2 - 1;
        }

        private static double HalfWidth(double t) => t < Release ? 0 :
            12 * (1 + 0.4 * Exp(-(t - Release) * 10)) * (1 - 0.82 * Smooth(Retract - 0.12, Retract + 0.16, t));

        private void Column(double t)
        {
            double age = t - Release;
            if (age < 0 || t > Gone) return;
            double top = -100 * Expo(Unit(age / 0.12)), bottom = -100 * Pow(Segment(t, Retract, Gone), 3);
            double w = HalfWidth(t), k = 1 - Smooth(Retract, Gone, t);
            painter.GlowLine(0, top, 0, Min(bottom, -34), w * 1.6 + 6, colors[5], 0.2 * k + 0.06);
            painter.GlowLine(0, top, 0, Min(bottom, -40), 5, White, 0.18 * k);
            if (age < 0.04)
            {
                for (int row = (int)Floor(top); row < bottom; row++)
                {
                    double radius = w * 0.55 * (1 - 0.3 * (-row / 100.0));
                    for (int x = (int)Floor(-radius); x <= Ceiling(radius); x++)
                        painter.Dot(x, row, Abs(x + 0.5) < radius - 1.5 ? White : colors[6], Unit((row + 100) / 20.0) * 1.5);
                }
                return;
            }
            for (int row = (int)Ceiling(top); row < Ceiling(bottom); row++)
            {
                double h = -row / 100.0, fade = Unit((row + 100) / 16.0) * (t < Retract ? 1 : Unit((bottom - row) / 10));
                bool head = row - top < 3 && age < 0.16;
                double radius = w * (1 - 0.3 * h) + 0.9 * Noise(row * 0.2, t * 12, 3);
                for (int side = -1; side <= 1; side += 2)
                {
                    bool run = Fraction(row * 0.06 + t * 3.4 + (side > 0 ? 0.5 : 0)) < 0.78;
                    double x = side * radius;
                    painter.Dot(x, row, head ? White : colors[run ? 6 : 5], fade * 1.4);
                    painter.Dot(x + side, row, colors[4], fade * (run ? 0.5 : 0.25));
                    if (run) painter.Dot(x - side, row, colors[5], fade * 1.2);
                }
                painter.Dot(0, row, White, fade * 1.6);
                painter.Dot(-1, row, Noise(row * 0.3, t * 14, 5) > -0.2 ? White : colors[6], fade * 1.3);
                if (Noise(row * 0.25, t * 9, 8) > 0.25) painter.Dot(1, row, colors[6], fade * 1.2);
                foreach (var strand in strands)
                {
                    if (h > strand.End) continue;
                    double phase = Fraction((row + t * strand.Speed) / strand.Period + strand.Phase);
                    if (phase > strand.Duty) continue;
                    double u = phase / strand.Duty;
                    painter.Dot(strand.X * radius, row, head || u < 0.2 ? White : colors[(u < 0.65 ? 7 : 6) - strand.Level]);
                }
            }
        }

        private void Plate(double t)
        {
            double k = t < Release ? 0.55 * Segment(t, 0.05, Release) : 1 - Smooth(Retract - 0.1, Gone + 0.2, t);
            if (k <= 0.02) return;
            double radius = 9 + 9 * k + Sin(t * 9);
            painter.Shade(-radius, -2.2, radius, 2.2, (radius, k, colors), static (x, y, s) =>
            {
                double dx = x / s.radius, dy = y / 2.2, d = Sqrt(dx * dx + dy * dy);
                if (d > 1) return default;
                double u = d / Max(0.05, s.k);
                return (u < 0.3 ? White : s.colors[u < 0.55 ? 6 : u < 0.8 ? 5 : 4], d < 0.6 * s.k ? 1 : s.k * (1 - d) * 2.2);
            });
            painter.Glow(0, -1, radius * 2.2, colors[4], 0.35 * k);
        }

        private void Band(bool back, double y, double radius, double ratio, double thickness, double k, bool hot = false)
        {
            if (radius <= 0 || k <= 0) return;
            int steps = (int)Ceiling(radius * (2 * PI) * 1.2);
            for (int j = 0; j < steps; j++)
            {
                double angle = j / (double)steps * (2 * PI), ca = Cos(angle), sa = Sin(angle);
                if ((sa < 0) != back) continue;
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness;
                    uint c = u < 0.15 && hot ? White : colors[u < 0.15 ? 7 : u < 0.4 ? 6 : u < 0.7 ? 5 : 4];
                    painter.Dot(ca * (radius - offset), y + sa * (radius - offset) * ratio, c, k * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }

        private void Bands(double t, bool back)
        {
            if (t < Release)
            {
                double k = Segment(t, 0.02, Release);
                Band(back, 0, 4 + 52 * (1 - k * k), 0.2, 1.5, k * 1.1);
            }
            for (int i = 0; i < 2; i++)
            {
                double k = (t - Release - i * 0.08) / 0.55;
                if (k > 0 && k < 1)
                    Band(back, 0, 5 + (i == 0 ? 72 : 46) * (1 - Pow(1 - k, 3)), 0.2,
                        Max(1, (i == 0 ? 4 : 2.5) * (1 - k)), 1.15 - k, k < 0.15);
            }
            for (int i = 0; i < rise.HaloCount; i++)
            {
                double k = (t - rise.Halos[i]) / 0.6;
                if (k > 0 && k < 1) Band(back, -2 - 72 * (1 - (1 - k) * (1 - k)),
                    (HalfWidth(t) * 1.45 + 4) * (1 - 0.4 * k), 0.3, 1.5, (1 - k) * 1.4, k < 0.12);
            }
        }
    }
}
