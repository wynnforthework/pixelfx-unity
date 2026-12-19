using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/crystal-shard.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CrystalShardEffect : PixelFxSampledEffect
    {
        internal const int Width = 64, Height = 76, OriginX = 32, OriginY = 68;
        internal const double Period = 3.2;
        private static readonly PickupGem.Plane[] Facets = BuildShard();
        private readonly PickupGem shard = new PickupGem(Facets, 8, 19, 14);
        private readonly PickupLayer sliver = new PickupLayer(16, 16);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CrystalShardEffect(timeline).Render;

        private CrystalShardEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            double phase = t / Period, sway = Sin(phase * Tau), y = -27 - 1.8 * sway, spin = 0.3 + 0.62 * sway;
            if (pass != PixelFxRenderPass.Front)
            {
                PickupDrawing.Shadow(painter, 0, 6, 0.75);
                PickupDrawing.Pool(painter, 0, 0.5, 20, 3.5, colors[4], 0.3);
                painter.GlowRing(0, y, 7, 20, colors[4], 0.22);
                Splinters(phase, y, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            double pulse = (phase * 2 % 1) * 1.7 - 0.3;
            shard.Draw(painter, colors, y, spin, Tilt, 0.6);
            DrawCracks(spin, y, pulse);
            double inside = (pulse - 0.45) / 0.45;
            painter.Glow(0, y, 10, colors[5], 0.2 * Exp(-inside * inside));
            Splinters(phase, y, false);
            var tip = Project((1.8, 8.4, 0.9), spin, y);
            double flare = Unit(1 - Abs(pulse - 1.05) / 0.18);
            if (flare > 0)
            {
                PickupDrawing.Glint(painter, tip.x, tip.y, 3.5 * flare, White, 0.55 * flare);
                painter.Glow(tip.x, tip.y, 12, colors[5], 0.4 * flare);
            }
            if (!full) return;
            const double half = Period / 2, burst = ((1.05 + 0.3) / 1.7) * half;
            for (int i = 0; i < 7; i++)
            {
                double born = burst + PixelFxRandom.At(i, seed, 1) * 0.12;
                double age = ((t - born) % half + half) % half, life = 0.6 + PixelFxRandom.At(i, seed, 2) * 0.45;
                if (age > life) continue;
                double k = 1 - age / life;
                double x = tip.x + (PixelFxRandom.At(i, seed, 3) - 0.5) * 4 + Sin(age * 5 + i) * 2 * (age / life);
                double py = tip.y - age * (14 + PixelFxRandom.At(i, seed, 4) * 14);
                painter.Dot(x, py, k > 0.6 ? White : colors[k > 0.3 ? 6 : 5]);
                painter.Glow(x + 0.5, py + 0.5, 3, colors[5], 0.35 * k);
            }
        }

        private void Splinters(double phase, double cy, bool back)
        {
            for (int i = 0; i < 3; i++)
            {
                double angle = phase * Tau + i * Tau / 3, s = Sin(angle);
                if ((s < 0) != back) continue;
                double x = Cos(angle) * 15, y = cy + 1 + s * 3.8 - Cos(angle) * 1.5, near = (s + 1) / 2;
                DrawSliver(RoundPixel(x), RoundPixel(y), 3 + 1.6 * near, angle * 2 + i * 1.7, back);
                painter.Glow(x, y, 6 + 3 * near, colors[5], (back ? 0.18 : 0.32) * (0.6 + 0.4 * near));
                if (!back && s > 0.92) PickupDrawing.Glint(painter, x - 1, y - 1, 2.5 * (s - 0.92) / 0.08, White, 0.4);
            }
        }

        private void DrawSliver(int x, int y, double length, double angle, bool far)
        {
            double ca = Cos(angle), sa = Sin(angle);
            sliver.Begin(x - 7, y - 7);
            for (int j = -7; j <= 6; j++)
            for (int i = -7; i <= 6; i++)
            {
                double u = (i + 0.5) * ca + (j + 0.5) * sa, v = -(i + 0.5) * sa + (j + 0.5) * ca;
                if (Abs(u) / length + Abs(v) / (u > 0 ? 1.7 : 1.1) > 1) continue;
                double lit = -(ca * 0.6 + sa * 0.8) * (v < 0 ? -1 : 1);
                sliver[x + i, y + j] = far ? colors[v < 0 ? 4 : 3] : Abs(v) < 0.5 && u < 0 ? White :
                    colors[(v < 0) == (lit > 0) ? 6 : 4];
            }
            sliver.Outline(colors[far ? 1 : 0]);
            sliver.Draw(painter);
        }
    }
}
