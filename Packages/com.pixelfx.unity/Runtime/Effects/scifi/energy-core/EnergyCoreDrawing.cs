using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/energy-core.js and core/math.js. See NOTICE.txt.
    internal sealed partial class EnergyCoreEffect
    {
        private void DrawPlinth(double t, double pulse)
        {
            painter.Shade(-30, -10, 30, 2, metal, static (x, y, h) =>
            {
                double dx = x / 29, dy = (y + 7) / 4, d = dx * dx + dy * dy;
                if (d <= 1) return (h[d > 0.82 ? 0 : y < -8 ? 5 : x < 0 ? 4 : 3], 1.0);
                if (Abs(x) > 29 || y <= -7 || y > 0) return default;
                return (h[Abs(x) > 28 ? 0 : x < -14 ? 3 : x > 14 ? 1 : 2], 1.0);
            });
            for (int i = 0; i < 7; i++)
            {
                int x = -18 + i * 6;
                double k = 0.5 + 0.5 * Cos(Tau * (2 * (t / Period) - i / 7.0));
                painter.Dot(x, -3, k > 0.75 ? White : k > 0.4 ? colors[5] : colors[2]);
                if (k > 0.6) painter.Glow(x, -3, 4, colors[4], 0.3 * k);
            }
            painter.Glow(0, -8, 26, colors[4], 0.25 + 0.3 * pulse);
        }

        private void DrawBars(bool front, double pulse)
        {
            uint lit = !front ? colors[3] : pulse > 0.5 ? colors[6] : colors[5];
            foreach (var bar in Bars)
            {
                if ((bar.Z >= 0) != front) continue;
                int inward = -Sign(bar.X);
                for (int i = -1; i <= 1; i++)
                {
                    uint ink = i == inward ? lit : front && i == 0 ? metal[3] : metal[1];
                    for (int y = Top + 2; y < Bottom; y++) painter.Dot(bar.X + i, y, ink);
                }
            }
        }

        private void DrawHoop(int y, bool front, double pulse)
        {
            const int count = (int)(CageRadius * 8);
            for (int i = 0; i < count; i++)
            {
                double a = i / (double)count * Tau, s = Sin(a);
                if ((s >= 0) != front) continue;
                double x = Cos(a) * CageRadius, row = y + s * 4;
                painter.Dot(x, row, metal[front ? (s > 0.6 ? 4 : 3) : 1]);
                painter.Dot(x, row + 1, front ? metal[1] : metal[0]);
                if (front && s < 0.3) painter.Dot(x, row - 1, pulse > 0.5 ? colors[5] : colors[3]);
            }
        }

        private void DrawCap(double pulse)
        {
            // The upstream shade loop includes the row of pixel centers just below Top.
            painter.Shade(-15, Top - 7, 15, Top + 1, metal, static (x, y, h) =>
            {
                double dx = x / 14.5, dy = (y - Top) / 6.5, d = dx * dx + dy * dy;
                if (d > 1) return default;
                double light = -x * 0.05 - (y - Top) * 0.12;
                return (h[d > 0.8 ? 0 : light > 0.55 ? 5 : light > 0.3 ? 4 : 3], 1.0);
            });
            painter.Dot(0, Top - 7, pulse > 0.4 ? White : colors[5]);
            painter.Glow(0, Top - 7, 5, colors[4], 0.4 + 0.4 * pulse);
        }

        private void DrawOrbits(double t, bool front, double pulse)
        {
            double phase = t / Period, bead = phase * Tau * 3;
            DrawOrbit(17, 1.15, Tau * phase, bead, front, pulse);
            DrawOrbit(19, -0.9, -Tau * 2 * phase + 1, bead, front, pulse);
        }

        private void DrawOrbit(int radius, double tilt, double spin, double bead, bool front, double pulse)
        {
            double ct = Cos(tilt), st = Sin(tilt), cs = Cos(spin), ss = Sin(spin);
            (double X, double Y, double Z) Point(double angle)
            {
                double x = radius * Cos(angle), z = radius * Sin(angle);
                return (x * cs + z * ct * ss, CenterY + z * st, -x * ss + z * ct * cs);
            }

            int count = radius * 9;
            for (int i = 0; i < count; i++)
            {
                double a = i / (double)count * Tau;
                var p = Point(a);
                if ((p.Z >= 0) != front) continue;
                double u = ((a - bead) / Tau % 1 + 1) % 1;
                uint ink = u > 0.9 ? White : !front ? colors[3] : p.Z > 0.5 * radius || pulse > 0.6 ? colors[6] : colors[5];
                painter.Dot(p.X, p.Y, ink);
            }
            if (!front) return;
            var head = Point(bead);
            painter.Glow(head.X, head.Y, 6, colors[5], 0.5);
        }

        private void DrawCore(double t, double pulse)
        {
            double radius = CoreRadius * (1 + 0.14 * pulse);
            center.Shade(-radius - 2, -radius - 2, radius + 2, radius + 2,
                (effect: this, radius, pulse, phase: t / Period), static (x, y, s) =>
                    (s.effect.Plasma(x, y, s.radius, s.pulse, s.phase), 1.0));

            if (filament != null)
            {
                int frame = (int)Floor(t * 15);
                var rng = new PixelFxRandom(seed, frame, 5);
                for (int i = 0; i < 3; i++)
                {
                    double a = i / 3.0 * Tau + frame * 0.7 + rng.Range(-0.4, 0.4);
                    double x = Cos(a) * radius * 0.88, y = CenterY + Sin(a) * radius * 0.88;
                    filament.Build(ref rng, 0, CenterY, x, y, 0.32);
                    for (int j = 1; j < filament.Count; j++)
                    {
                        var start = filament[j - 1];
                        var end = filament[j];
                        painter.Line(start.X, start.Y, end.X, end.Y, colors[6], static (u, ink) => (u < 0.4 ? White : ink, 1.0));
                    }
                    painter.Dot(x, y, White);
                    painter.Glow(x, y, 4, colors[5], 0.4);
                }
            }
            painter.Circle(0, CenterY, 1.8 + pulse * 2, White);
            painter.Dot(-radius * 0.45, CenterY - radius * 0.55, White);
            painter.Dot(-radius * 0.45 + 1, CenterY - radius * 0.55, colors[6]);
        }

        private uint Plasma(double x, double y, double radius, double pulse, double phase)
        {
            double d = Sqrt(x * x + y * y) / radius;
            if (d > 1.1) return 0;
            if (d > 1) return colors[2];
            if (d > 0.9) return y < -radius * 0.3 && x < radius * 0.3 ? colors[6] : colors[4];
            double heat = (1 - d) * (1 - d) + pulse * 0.45;
            if (filament == null) return colors[heat > 0.7 ? 6 : heat > 0.42 ? 5 : heat > 0.2 ? 3 : 2];

            // Two octaves tile around the circumference and across the loop seam.
            double u = Atan2(y, x) / Tau * 6 + phase * 6 + d * 1.5, v = d * 2.2 - phase * 4;
            double noise = (2 * TileNoise(u, v, 6, 4, seed) + TileNoise(u * 2, v * 2, 12, 8, unchecked(seed + 101))) / 3;
            if (Abs(noise) < 0.1 + 0.1 * pulse) return heat > 0.5 ? White : heat > 0.2 ? colors[6] : colors[5];
            return colors[heat > 0.7 ? 6 : heat > 0.42 ? 5 : heat > 0.2 ? 3 : noise > 0 ? 2 : 1];
        }

        private static double TileNoise(double x, double y, int width, int height, int seed)
        {
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double fx = x - ix, fy = y - iy;
            double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            int x0 = (ix % width + width) % width, x1 = (x0 + 1) % width;
            int y0 = (iy % height + height) % height, y1 = (y0 + 1) % height;
            double a = PixelFxRandom.At(x0, y0, seed), b = PixelFxRandom.At(x1, y0, seed);
            double c = PixelFxRandom.At(x0, y1, seed), d = PixelFxRandom.At(x1, y1, seed);
            double top = a + (b - a) * u, bottom = c + (d - c) * u;
            return (top + (bottom - top) * v) * 2 - 1;
        }
    }
}
