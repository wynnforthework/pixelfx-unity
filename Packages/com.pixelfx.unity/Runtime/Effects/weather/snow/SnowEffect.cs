using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/snow.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class SnowEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 170;
        internal const double Period = 12;
        private static readonly (int X, int Y)[] Axis = { (1, 0), (-1, 0), (0, 1), (0, -1) };
        private static readonly (int X, int Y)[] Diagonal = { (1, 1), (-1, -1), (1, -1), (-1, 1) };
        private static readonly (int Count, double Air, int Sway, int Range, int Wind, double Gust)[] Layers =
        {
            (230, 1, 1, 2, 3, 0.4),
            (140, 0.8, 3, 4, 6, 0.7),
            (24, 0.74, 8, 7, 9, 1),
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SnowEffect(timeline).Render;

        private SnowEffect(PixelFxTimeline timeline) : base(timeline)
        {
        }

        private static double Bank(double x) =>
            -3 + 1.6 * Sin(x * 0.045 + 1.3) + 1.1 * Sin(x * 0.12 + 0.4) + 0.6 * Sin(x * 0.31 + 2);

        private static double Gust(double t) => 10 * Sin(Tau * t / Period + 0.6) + 4 * Sin(Tau * 2 * t / Period + 2.1);

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period;
            if (pass != PixelFxRenderPass.Front)
            {
                uint haze = Mix(colors[1], colors[2], 0.4);
                for (int y = -OriginY; y < Height - OriginY; y++)
                {
                    double alpha = 0.26 + 0.22 * Smooth(-170, 0, y + 0.5);
                    for (int x = -OriginX; x < Width - OriginX; x++) painter.BlendPixel(x, y, haze, alpha);
                }
                if (full) Snowfall(t, 0);
                Drift(t);
                Snowfall(t, 1);
            }
            if (pass != PixelFxRenderPass.Back) Snowfall(t, 2);
        }

        private void Snowfall(double t, int layer)
        {
            var plane = Layers[layer];
            int key = unchecked(seed * 13 + layer), min = layer == 0 ? 1 : 2;
            for (int i = 0; i < plane.Count; i += !full && layer == 1 ? 2 : 1)
            {
                var (u, k, m) = Trip(t, Period, key, i, min, min + 1);
                int j = Wrap(k, m);
                double R(int n) => PixelFxRandom.At(key, i, j, n);
                double duration = Period / m, flight = duration * plane.Air, age = Min(u * duration, flight);
                double sway = plane.Sway + R(3) * plane.Range, frequency = 0.25 + R(4) * 0.35, phase = R(5) * Tau;
                double born = t - u * duration, start = -175 + R(2) * 350, wind = Gust(born);
                double XAt(double a) => start + plane.Wind * a + (Gust(born + a) - wind) * plane.Gust
                    + sway * Sin(Tau * frequency * a + phase);
                double x = XAt(age), landing = XAt(flight);
                double end = layer == 0 ? -110 + R(1) * 106 : Bank(landing) - 0.5;
                double y = -176 + (end + 176) * (age / flight), rest = u * duration - flight;
                if (layer == 0)
                {
                    painter.Dot(x, y, colors[R(6) < 0.5 ? 4 : 5], Min(1, (1 - u) * 6));
                    continue;
                }
                if (rest > 0)
                {
                    double fade = 1 - rest / (duration - flight);
                    if (layer == 1) painter.Dot(landing, end, colors[7], fade * 0.9);
                    else
                    {
                        painter.Dot(landing - 1, end, colors[6], fade);
                        painter.Dot(landing, end, White, fade);
                        painter.Dot(landing + 1, end, colors[6], fade);
                        if (full) painter.Glow(landing, end, 5, colors[5], 0.25 * fade);
                    }
                    continue;
                }
                if (layer == 1)
                {
                    bool big = R(6) < 0.3;
                    painter.Dot(x, y, big ? White : colors[7]);
                    if (big)
                    {
                        foreach (var d in Axis) painter.Dot(x + d.X, y + d.Y, colors[5]);
                    }
                    else
                    {
                        painter.Dot(x + 1, y, colors[6]);
                        painter.Dot(x, y + 1, colors[6]);
                        painter.Dot(x + 1, y + 1, colors[5]);
                    }
                    continue;
                }
                int radius = R(6) < 0.4 ? 3 : R(6) < 0.8 ? 4 : 5;
                bool turned = (int)Floor(age * (1.5 + R(7) * 2.5) + R(8) * 2) % 2 != 0;
                Crystal(RoundPixel(x), RoundPixel(y), radius, turned);
            }
        }

        private void Crystal(int x, int y, int radius, bool turned)
        {
            int length = turned ? radius - 1 : radius;
            foreach (var (dx, dy) in turned ? Diagonal : Axis)
            {
                for (int d = 1; d <= length; d++)
                    painter.Dot(x + dx * d, y + dy * d, d == length ? White : colors[6]);
                // The diagonal pose overpaints one arm pixel and the adjacent pixel toward the center.
                int nubs = turned ? (length >= 3 ? 1 : 0) : Max(0, length - 3);
                for (int n = length - 1; n >= length - nubs; n--)
                {
                    int px = x + dx * n, py = y + dy * n;
                    painter.Dot(px + (turned ? 0 : dy), py - (turned ? dy : dx), colors[4]);
                    painter.Dot(px - (turned ? 0 : dy), py + (turned ? 0 : dx), colors[4]);
                }
            }
            foreach (var (dx, dy) in turned ? Axis : Diagonal)
                for (int d = 1; d <= (turned ? 1 : Max(1, length / 2)); d++)
                    painter.Dot(x + dx * d, y + dy * d, colors[d == 1 ? 6 : 5]);
            painter.Dot(x, y, White);
            if (full) painter.Glow(x + 0.5, y + 0.5, radius * 2.5 + 5, colors[5], 0.13);
            painter.Light(x, y, colors[6], 0.4);
        }

        private void Drift(double t)
        {
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                double top = Bank(x + 0.5);
                for (int y = -7; y < Height - OriginY; y++)
                {
                    double d = y + 0.5 - top;
                    if (d < 0) continue;
                    painter.Dot(x, y, d < 1 ? White : colors[d < 2 ? 7 : d < 3.5 ? 6 : d < 6 ? 5 : 4]);
                    if (d < 1) painter.Light(x, y, colors[6], 0.12);
                }
            }
            if (!full) return;
            for (int i = 0; i < 18; i++)
            {
                double x = -156 + PixelFxRandom.At(seed, i, 81) * 312;
                double cycles = 1 + Floor(PixelFxRandom.At(seed, i, 82) * 3);
                double twinkle = Sin(Tau * cycles * t / Period + PixelFxRandom.At(seed, i, 83) * Tau);
                if (twinkle < 0.55) continue;
                double y = Ceiling(Bank(x)) + Floor(PixelFxRandom.At(seed, i, 84) * 3), k = (twinkle - 0.55) / 0.45;
                painter.Dot(x, y, White);
                if (k > 0.5)
                {
                    painter.Dot(x + 1, y, colors[6]);
                    painter.Dot(x - 1, y, colors[6]);
                    painter.Dot(x, y - 1, colors[6]);
                }
                painter.Glow(x + 0.5, y + 0.5, 6, colors[6], 0.35 * k);
            }
        }
    }
}
