using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class BlackHoleEffect
    {
        // Upstream cycle() uses a separate random stream for birth time and lifetime.
        private static bool Active(double t, int seed, int i, double min, double max, out double age, out double life)
        {
            var clock = new PixelFxRandom(seed, i, 911);
            double birth = clock.Range(0, Period);
            life = clock.Range(min, max);
            age = ((t - birth) % Period + Period) % Period;
            return age < life;
        }

        private void DrawPebbles(double t)
        {
            int stream = unchecked(seed + 3);
            for (int i = 0; i < 10; i++)
            {
                if (!Active(t, stream, i, 1.6, 2.6, out double age, out double life)) continue;
                var rng = new PixelFxRandom(stream, i);
                double start = rng.Range(-60, 60), u = Pow(age / life, 1.5);
                double tx = (start < 0 ? -1 : 1) * rng.Range(40, 56), ty = CenterY + rng.Range(4, 9);
                painter.Dot(start + (tx - start) * u, -1 + (ty + 1) * u - Sin(PI * u) * 10, stone[u > 0.6 ? 3 : 2]);
                if (age < 0.25) painter.SoftDisc(start, -1.5, 2 + age * 8, stone[2], 0.4 * (1 - age / 0.25), 0);
            }
        }

        private void DrawMotes(double t)
        {
            int stream = unchecked(seed + 7);
            for (int i = 0; i < 40; i++)
            {
                if (!Active(t, stream, i, 0.5, 0.9, out double age, out double life)) continue;
                var rng = new PixelFxRandom(stream, i);
                double start = rng.Range(0, Tau), radius = rng.Range(48, 76);
                double q = Pow(age / life, 1.6), prev = Pow(Max(0, age - 0.09) / life, 1.6);
                double d = Shadow + 2 + (radius - Shadow - 2) * (1 - q), angle = start + 0.9 * q;
                double d0 = Shadow + 2 + (radius - Shadow - 2) * (1 - prev), a0 = start + 0.9 * prev;
                double x = Cos(angle) * d * 1.15, y = CenterY + Sin(angle) * d * 0.75, y0 = CenterY + Sin(a0) * d0 * 0.75;
                if (d < Shadow + 3 || y > -3 || y < -120 || y0 < -120 || Abs(x) > 90) continue;
                int pick = (int)rng.Range(0, 4);
                uint ink = pick == 0 ? White : colors[8 - pick];
                painter.Line(Cos(a0) * d0 * 1.15, y0, x, y, (ink, tail: colors[4], alpha: Min(1, age * 6)),
                    static (u, s) => (u > 0.6 ? s.ink : s.tail, s.alpha));
                painter.Glow(x, y, 3, ink, 0.3);
            }
        }

        private static (double X, double Y, double Z, double Radius) Orbit(double age, double life, double start,
            double radius, double height)
        {
            double k = Max(0, Min(1, age / life));
            double rho = Shadow + 1 + (radius - Shadow - 1) * (1 - Pow(k, 1.5));
            double angle = start + 2.4 * Pow(k, 1.6) * (1 + 1.5 * k);
            double x = Cos(angle) * rho, z = Sin(angle) * rho, y = -z * Inclination + height * (1 - k);
            return (x * CosTilt - y * SinTilt, CenterY + x * SinTilt + y * CosTilt, z, rho);
        }

        private void DrawDebris(double t)
        {
            for (int i = 0; i < 22; i++)
            {
                if (!Active(t, seed, i, 1.4, 2.4, out double age, out double life)) continue;
                var rng = new PixelFxRandom(seed, i);
                double start = rng.Range(0, Tau), radius = rng.Range(58, 80), height = rng.Range(-8, 8);
                bool large = rng.Range(1.6, 2.8) > 2.2;
                var a = Orbit(age, life, start, radius, height);
                double y = a.Y - CenterY, distance = Sqrt(a.X * a.X + y * y);
                if (a.Z > 0 && distance < Shadow + 1) continue;
                if (a.Radius < Shadow + 3)
                {
                    painter.Dot(a.X, a.Y, White);
                    painter.Glow(a.X, a.Y, 6, colors[6], 0.6);
                    continue;
                }

                var b = Orbit(age - 0.04, life, start, radius, height);
                double heat = 1 - Smooth(16, 34, a.Radius);
                if (heat > 0.05)
                {
                    double dx = a.X - b.X, dy = a.Y - b.Y, length = 1 + heat * 7;
                    double speed = Sqrt(dx * dx + dy * dy);
                    if (speed == 0) speed = 1;
                    painter.Line(a.X - dx / speed * length, a.Y - dy / speed * length, a.X, a.Y, colors,
                        static (u, ramp) => (u > 0.7 ? White : ramp[u > 0.35 ? 6 : 4], 1));
                    painter.Glow(a.X, a.Y, 4, colors[6], 0.4 * heat);
                    continue;
                }

                var c = Orbit(age - 0.09, life, start, radius, height);
                var d = Orbit(age - 0.15, life, start, radius, height);
                painter.Dot(b.X, b.Y, colors[3]);
                painter.Dot(c.X, c.Y, colors[3], 0.7);
                painter.Dot(d.X, d.Y, colors[2], 0.5);
                painter.Dot(a.X, a.Y, stone[2]);
                painter.Dot(a.X + 1, a.Y, stone[1]);
                painter.Dot(a.X, a.Y + 1, stone[1]);
                if (large)
                {
                    painter.Dot(a.X + 1, a.Y + 1, stone[0]);
                    painter.Dot(a.X - 1, a.Y, stone[1]);
                    painter.Dot(a.X, a.Y - 1, stone[2]);
                }
                if (distance == 0) distance = 1;
                painter.Dot(a.X + Floor(-a.X / distance * 1.4 + 0.5), a.Y + Floor(-y / distance * 1.4 + 0.5),
                    colors[large ? 6 : 5]);
                painter.Glow(a.X, a.Y, 4, colors[5], 0.15);
            }
        }
    }
}
