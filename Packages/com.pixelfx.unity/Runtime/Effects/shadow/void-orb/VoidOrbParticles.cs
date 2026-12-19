using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/void-orb.js and core/particles.js. See NOTICE.txt.
    internal sealed partial class VoidOrbEffect
    {
        private static double Age(double t, ref PixelFxRandom clock)
        {
            double born = clock.Range(0, Cycle);
            return ((t - born) % Cycle + Cycle) % Cycle;
        }

        private void DrawDust(double t)
        {
            for (int i = 0; i < 14; i++)
            {
                var clock = new PixelFxRandom(seed + 2, i, 911);
                double age = Age(t, ref clock), life = clock.Range(1.6, 2.4);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 2, i);
                double start = rng.Range(-44, 44), u = Pow(age / life, 1.7);
                double angle = PI / 2 + (start < 0 ? -1 : 1) * rng.Range(0.3, 1);
                double endX = Cos(angle) * Radius, endY = CenterY + Sin(angle) * Radius;
                double midX = start * 0.2, midY = -18 - rng.Range(0, 12);
                double x = Square(1 - u) * start + 2 * (1 - u) * u * midX + u * u * endX;
                double y = -Square(1 - u) + 2 * (1 - u) * u * midY + u * u * endY;
                if (age < 0.5) painter.SoftDisc(start, -1.5, 2 + age * 6, colors[3], 0.4 * (1 - age / 0.5), 0);
                painter.Dot(x, y, colors[u > 0.6 ? 7 : u > 0.25 ? 6 : 5], Min(1, age * 4));
                if (u > 0.3) painter.Glow(x, y, 3, colors[5], 0.25);
            }
        }

        private static (double X, double Y, double Radius) MoteAt(double u, double angle, double start, double spin)
        {
            u = Max(0, Min(1, u));
            double k = Pow(u, 1.8), r = Radius + 1 + (start - Radius - 1) * (1 - k);
            double a = angle - spin * (k + 0.5 * u);
            return (Cos(a) * r, CenterY + Sin(a) * r, r);
        }

        private void DrawMotes(double t)
        {
            for (int i = 0; i < 30; i++)
            {
                var clock = new PixelFxRandom(seed, i, 911);
                double age = Age(t, ref clock), life = clock.Range(1.1, 1.8);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                double angle = rng.Range(0, Tau);
                if (Sin(angle) > 0.75) angle = -angle;
                double start = rng.Range(30, 64), spin = rng.Range(1.4, 2.6);
                int pick = (int)rng.Range(0, 5);
                uint ink = pick == 0 ? White : colors[pick == 1 ? 7 : pick == 4 ? 5 : 6];
                var head = MoteAt(age / life, angle, start, spin);
                if (head.Radius < Radius + 3)
                {
                    painter.Dot(head.X, head.Y, White);
                    painter.Glow(head.X, head.Y, 5, colors[6], 0.5);
                    continue;
                }
                var tail = MoteAt((age - 0.05) / life, angle, start, spin);
                double x = (tail.X + head.X) / 2, y = (tail.Y + head.Y) / 2, alpha = Min(1, age * 5);
                painter.Line(tail.X, tail.Y, x, y, colors[4], alpha * 0.8);
                painter.Line(x, y, head.X, head.Y, ink, alpha);
                painter.Glow(head.X, head.Y, 3, ink, 0.3 * alpha);
            }
        }

        private void DrawStreaks(double t)
        {
            for (int i = 0; i < 9; i++)
            {
                var clock = new PixelFxRandom(seed + 1, i, 911);
                double age = Age(t, ref clock);
                if (age >= 0.42) continue;
                var rng = new PixelFxRandom(seed + 1, i);
                double angle = rng.Range(0, Tau);
                if (Sin(angle) > 0.45) angle = -angle;
                double start = rng.Range(56, 74), k = (Exp(3 * (age / 0.42)) - 1) / (Exp(3) - 1);
                double r = start - (start - Radius - 1) * k;
                double length = 2 + 10 * k, dx = Cos(angle), dy = Sin(angle);
                for (double d = 0; d <= length; d += 0.5)
                    painter.Dot(dx * (r + d), CenterY + dy * (r + d),
                        d < 1 ? White : colors[d < length * 0.5 ? 6 : 4], d < length * 0.5 ? 1 : 1.2 - d / length);
                painter.Glow(dx * r, CenterY + dy * r, 4, colors[6], 0.4);
            }
        }
    }
}
