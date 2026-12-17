using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 impacts/impact-frame.js. See NOTICE.txt.
    internal sealed class ImpactFrameEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 90;
        internal const float Duration = 0.3f;
        internal const int DefaultLines = 64, MaxLines = 128;
        private const double Tau = 2 * PI;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint ink, paper;
        private readonly Ray[] rays;
        private readonly int count;
        private readonly double slotWidth;
        private readonly (int X, int Y)[] jitter = new (int, int)[2];
        private readonly double[] phases = new double[4];

        private readonly struct Ray
        {
            internal readonly double Angle, Inner, Width;

            internal Ray(ref PixelFxRandom random, int slot, int count)
            {
                bool thick = random.Range(0, 1) < 0.18;
                Angle = (slot + random.Range(0.1, 0.9)) / count * Tau;
                Inner = thick ? random.Range(30, 48) : random.Range(18, 70);
                Width = thick ? random.Range(5, 8) : random.Range(1.2, 3.6);
            }
        }

        // The quarter canvas plus the maximum two-pixel horizontal and one-pixel
        // vertical jitter covers every sample. Reflect it for the other quadrants.
        private const int Columns = OriginX + 2;
        private static readonly (double Radius, double Angle)[] Polar = BuildPolar();

        private static (double, double)[] BuildPolar()
        {
            var result = new (double, double)[Columns * (OriginY + 1)];
            for (int i = 0; i < result.Length; i++)
            {
                double x = i % Columns + 0.5, y = (i / Columns + 0.5) * 1.35;
                result[i] = (Sqrt(x * x + y * y), Atan2(y, x));
            }
            return result;
        }

        private ImpactFrameEffect(PixelFxSettings settings)
        {
            ink = Hex(PixelFxLibrary.Pack(settings.palette[0]));
            paper = Hex(PixelFxLibrary.Pack(settings.palette[1]));
            count = settings.lines;
            slotWidth = Tau / count;
            var random = new PixelFxRandom(settings.seed);
            // The two bursts alternate, including during the pull-out.
            rays = new Ray[2 * count];
            for (int i = 0; i < rays.Length; i++) rays[i] = new Ray(ref random, i % count, count);
            for (int i = 0; i < jitter.Length; i++)
                jitter[i] = ((int)Floor(random.Range(-2, 2) + 0.5), (int)Floor(random.Range(-1, 1) + 0.5));
            for (int i = 0; i < phases.Length; i++) phases[i] = random.Range(0, Tau);
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new ImpactFrameEffect(timeline.Settings);
            return (pixels, _, time, _) => effect.Render(pixels, time);
        }

        private void Render(byte[] pixels, double time)
        {
            int frame = (int)Floor(time * 30 + 1e-6);
            if ((uint)frame >= 8)
            {
                Array.Clear(pixels, 0, pixels.Length);
                return;
            }

            bool opaque = frame < 4, inverted = frame == 2 || frame == 3;
            uint line = inverted ? paper : ink, background = inverted ? ink : paper;
            var offset = opaque ? jitter[frame % 2] : default;
            double reach = opaque ? 0 : Pow((frame - 3) / 4.5, 1.5) * 150;
            double thin = opaque ? 1 : 1 - (frame - 3) / 5.5;
            int first = frame % 2 * count;
            painter.Clear();
            for (int y = -OriginY; y < Height - OriginY; y++)
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                int dx = x - offset.X, dy = y - offset.Y;
                int ax = dx < 0 ? -dx - 1 : dx, ay = dy < 0 ? -dy - 1 : dy;
                if (opaque && ax < 28 && ay < 26)
                {
                    double cx = dx + 0.5, cy = (dy + 0.5) * 1.1;
                    double radius = Sqrt(cx * cx + cy * cy);
                    if (radius < Core(Atan2(cy, cx), frame))
                    {
                        painter.Dot(x, y, radius < 4 + frame ? background : line);
                        continue;
                    }
                }
                var sample = Polar[ay * Columns + ax];
                double angle = dx < 0 ? PI - sample.Angle : sample.Angle;
                if (dy < 0) angle = Tau - angle;
                bool hit = OnRay(first, sample.Radius, angle, reach, thin);
                if (opaque) painter.Dot(x, y, hit ? line : background);
                else if (hit) painter.Dot(x, y, paper);
            }
            painter.Composite(pixels, true, false);
        }

        private bool OnRay(int first, double radius, double angle, double reach, double thin)
        {
            if (radius <= 18 + reach) return false;
            int slot = (int)(angle / slotWidth);
            for (int k = -1; k <= 1; k++)
            {
                ref readonly var ray = ref rays[first + (slot + k + count) % count];
                double distance = radius - (ray.Inner + reach);
                if (distance <= 0) continue;
                double delta = Abs(angle - ray.Angle);
                if (delta > PI) delta = Tau - delta;
                double halfWidth = ray.Width * Min(1, distance / 40) * thin;
                if (delta * radius < Max(0.5, halfWidth)) return true;
            }
            return false;
        }

        private double Core(double angle, int frame)
        {
            double phase = phases[frame];
            double spikes = 10 + 6 * Abs(Sin(angle * 5 + phase)) + 4 * Abs(Sin(angle * 11 + phase * 2.7))
                + 2 * Sin(angle * 23 + phase);
            return spikes * (frame == 0 ? 0.85 : 1 + frame * 0.08);
        }
    }
}
