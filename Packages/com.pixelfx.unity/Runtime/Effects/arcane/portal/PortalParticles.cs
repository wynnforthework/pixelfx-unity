using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/portal.js. See NOTICE.txt.
    internal sealed partial class PortalEffect
    {
        private void Well(double phase)
        {
            int key = unchecked(seed * 7 + 5);
            for (int i = 0; i < 18; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(phase * Period, Period, ref timing), life = timing.Range(1.1, 1.8);
                if (age >= life) continue;
                var random = new PixelFxRandom(key, i);
                double q = age / life, a = random.Range(0, Tau) + q * 2.6, rho = 0.92 * (1 - q * q * 0.9);
                double r = Rim(a, phase), x = Cos(a) * rho * r * rx, y = cy + Sin(a) * rho * r * ry;
                double twinkle = Sin(phase * Tau * (int)random.Range(14, 23) + random.Range(0, Tau));
                double alpha = Min(1, q * 6) * (rho > 0.25 ? 1 : rho / 0.25);
                if (twinkle > -0.3)
                    painter.Dot(x, y, rho > 0.6 && twinkle > 0.6 ? White : rho > 0.45 ? colors[6] : colors[5], alpha);
            }
        }

        private void Orbit(double phase)
        {
            for (int i = 0; i < 7; i++)
            {
                double k = (phase * 2 + i / 7.0) % 1, a = (i * 2.39 + seed) % Tau + phase * Tau * 2 + k * 2.5;
                double rho = 1.2 + 0.35 * (i * 0.618 % 1) - 0.3 * (k * k);
                Mote(Cos(a) * rho * rx, cy + Sin(a) * rho * ry, -Sin(a) * rx * 10, Cos(a) * ry * 10,
                    i % 3 != 0 ? colors[6] : White, 0.6, Min(1, Sin(k * PI) * 2.2), 0.3);
            }
        }

        private (double x, double y) At(double a, double rho)
        {
            double extra = Max(0, rho - 1), k = Min(1, rho);
            return (Cos(a) * (k * rx + extra * 21), Min(-1, cy + Sin(a) * (k * ry + extra * 16)));
        }

        private void Infall(double phase)
        {
            int key = unchecked(seed * 7 + 1);
            for (int i = 0; i < 60; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(phase * Period, Period, ref timing), life = timing.Range(0.3, 0.5);
                if (age >= life) continue;
                var random = new PixelFxRandom(key, i);
                double a0 = random.Range(0, Tau), d = random.Range(1.8, 3);
                double spin = random.Range(0.8, 1.8) * (random.Range(0, 1) < 0.8 ? 1 : 0.35);
                double size = random.Range(0.8, 1.5), hue = random.Range(0, 1);
                double q = age / life, a = a0 + spin * q * q, rho = d * (1 - Pow(q, 1.4));
                var (x, y) = At(a, rho);
                if (rho > Rim(a, phase) + 0.06)
                {
                    double next = Min(1, q + 0.015);
                    var (nx, ny) = At(a0 + spin * next * next, d * (1 - Pow(next, 1.4)));
                    Mote(x, y, (nx - x) / (0.015 * life), (ny - y) / (0.015 * life),
                        hue < 0.25 ? White : hue < 0.55 ? colors[6] : hue < 0.8 ? colors[5] : colors[4],
                        hue < 0.8 ? size : size * 1.4, Min(1, q * 5), hue < 0.8 ? 0.4 : 0.15);
                }
                else if (rho > 0.3) painter.Dot(x, y, rho > 0.65 ? colors[6] : colors[5], rho);
            }
            key = unchecked(seed * 7 + 2);
            for (int i = 0; i < 12; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(phase * Period, Period, ref timing), life = timing.Range(0.36, 0.5);
                if (age >= life) continue;
                var random = new PixelFxRandom(key, i);
                double a0 = random.Range(0, Tau), d = random.Range(2.3, 3), spin = random.Range(0.2, 0.5);
                double contact = Sqrt(1 - 1.05 / d), q = age / life, sample = Min(contact, q);
                var (x, y) = At(a0 + spin * sample * sample, d * (1 - sample * sample));
                if (q < contact)
                {
                    double next = q + 0.015;
                    var (nx, ny) = At(a0 + spin * next * next, d * (1 - next * next));
                    Streak(x, y, (nx - x) / (0.015 * life), (ny - y) / (0.015 * life), Min(1, q * 5));
                }
                else
                {
                    double k = 1 - (q - contact) / (1 - contact);
                    if (k > 0.55) painter.Dot(x, y, White);
                    painter.Glow(x, y, 7, colors[6], 0.6 * k * k);
                }
            }
        }

        private void Streak(double x, double y, double vx, double vy, double alpha)
        {
            double speed = Sqrt(vx * vx + vy * vy);
            if (speed == 0) speed = 1;
            double length = Max(1, Min(7, speed / 30));
            for (double d = length; d >= 0; d -= 0.5)
                painter.Dot(x - vx / speed * d, y - vy / speed * d,
                    d < 1 ? White : d < length * 0.5 ? colors[6] : Scale(colors[6], 0.6),
                    (d < length * 0.5 ? 1 : 1.2 - d / length) * alpha);
            painter.Glow(x, y, 4, colors[6], 0.4 * alpha);
        }

        private void Skaters(double phase)
        {
            int key = unchecked(seed * 7 + 3);
            for (int i = 0; i < 14; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(phase * Period, Period, ref timing), life = timing.Range(0.7, 1.1);
                if (age >= life) continue;
                var random = new PixelFxRandom(key, i);
                double x0 = (random.Range(0, 1) < 0.5 ? -1 : 1) * random.Range(22, 50), y0 = -1 - random.Range(0, 1.5);
                double q = age / life, prev = Max(0, q - 0.04), lift = cy + ry + 2;
                double x = x0 * (1 - q * q * q), y = y0 + lift * Smooth(0.55, 1, q);
                double bx = x0 * (1 - prev * prev * prev), by = y0 + lift * Smooth(0.55, 1, q - 0.04);
                bool big = random.Range(0, 1) < 0.3;
                Mote(x, y, (x - bx) * 25, (y - by) * 25, big ? colors[6] : colors[5], big ? 0.9 : 0.6,
                    Min(1, q * 4) * (1 - Smooth(0.85, 1, q)), 0.3);
            }
        }
    }
}
