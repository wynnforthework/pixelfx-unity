using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/mana-burst.js and arcane/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ManaBurstEffect : ArcaneEffect
    {
        internal const int Width = 208, Height = 150, OriginX = 104, OriginY = 124;
        internal const double Period = 1.8;
        private const double Gather = 0.22;
        private const int CenterY = -28;
        private readonly Simulation simulation;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ManaBurstEffect(timeline).Render;

        private ManaBurstEffect(PixelFxTimeline timeline) : base(timeline, false)
        {
            simulation = new Simulation(seed, colors, full);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            simulation.Advance(seconds);
            double t = simulation.Time;
            if (pass != PixelFxRenderPass.Front)
            {
                double k = t < Gather ? 0.4 * (t / Gather) : Max(0, 1 - (t - Gather) / 1.1);
                if (k > 0) painter.Glow(0, -1, 50, colors[4], 0.3 * k);
            }
            if (pass == PixelFxRenderPass.Back) return;
            if (t < Gather) Charge(t);
            else
            {
                Release((t - Gather) / 0.6);
                Symbols(t);
            }
            simulation.Draw(painter);
        }

        private static double Ease(double t) => 1 - Pow(1 - t, 3);

        private void Charge(double t)
        {
            double k = t / Gather, radius = 1 + 3.5 * k * k;
            painter.Circle(0, CenterY, radius + 1.2, colors[4]);
            painter.Circle(0, CenterY, radius, colors[6]);
            painter.Circle(0, CenterY, radius * 0.5, White);
            painter.Glow(0, CenterY, 10 + 20 * k, colors[5], 0.4 + 0.4 * k);
            double q = Unit((t - Gather * 0.35) / (Gather * 0.65));
            if (q > 0 && q < 1) Ring(0, CenterY, radius + 2 + 16 * (1 - Ease(q)), 1, q > 0.6 ? White : colors[6], 1 - q * 0.5);
        }

        private void Release(double q)
        {
            if (q >= 1) return;
            double e = Ease(q);
            if (q < 0.12)
            {
                painter.Circle(0, CenterY, 12 * (1 - q / 0.12) + 2, colors[5]);
                painter.Circle(0, CenterY, 12 * (1 - q / 0.12), White);
            }
            if (q < 0.32)
                ExplosionDrawing.Flare(painter, 0, CenterY, 30 * (1 - q / 0.32) + 4, 1 - q / 0.32, colors[6], colors[5]);
            double outer = 4 + 62 * e;
            Wave(outer, Max(1, 5 * (1 - q)), q < 0.2 ? White : colors[6], 1.2 - q, outer);
            Wave(2 + 38 * Ease(Min(1, q * 1.4)), Max(1, 2 * (1 - q)), colors[5], 1 - q, 40);
            painter.Glow(0, CenterY, 60 * (0.4 + 0.6 * e), colors[5], 0.9 * (1 - q));
        }

        // The inner ring tests floor contact at its final radius, even while expanding.
        private void Wave(double radius, double thickness, uint ink, double alpha, double clipRadius)
        {
            double inner = Max(0, radius - thickness);
            painter.Shade(-radius, CenterY - radius, radius, CenterY + radius,
                (outer: radius * radius, inner: inner * inner, clipRadius, ink, alpha), static (x, y, s) =>
                {
                    double dy = y - CenterY, d = x * x + dy * dy;
                    if (d > s.outer || d < s.inner || CenterY + Sin(Atan2(dy, x)) * s.clipRadius > 0) return (0u, 0.0);
                    return (s.ink, s.alpha);
                });
        }

        private void Symbols(double t)
        {
            var runes = simulation.Runes;
            for (int i = 0; i < runes.Length; i++)
            {
                ref var rune = ref runes[i];
                if (rune.Burst > 0) continue;
                double left = rune.Pop - t, y = rune.Y + Sin(t * 9 + rune.Phase) * 0.6;
                bool hot = t - Gather < 0.08 || left < 0.06;
                ArcaneSigils.Draw(painter, i, rune.X, y, hot ? White : colors[6], hot ? colors[4] : colors[3]);
                painter.Glow(rune.X, y, 10, colors[5], hot ? 0.7 : 0.35);
                if (left < 0.06)
                    ExplosionDrawing.Sparkle(painter, rune.X, y, 3 + 4 * (1 - left / 0.06), colors[6], colors[5], 0.5);
            }
            // Adjacent pops are 65 ms apart with <50 ms jitter, so array order is also burst order.
            foreach (var rune in runes)
            {
                if (rune.Burst <= 0) break;
                double k = (t - rune.Burst) / 0.32;
                if (k >= 1) continue;
                if (k < 0.35)
                    ExplosionDrawing.Flare(painter, rune.X, rune.Y, 11 * (1 - k / 0.35) + 2, 1 - k / 0.35, colors[6], colors[5]);
                Ring(rune.X, rune.Y, 2 + 11 * Ease(k), Max(1, 2 * (1 - k)), k < 0.3 ? White : colors[6], 1.15 - k);
            }
        }
    }
}
