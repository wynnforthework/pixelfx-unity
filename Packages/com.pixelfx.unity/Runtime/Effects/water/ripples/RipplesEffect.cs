using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/ripples.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class RipplesEffect : WaterEffect
    {
        internal const int Width = 136, Height = 52, OriginX = 68, OriginY = 30;
        internal const double Period = 2;
        private const double Sy = 0.26, Interval = 0.5;
        private const int Patch = 64;
        private readonly Wave[] waves = new Wave[4];

        private readonly struct Wave
        {
            internal readonly double Age, Radius, Strength, Width;
            internal readonly int Index;

            internal Wave(double t, int offset)
            {
                Age = ((t - offset * Interval) % Period + Period) % Period;
                Index = RoundPixel(((t - Age) % Period + Period) % Period / Interval);
                Radius = 2 + 58 * (1 - Pow(1 - Age / Period, 3));
                Strength = Pow(1 - Age / Period, 1.5) * Min(1, Age / 0.08);
                Width = 3 + Age * 2.2;
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new RipplesEffect(timeline).Render;

        private RipplesEffect(PixelFxTimeline timeline) : base(timeline)
        {
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period;
            for (int i = 0; i < waves.Length; i++) waves[i] = new Wave(t, i);
            if (pass != PixelFxRenderPass.Front)
            {
                Surface();
                Crests(-1);
            }
            if (pass == PixelFxRenderPass.Back) return;
            Crests(1);
            foreach (var wave in waves)
            {
                double a = wave.Age;
                if (a < 0.08)
                {
                    painter.Dot(0, 0, White);
                    painter.Dot(-1, 0, colors[6]);
                    painter.Dot(1, 0, colors[6]);
                    painter.Glow(0, 0, 8, colors[5], 0.5 * (1 - a / 0.08));
                }
                double u = a - 0.04, h = 90 * u - 0.5 * 700 * u * u;
                if (u > 0 && h > 0)
                {
                    painter.Dot(0, -h, White);
                    painter.Dot(0, -h + 1, colors[5]);
                }
            }
            if (full) Glints(t);
            painter.Glow(0, 0, 40, colors[4], 0.14);
            painter.Glow(0, 0, 14, colors[5], 0.12);
        }

        private void Surface()
        {
            for (int row = (int)Floor(-Patch * Sy); row < Patch * Sy; row++)
            for (int col = -Patch; col < Patch; col++)
            {
                double x = col + 0.5, y = row + 0.5, z = y / Sy;
                double scale = Max(Abs(x), Abs(z)), q = Min(Abs(x), Abs(z)) / scale;
                double r = scale * Sqrt(1 + q * q), e = r / Patch;
                if (e > 1) continue;
                double edge = 1 - Smooth(0.6, 1, e);
                painter.BlendPixel(x, y, colors[1], 0.55 * edge);
                if (!full) continue;
                double slope = 0;
                foreach (var wave in waves)
                {
                    double d = r - wave.Radius;
                    if (Abs(d) > 2.2 * wave.Width) continue;
                    double offset = d / wave.Width;
                    slope += wave.Strength * Exp(-(offset * offset)) * -Sin(d * 1.15) * 1.15;
                }
                double face = slope * (-(x * -0.55 + z * -0.84) / Max(1, r));
                if (face > 0.18)
                    painter.BlendPixel(x, y, colors[face > 0.6 ? 5 : 4], Min(0.9, (face - 0.18) * 2.2) * edge);
                else if (face < -0.25)
                    painter.BlendPixel(x, y, colors[0], Min(0.8, (-face - 0.25) * 2) * edge);
            }
        }

        private void Crests(int half)
        {
            foreach (var wave in waves)
            {
                double a = wave.Age, k = wave.Strength;
                Ring(0, 0, wave.Radius, Sy, 0.85 * k, 2, 3 + a * 1.4, half, a < 0.14,
                    half > 0 && a > 0.1 ? k : 0, wave.Index + 1, 0.4 + a * 1.1);
            }
        }

        private void Glints(double t)
        {
            for (int i = 0; i < 10; i++)
            {
                var timing = new PixelFxRandom(seed + 5, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.25, 0.45);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 5, i);
                var wave = waves[(int)rng.Range(0, waves.Length)];
                double angle = rng.Range(0.3, PI - 0.3), k = Sin(PI * age / life) * wave.Strength;
                if (k < 0.15 || wave.Radius < 6) continue;
                double x = Cos(angle) * wave.Radius, y = Sin(angle) * wave.Radius * Sy;
                painter.Dot(x, y, White);
                if (k > 0.5)
                {
                    painter.Dot(x + 1, y, colors[6]);
                    painter.Dot(x - 1, y, colors[6]);
                    painter.Dot(x, y + 1, colors[6]);
                    painter.Dot(x, y - 1, colors[6]);
                }
                painter.Glow(x, y, 5, colors[5], 0.4 * k);
            }
        }
    }
}
