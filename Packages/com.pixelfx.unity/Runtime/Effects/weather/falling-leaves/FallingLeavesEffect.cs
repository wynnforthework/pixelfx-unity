using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/falling-leaves.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class FallingLeavesEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 170;
        internal const double Period = 10;
        private readonly uint[] sky = new uint[Height];
        private readonly float[] haze = new float[Height];
        private readonly System.Collections.Generic.List<(int X, int Y, uint Ink)> litter =
            new System.Collections.Generic.List<(int, int, uint)>(1024);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new FallingLeavesEffect(timeline).Render;

        private FallingLeavesEffect(PixelFxTimeline timeline) : base(timeline)
        {
            uint top = Hex(0x0e0a12), low = Mix(Hex(0x140c14), colors[0], 0.3);
            for (int row = 0; row < Height; row++)
            {
                double k = (row + 0.5) / Height;
                sky[row] = Mix(top, low, k * k);
                haze[row] = (float)(0.32 + 0.1 * k);
            }
            if (full) CacheLitter();
        }

        private void CacheLitter()
        {
            uint[] ground = new uint[colors.Length];
            for (int i = 0; i < colors.Length; i++) ground[i] = Mix(colors[i], colors[i / 6 * 6], 0.12);
            for (int i = 0; i < 64; i++)
            {
                double R(int n) => PixelFxRandom.At(seed, i, n);
                Leaf(-164 + R(91) * 328, -1 + Floor(R(92) * 4) * 2, 3.6 + R(94) * 1.8, (R(95) - 0.5) * 0.7,
                    0.45 + R(96) * 0.25, (int)Floor(R(97) * 3), ground, (int)Floor(R(93) * 3) * 6, 1, true);
            }
        }

        private static double Gust(double t) => 16 * Sin(Tau * t / Period - 1.2) + 5 * Sin(Tau * 3 * t / Period);

        // Integral of |cos|. A leaf drops fastest as it passes the center of its swing.
        private static double Swing(double angle)
        {
            double turns = Floor((angle + PI / 2) / PI);
            return 2 * turns + 1 + Sin(angle - turns * PI);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period;
            if (pass != PixelFxRenderPass.Front)
            {
                for (int row = 0; row < Height; row++)
                for (int x = -OriginX; x < Width - OriginX; x++)
                    painter.BlendPixel(x, row - OriginY, sky[row], haze[row]);
                foreach (var p in litter) painter.Dot(p.X, p.Y, p.Ink);
                Leaves(t, false);
            }
            if (pass != PixelFxRenderPass.Back) Leaves(t, true);
        }

        private void Leaves(double t, bool front)
        {
            int key = unchecked(seed * 19), count = full ? 62 : 28;
            for (int i = 0; i < count; i++)
            {
                var (u, k, m) = Trip(t, Period, key, i, 2, 3);
                int j = Wrap(k, m);
                double R(int n) => PixelFxRandom.At(key, i, j, n);
                bool near = R(1) < 0.35;
                if (near != front) continue;
                double duration = Period / m, flight = duration * 0.72, age = Min(u * duration, flight);
                double rest = u * duration - flight, born = t - u * duration;
                double w = 1.7 + R(2) * 1.2, phase = R(3) * Tau, amplitude = (near ? 14 : 8) + R(4) * 10;
                double x = -180 + R(5) * 340 + 7 * age + Sin(w * age + phase) * amplitude
                    + (Gust(born + age) - Gust(born)) * (near ? 1 : 0.7);
                double size = (near ? 5.8 : 4.2) + R(6) * 1.6;
                int shape = (int)Floor(R(7) * 3), ramp = (int)Floor(R(8) * 3) * 6;
                if (rest > 0)
                {
                    Leaf(x, 0, size, (R(9) - 0.5) * 0.5, 0.42, shape, colors, ramp, 1 - rest / (duration - flight));
                    continue;
                }
                double Path(double a) => 0.45 * a + 0.9 * (Swing(w * a + phase) - Swing(phase)) / w;
                double y = -186 + 187 / Path(flight) * Path(age);
                double tilt = Cos(w * age + phase) * 0.75 + (near ? 0 : 0.3);
                double flip = Cos(R(10) * Tau + age * (R(11) < 0.3 ? 5 : 1.2));
                Leaf(x, y, size, tilt, flip, shape, colors, ramp, 1);
                if (flip <= 0.86) continue;
                double hx = x - Cos(tilt) * size * 0.3, hy = y - Sin(tilt) * size * 0.3 - 1;
                painter.Dot(hx, hy, colors[ramp + 5]);
                if (full) painter.Glow(hx, hy, 5 + size * 0.5, colors[ramp + 4], 0.22 * ((flip - 0.86) / 0.14));
            }
        }

        private static double Outline(double u, double v, int shape)
        {
            if (shape == 1)
            {
                double radius = Sqrt(u * u + (v * 1.1) * (v * 1.1));
                return radius / (0.62 + 0.38 * Pow(Abs(Cos(2.5 * Atan2(v, u))), 1.5));
            }
            if (Abs(u) >= 1) return 9;
            return shape == 0 ? v * v / (0.36 * (1 - u * u) * (1.15 - 0.3 * u)) : v * v / (0.16 * (1 - u * u));
        }

        private void Leaf(double x, double y, double size, double angle, double flip, int shape,
            uint[] ramp, int start, double alpha, bool cache = false)
        {
            bool back = flip < -0.25;
            double squash = 0.35 + 0.65 * Abs(flip), c = Cos(angle), s = Sin(angle), width = size * 0.9, extent = size + 1.5;
            uint dark = back ? Mix(ramp[start + 1], Hex(0x9c8a78), 0.2) : ramp[start + 2];
            uint mid = back ? Mix(ramp[start + 2], Hex(0xc8b49c), 0.22) : ramp[start + 3];
            uint lit = back ? Mix(ramp[start + 3], Hex(0xe0d0b8), 0.22) : ramp[start + 4];
            uint vein = back ? Mix(ramp[start + 2], Hex(0xe8dcc8), 0.5) : ramp[start + 1];
            int right = Min(Width - OriginX - 1, (int)Ceiling(x + extent));
            int bottom = Min(Height - OriginY - 1, (int)Ceiling(y + extent));
            for (int py = Max(-OriginY, (int)Floor(y - extent)); py <= bottom; py++)
            for (int px = Max(-OriginX, (int)Floor(x - extent)); px <= right; px++)
            {
                double dx = px + 0.5 - x, dy = py + 0.5 - y, u = (dx * c + dy * s) / size;
                if (u < -1.25 || u > 1.1) continue;
                double v = (-dx * s + dy * c) / (width * squash), across = Abs(v * width * squash);
                uint ink = ramp[start];
                if (!(u < -0.92 && across < 0.5))
                {
                    double d = Outline(u, v, shape);
                    if (d > 1.32) continue;
                    if (d <= 1) ink = across < 0.45 && u > -0.9 && u < 0.75 ? vein
                        : v < -0.15 ? lit : v < 0.35 ? mid : dark;
                }
                if (cache) litter.Add((px, py, ink));
                else painter.Dot(px, py, ink, alpha);
            }
        }
    }
}
