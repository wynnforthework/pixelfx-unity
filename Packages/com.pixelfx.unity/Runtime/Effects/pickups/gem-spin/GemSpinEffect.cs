using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/gem-spin.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class GemSpinEffect : PixelFxSampledEffect
    {
        internal const int Width = 64, Height = 64, OriginX = 32, OriginY = 56;
        internal const double Period = 2.4;
        private const double Radius = 7.5, Crown = 3.2, Pavilion = 9.5, HalfGirdle = 0.45;
        private static readonly PickupGem.Plane[] Facets = Brilliant();
        private readonly PickupGem gem = new PickupGem(Facets, Radius, Crown + HalfGirdle, Pavilion + HalfGirdle);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new GemSpinEffect(timeline).Render;

        private GemSpinEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        private static PickupGem.Plane[] Brilliant()
        {
            var planes = new PickupGem.Plane[49];
            planes[0] = new PickupGem.Plane(0, 1, 0, Crown + HalfGirdle, 0);
            double upper = Atan2(Crown, Radius * 0.5), lower = Atan2(Pavilion, Radius);
            for (int i = 0; i < 16; i++)
            {
                double a = i * PI / 8, x = Cos(a), z = Sin(a);
                bool half = i % 2 != 0;
                double c = half ? Min(1.45, upper + 0.22) : upper, v = half ? lower - 0.1 : lower;
                planes[3 * i + 1] = new PickupGem.Plane(Sin(c) * x, Cos(c), Sin(c) * z,
                    Radius * Sin(c) * (half ? 1.012 : 1) + HalfGirdle * Cos(c), half ? 2 : 1);
                planes[3 * i + 2] = new PickupGem.Plane(x, 0, z, Radius, 3);
                planes[3 * i + 3] = new PickupGem.Plane(Sin(v) * x, -Cos(v), Sin(v) * z,
                    Radius * Sin(v) * (half ? 1.03 : 1) + HalfGirdle * Cos(v), half ? 5 : 4);
            }
            return planes;
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            double phase = t / Period, y = -19 - 1.8 * Sin(phase * Tau), spin = phase * PI;
            if (pass != PixelFxRenderPass.Front)
            {
                double lift = (-y - 19 + 2) / 4;
                PickupDrawing.Shadow(painter, 0, 8 - lift * 1.5, 0.75 - lift * 0.2);
                for (int i = 0; i < 3; i++)
                {
                    double angle = spin * 4 + i * Tau / 3, x = Sin(angle) * 9, k = 0.5 + 0.5 * Cos(angle);
                    if (k < 0.15) continue;
                    painter.Dot(x, 0, colors[k > 0.7 ? 6 : 5], k * 1.2);
                    painter.Dot(x + 1, 0, colors[4], k * 0.8);
                    painter.Dot(x - 1, 0, colors[4], k * 0.6);
                    painter.Glow(x + 0.5, 0, 6, colors[5], 0.3 * k);
                }
            }
            if (pass == PixelFxRenderPass.Back) return;
            painter.GlowRing(0, y - 1, 5, 15, colors[4], 0.34);
            painter.Glow(0, y, 26, colors[3], 0.14);
            gem.Draw(painter, colors, y, spin, 0.22);
            double f = spin * 4 / Tau % 1, flash = Max(0, 1 - Abs(f - 0.5) / 0.08);
            if (flash > 0) PickupDrawing.Glint(painter, -3, y - 3, 3.4 * (1 - (1 - flash) * (1 - flash)), colors[6], 0.45 * flash);
            if (!full) return;
            for (int i = 0; i < 8; i++)
            {
                double age = ((t - i / 8.0 * Period - PixelFxRandom.At(i, seed, 3) * 0.1) % Period + Period) % Period;
                if (age > 0.4) continue;
                double a = PixelFxRandom.At(i, seed, 1) * Tau + i * 2.4, d = 10 + PixelFxRandom.At(i, seed, 2) * 7;
                double k = Sin(age / 0.4 * PI);
                PickupDrawing.Glint(painter, Cos(a) * d, y + Sin(a) * d * 0.8 - age * 6,
                    RoundPixel(2.4 * k * (0.6 + 0.4 * PixelFxRandom.At(i, 9))), i % 3 != 0 ? colors[6] : White, 0.4 * k);
            }
        }
    }
}
