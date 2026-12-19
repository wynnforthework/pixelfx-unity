using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/cherry-blossoms.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class CherryBlossomsEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 170;
        internal const double Period = 10;
        private const int FloorY = 1;
        private readonly uint[] sky = new uint[Height];
        private readonly float[] skyAlpha = new float[Height];
        private readonly System.Collections.Generic.List<(int X, int Y, uint Ink)> scatter =
            new System.Collections.Generic.List<(int, int, uint)>(512);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CherryBlossomsEffect(timeline).Render;

        private CherryBlossomsEffect(PixelFxTimeline timeline) : base(timeline)
        {
            uint top = Hex(0x0e0a14), low = Mix(Hex(0x1a0e1a), colors[0], 0.4);
            for (int row = 0; row < Height; row++)
            {
                double k = (row + 0.5) / Height;
                sky[row] = Mix(top, low, k * k);
                skyAlpha[row] = (float)(0.3 + 0.12 * k);
            }
            // Cache only the ink of stationary petals, in the original drawing order.
            if (full)
                for (int i = 0; i < 46; i++)
                    Petal(-164 + PixelFxRandom.At(seed, i, 71) * 328,
                        FloorY + Floor(PixelFxRandom.At(seed, i, 72) * 3) * 2, 2.6 + PixelFxRandom.At(seed, i, 73),
                        (PixelFxRandom.At(seed, i, 74) - 0.5) * 1.2, 0.5, true);
        }

        private static double Gust(double t) => 22 * Sin(Tau * t / Period + 0.4) + 7 * Sin(Tau * 2 * t / Period - 1);

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period;
            if (pass != PixelFxRenderPass.Front)
            {
                for (int row = 0; row < Height; row++)
                for (int x = -OriginX; x < Width - OriginX; x++)
                    painter.BlendPixel(x, row - OriginY, sky[row], skyAlpha[row]);
                foreach (var pixel in scatter) painter.Dot(pixel.X, pixel.Y, pixel.Ink);
                Petals(t, false);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                Petals(t, true);
                Blossoms(t);
            }
        }

        private void Petals(double t, bool near)
        {
            int count = near ? 54 : 90, key = unchecked(seed * 7 + (near ? 1 : 0));
            if (!full) count /= 3;
            for (int i = 0; i < count; i++)
            {
                var (u, k, m) = Trip(t, Period, key, i, 1, 2);
                int j = Wrap(k, m);
                double R(int channel) => PixelFxRandom.At(key, i, j, channel);
                double duration = Period / m, flight = duration * 0.84;
                double age = Min(u * duration, flight), rest = u * duration - flight, born = t - u * duration;
                double x0 = -200 + R(1) * 330, vy = (FloorY + (near ? 2 : 0) + 184) / flight, vx = 9 + R(2) * 10;
                double radius = (near ? 3 : 2) + R(3) * 3, phase = (2.2 + R(4) * 2.8) * age + R(5) * Tau;
                double x = x0 + vx * age + (Gust(born + age) - Gust(born)) * (near ? 1 : 0.6) + radius * Cos(phase);
                double y = -184 + vy * age + radius * 0.6 * Sin(phase);
                double length = (near ? 3.6 : 2.6) + R(6) * 1.1;
                if (rest > 0)
                {
                    double fade = 1 - rest / (duration - flight);
                    if (fade > 0.15) Petal(x, y, length * (0.35 + 0.65 * fade), (R(7) - 0.5) * 1.2, 0.5);
                    continue;
                }
                double flip = Cos(R(8) * Tau + age * (3 + R(9) * 5));
                Petal(x, y, length, R(10) * Tau + age * (R(11) - 0.5) * 3, flip);
                if (flip > 0.9)
                {
                    painter.Dot(x, y - 1, White);
                    if (full) painter.Glow(x, y, near ? 7 : 5, colors[4], (near ? 0.32 : 0.22) * ((flip - 0.9) / 0.1));
                }
            }
        }

        private void Petal(double x, double y, double length, double angle, double flip, bool cache = false)
        {
            double squash = 0.3 + 0.7 * Abs(flip), c = Cos(angle), s = Sin(angle), extent = length + 1;
            int face = flip < -0.2 ? 1 : 2;
            uint tip = colors[flip < -0.2 ? 3 : 5];
            for (int py = Max(-OriginY, (int)Floor(y - extent)); py <= Min(Height - OriginY - 1, (int)Ceiling(y + extent)); py++)
            for (int px = Max(-OriginX, (int)Floor(x - extent)); px <= Min(Width - OriginX - 1, (int)Ceiling(x + extent)); px++)
            {
                double dx = px + 0.5 - x, dy = py + 0.5 - y, u = (dx * c + dy * s) / length;
                if (Abs(u) > 1) continue;
                double v = (-dx * s + dy * c) / (length * squash);
                double half = 0.55 * Sqrt(1 - u * u) * (1 + 0.35 * u);
                if (Abs(v) > half || u > 0.7 && Abs(v) < 0.12) continue;
                uint ink = u > 0.45 && v < 0.1 ? tip : colors[face + (u < -0.45 ? 0 : v < 0 ? 2 : 1)];
                if (cache) scatter.Add((px, py, ink));
                else painter.Dot(px, py, ink);
            }
        }

        private void Blossoms(double t)
        {
            int key = unchecked(seed * 31);
            for (int i = 0; i < 7; i++)
            {
                double u = Trip(t, Period, key, i, 1, 1).Progress;
                if (u > 0.9) continue;
                double R(int channel) => PixelFxRandom.At(key, i, channel);
                double y = -190 + (FloorY + 2 + 190) * Min(1, u / 0.9), born = t - u * Period;
                double x = -190 + R(1) * 330 + 14 * u * Period * 0.1 + (Gust(t) - Gust(born)) + 6 * Sin(u * Tau * 2 + R(2) * 6);
                double rotation = R(3) * Tau + u * Period * (R(4) - 0.5) * 2, radius = 3.6 + R(5) * 1.2;
                for (int p = 0; p < 5; p++)
                {
                    double angle = rotation + p * Tau / 5;
                    Petal(x + Cos(angle) * radius * 0.75, y + Sin(angle) * radius * 0.75, radius * 0.7, angle, 1);
                }
                painter.Dot(x, y, Hex(0xffe08a));
                if (full) painter.Glow(x, y, 8, colors[4], 0.2);
            }
        }
    }
}
