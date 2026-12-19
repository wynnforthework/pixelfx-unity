using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/soul-drain.js and core/particles.js. See NOTICE.txt.
    internal sealed partial class SoulDrainEffect
    {
        private readonly struct Streamline
        {
            internal readonly double X, Y;
            private readonly double x1, y1, x2, y2;

            internal Streamline(int index)
            {
                X = 96 + PixelFxRandom.At(index, 1) * 64;
                Y = -88 + PixelFxRandom.At(index, 2) * 72;
                x1 = X * 0.55;
                y1 = Y + (PixelFxRandom.At(index, 3) - 0.5) * 50;
                x2 = 22 + PixelFxRandom.At(index, 4) * 14;
                y2 = VesselY + (Y - VesselY) * 0.25;
            }

            internal (double X, double Y) Along(double u)
            {
                double v = 1 - u, a = v * v * v, b = 3 * v * v * u, c = 3 * v * u * u, d = u * u * u;
                return (a * X + b * x1 + c * x2, a * Y + b * y1 + c * y2 + d * (VesselY - Y) + d * Y);
            }
        }

        // The eleven paths and four arrivals are fixed. Only haze and streaks use the variant seed.
        private static Streamline[] BuildLines()
        {
            var lines = new Streamline[11];
            for (int i = 0; i < lines.Length; i++) lines[i] = new Streamline(i);
            return lines;
        }

        private static (double Born, int Line)[] BuildSouls()
        {
            var souls = new (double, int)[4];
            for (int j = 0; j < souls.Length; j++)
                souls[j] = ((j + 0.15 + PixelFxRandom.At(j, 7) * 0.5) * (Cycle / souls.Length),
                    (int)(PixelFxRandom.At(j, 8) * Lines.Length));
            return souls;
        }

        private void DrawFunnel(double t)
        {
            for (int i = 0; i < Lines.Length; i++)
            {
                var line = Lines[i];
                double phase = Wrap(t + i * 0.37) / Cycle;
                var previous = line.Along(0);
                for (double u = 0; u <= 1.0001; u += 0.01)
                {
                    var point = line.Along(u);
                    double dash = ((u * 5 - phase * 10 + i * 0.3) % 1 + 1) % 1;
                    if (u > 0)
                        painter.Line(previous.X, previous.Y, point.X, point.Y, colors[u > 0.6 ? 3 : 2], 0.4 + 0.6 * u);
                    if (dash < 0.18) painter.Dot(point.X, point.Y, colors[u > 0.7 ? 7 : u > 0.35 ? 6 : 5]);
                    previous = point;
                }
            }
            painter.Glow(10, VesselY, 40, colors[4], 0.22);
        }

        private void DrawParticles(double t)
        {
            for (int i = 0; i < 10; i++)
            {
                var clock = new PixelFxRandom(seed, i, 911);
                double age = Wrap(t - clock.Range(0, Cycle)), life = clock.Range(0.8, 1.3);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                double x = rng.Range(100, 150), y = rng.Range(-80, -20) - age * 18, fade = 1 - age / life;
                painter.Dot(x, y, soul[2], fade * 0.8);
                painter.Glow(x, y, 4, soul[1], 0.2 * fade);
            }
            for (int i = 0; i < 22; i++)
            {
                var clock = new PixelFxRandom(seed + 1, i, 911);
                double age = Wrap(t - clock.Range(0, Cycle)), life = clock.Range(0.4, 0.7);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 1, i);
                var line = Lines[(int)rng.Range(0, Lines.Length)];
                double start = rng.Range(0.15, 0.5);
                var head = line.Along(start + (1 - start) * Pow(age / life, 2.2));
                var tail = line.Along(start + (1 - start) * Pow(Max(0, age - 0.06) / life, 2.2));
                painter.Line(tail.X, tail.Y, head.X, head.Y, colors,
                    static (v, palette) => (v > 0.7 ? White : palette[v > 0.35 ? 6 : 4], 1.0));
                painter.Glow(head.X, head.Y, 4, colors[6], 0.35);
            }
        }

        private void DrawSoul(Streamline line, double t, double age, int index)
        {
            double u = Pow(age / Travel, 1.8);
            var (x, y) = line.Along(u);
            if (age < 0.18)
            {
                double k = 1 - age / 0.18;
                Ring(line.X, line.Y, 3 + 9 * (1 - k), 1, soul[k > 0.5 ? 2 : 1]);
                painter.Glow(line.X, line.Y, 12, soul[1], 0.5 * k);
            }
            for (int k = 14; k >= 1; k--)
            {
                var point = line.Along(Pow(Max(0, age - k * 0.03) / Travel, 1.8));
                double wave = Sin(t * 12 + k * 0.8 + index) * k * 0.16;
                uint ink = k < 4 ? soul[2] : k < 9 ? soul[1] : colors[5];
                painter.SoftDisc(point.X, point.Y + wave, Max(0.5, 2.6 - k * 0.17), ink, 0.75 * (1 - k / 15.0), 0);
            }

            double near = Max(0, Min(1, (u - 0.82) / (1 - 0.82)));
            near = near * near * (3 - 2 * near);
            double radius = 3.4 - near * 1.6;
            painter.Circle(x, y, radius + 0.8, soul[1]);
            painter.Circle(x, y, radius, soul[2]);
            painter.Dot(x - 1, y - 2, soul[3]);
            painter.Dot(x - 2, y - 1, soul[3]);
            if (near < 0.5)
            {
                painter.Dot(x - 1.5, y, soul[0]);
                painter.Dot(x + 1.5, y, soul[0]);
                painter.Dot(x, y + 1.6, soul[0]);
                painter.Dot(x, y + 2.4, soul[0]);
            }
            painter.Glow(x, y, 10, soul[1], 0.5);
        }
    }
}
