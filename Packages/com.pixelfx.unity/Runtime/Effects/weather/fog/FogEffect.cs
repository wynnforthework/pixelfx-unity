using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/fog.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class FogEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 170;
        internal const double Period = 12;
        private readonly struct Bank
        {
            internal readonly int Top, Base, Bottom, Warp, Dense, Crest, CrestFrom;
            internal readonly double ScaleX, ScaleY, Opacity;

            internal Bank(int top, int baseline, int bottom, double sx, double sy, double opacity,
                int warp, int dense, int crest, int crestFrom)
            {
                Top = top;
                Base = baseline;
                Bottom = bottom;
                ScaleX = sx;
                ScaleY = sy;
                Opacity = opacity;
                Warp = warp;
                Dense = dense;
                Crest = crest;
                CrestFrom = crestFrom;
            }
        }

        private static readonly Bank[] Banks =
        {
            new Bank(-84, -40, -20, 1.6, 2.2, 0.24, 16, 4, 5, 3),
            new Bank(-62, -24, -2, 1.0667, 2.5, 0.3, 22, 4, 5, 2),
            new Bank(-42, -8, 10, 0.8, 2.8, 0.36, 28, 5, 6, 1),
        };

        private readonly WeatherField[] fields = new WeatherField[3];
        private readonly WeatherField warp, mist;
        private readonly float[] breath = new float[Width];
        private readonly float[] previous = new float[Width], above = new float[Width];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new FogEffect(timeline).Render;

        private FogEffect(PixelFxTimeline timeline) : base(timeline)
        {
            int key = unchecked(seed * 7);
            for (int i = full ? 0 : 1; i < fields.Length; i++)
                fields[i] = new WeatherField(unchecked(key + i), 256, 128, 4, 8, 16, 32);
            warp = new WeatherField(unchecked(key + 11), 256, 128, 4, 8, 16);
            if (full) mist = new WeatherField(unchecked(key + 21), 256, 128, 4, 8, 16, 32);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period;
            if (pass != PixelFxRenderPass.Front)
            {
                if (full) DrawBank(t, 0);
                DrawBank(t, 1);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawBank(t, 2);
                if (full) Streaks(t);
            }
        }

        private void DrawBank(double t, int n)
        {
            var bank = Banks[n];
            var field = fields[n];
            double drift = 256 * t / Period, boil = 128 * t / Period;
            uint crest = Mix(colors[bank.Crest], White, 0.12 + 0.08 * n);
            Array.Clear(previous, 0, Width);
            Array.Clear(above, 0, Width);
            for (int i = 0; i < Width; i++)
                breath[i] = (float)(2 * Sin(Tau * t / Period + (i - OriginX) * 0.006 + n * 1.7));

            int last = Min(bank.Bottom, Height - OriginY - 1);
            for (int row = bank.Top - 2; row <= last; row++)
            {
                double y = row + 0.5;
                double profile = Smooth(bank.Top, bank.Base, y) *
                    (1 - Smooth(bank.Bottom - (bank.Bottom < 10 ? 14 : 4), bank.Bottom + 1, y));
                double w = 0;
                for (int i = 0; i < Width; i++)
                {
                    if ((i & 1) == 0) w = (float)(warp.Sample(i * 0.35 + n * 70, y * 0.5 + boil) - 0.5);
                    int x = i - OriginX;
                    double sample = field.Sample((x + 0.5) * bank.ScaleX + drift + w * bank.Warp,
                        (y + breath[i]) * bank.ScaleY + w * 8);
                    double noise = Unit((sample - 0.5) * 2.6 + 0.5) - 0.5;
                    double density = profile <= 0.01 ? 0 : (profile * 0.72 + noise * 0.95) * (0.6 + 0.5 * profile);

                    // Compare the undithered band with the density two rows above, even across gaps.
                    double earlier = above[i];
                    above[i] = previous[i];
                    previous[i] = (float)density;
                    if (density <= 0.3) continue;
                    double threshold = Bayer(i, row) * 0.06;
                    int band = density > 0.7 + threshold ? 2 : density > 0.5 + threshold ? 1 : 0;
                    int solid = density > 0.7 ? 2 : density > 0.5 ? 1 : 0;
                    if (solid >= bank.CrestFrom && earlier < (solid == 2 ? 0.7 : 0.5))
                    {
                        painter.BlendPixel(x, row, crest, (float)(bank.Opacity * 0.95));
                        painter.Light(x, row, colors[6], 0.07f);
                    }
                    else
                    {
                        painter.BlendPixel(x, row, colors[band == 2 ? bank.Dense : 2 + band],
                            (float)(bank.Opacity * (0.55 + 0.25 * band)));
                        if (band == 2) painter.Light(x, row, colors[5], (float)(0.03 + 0.02 * n));
                    }
                }
            }
        }

        private void Streaks(double t)
        {
            double drift = 256 * t / Period;
            for (int row = -40; row <= 6; row++)
            {
                double y = row + 0.5;
                double envelope = Smooth(-40, -30, y) * (1 - Smooth(-4, 6, y));
                for (int x = -OriginX; x < Width - OriginX; x++)
                {
                    double s = (mist.Sample((x + 0.5) * 0.4 + drift, y * 6.5 + 30) - 0.64) * 3 * envelope;
                    if (s <= 0.05) continue;
                    painter.BlendPixel(x, row, colors[s > 0.35 ? 5 : 4], (float)Min(0.4, s));
                    painter.Light(x, row, colors[5], (float)(s * 0.05));
                }
            }
        }
    }
}
