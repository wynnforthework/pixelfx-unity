using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/blizzard.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BlizzardEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 170;
        internal const double Period = 8;
        private readonly WeatherField far, near, drift;
        private readonly float[] gust = new float[Width];
        private readonly float[] wave = new float[Width];
        private readonly float[] crest = new float[Width];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BlizzardEffect(timeline).Render;

        private BlizzardEffect(PixelFxTimeline timeline) : base(timeline)
        {
            far = new WeatherField(unchecked(seed * 3 + 7), 256, 128, 4, 8, 16, 32);
            near = new WeatherField(unchecked(seed * 3 + 8), 256, 128, 4, 8, 16, 32);
            if (full) drift = new WeatherField(unchecked(seed * 5 + 1), 256, 128, 4, 8, 16, 32);
            for (int i = 0; i < Width; i++) crest[i] = (float)Bank(i - OriginX + 0.5);
        }

        private static double Bank(double x) => -2 + 1.2 * Sin(x * 0.05 + 2) + 0.8 * Sin(x * 0.15 + 1);

        private static double Gust(double x, double t) =>
            0.5 + 0.5 * Sin(Tau * ((x + OriginX) / 400 - 2 * t / Period) + 0.8);

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period;
            for (int i = 0; i < Width; i++) gust[i] = (float)Gust(i - OriginX + 0.5, t);
            if (pass != PixelFxRenderPass.Front)
            {
                Sheets(t, false);
                if (full) Streaks(t, 0, 240, 3, 2, 4, 10, 40, 3, 4, 5);
                Streaks(t, 1, full ? 130 : 48, 4, 5, 8, 20, 60, 4, 5, 6);
                Ground(t);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                Sheets(t, true);
                Streaks(t, 2, full ? 34 : 16, 6, 10, 16, 30, 70, 4, 6, 7);
            }
        }

        private void Streaks(double t, int layer, int count, int crossings, int minLength, int maxLength,
            int minDrop, int maxDrop, int tail, int body, int head)
        {
            int key = unchecked(seed * 17 + layer);
            bool close = layer == 2;
            for (int i = 0; i < count; i++)
            {
                var (u, k, m) = Trip(t, Period, key, i, crossings, crossings + 1);
                int j = Wrap(k, m);
                double R(int n) => PixelFxRandom.At(key, i, j, n);
                double drop = minDrop + R(3) * (maxDrop - minDrop);
                double x = -190 + 380 * u;
                double y = -178 + R(1) * 182 + drop * u + 3 * Sin(u * Tau * (1 + R(5)) + R(6) * 6);
                if (y > Bank(x) - 1) continue;
                double wind = Gust(x, t);
                if (!close && R(7) > 0.45 + 0.75 * wind) continue;
                double length = (minLength + R(2) * (maxLength - minLength)) * (0.7 + 0.6 * wind);
                double dx = 380 / (Period / m), dy = drop / (Period / m);
                double speed = Sqrt(dx * dx + dy * dy), ux = dx / speed, uy = dy / speed;
                double midX = x - ux * length * 0.45, midY = y - uy * length * 0.45;
                painter.Line(x - ux * length, y - uy * length, midX, midY, colors[tail],
                    static (v, ink) => (ink, 0.3 + 0.7 * v));
                painter.Line(midX, midY, x - ux, y - uy, colors[body]);
                painter.Dot(x, y, wind > 0.6 && close ? White : colors[head]);
                if (close && full) painter.Glow(x, y, 5, colors[5], 0.12 + 0.12 * wind);
            }
        }

        private void Sheets(double t, bool close)
        {
            var field = close ? near : far;
            double shift = 256 * (close ? 3 : 2) * t / Period;
            uint snow = colors[close ? 6 : 5], haze = Mix(colors[2], colors[3], 0.5);
            double scaleY = close ? 4.5 : 3.2, threshold = close ? 0.58 : 0.54;
            for (int i = 0; i < Width; i++)
                wave[i] = (float)(5 * Sin((i - OriginX) * 0.021 - Tau * t / Period + (close ? 2 : 0)));
            for (int row = close ? -110 : -OriginY; row <= 4; row++)
            {
                double y = row + 0.5, fade = close ? Smooth(-110, -40, y) : 1;
                for (int i = 0; i < Width; i++)
                {
                    int x = i - OriginX;
                    double g = gust[i], n = field.Sample(x * 0.16 - shift, (y + wave[i]) * scaleY + 40);
                    double d = (n - threshold) * 2.2 * (0.35 + g) * fade;
                    if (close && d <= 0.02) continue;
                    double alpha = close ? Min(0.5, d) : 0.3 + 0.12 * g + Min(0.42, Max(0, d));
                    painter.BlendPixel(x, row, close || d > 0.08 ? snow : haze, (float)alpha);
                    if (d > 0.05) painter.Light(x, row, colors[5], (float)(d * 0.08));
                }
            }
        }

        private void Ground(double t)
        {
            double shift = 256 * 4 * t / Period;
            for (int row = -14; row < Height - OriginY; row++)
            for (int i = 0; i < Width; i++)
            {
                int x = i - OriginX;
                double y = row + 0.5, depth = y - crest[i];
                if (depth >= 0)
                {
                    painter.Dot(x, row, depth < 1 ? White : depth < 2 ? colors[6] : depth < 4 ? colors[5] : colors[4]);
                    if (depth < 1) painter.Light(x, row, colors[6], 0.1f);
                }
                else if (full)
                {
                    double n = drift.Sample((x + 0.5) * 0.5 - shift, y * 3 + 9);
                    double a = (n - 0.5) * 3 * Smooth(-14, -1, y) * (0.4 + gust[i]);
                    if (a > 0.02) painter.BlendPixel(x, row, colors[6], (float)Min(0.55, a));
                }
            }
            if (!full) return;
            for (int i = 0; i < 40; i++)
            {
                var (u, k, m) = Trip(t, Period, unchecked(seed * 23), i, 8, 10);
                int j = Wrap(k, m);
                double x = -175 + 350 * u;
                double y = Bank(x) - 1 - PixelFxRandom.At(seed, i, j, 1) * 6 * Abs(Sin(u * 9 + i));
                painter.Dot(x, y, PixelFxRandom.At(seed, i, j, 2) < 0.5 ? White : colors[6]);
                painter.Dot(x - 1, y, colors[5]);
            }
        }
    }
}
