using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/loot-beam.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class LootBeamEffect : PixelFxSampledEffect
    {
        internal const int Width = 96, Height = 176, OriginX = 48, OriginY = 162;
        internal const double Period = 2.4;
        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new LootBeamEffect(timeline).Render;

        private LootBeamEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            BuildSword();
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            double phase = t / Period;
            double first = ((phase - 0.08) % 1 + 1) % 1 * Period;
            double second = ((phase - 0.58) % 1 + 1) % 1 * Period;
            if (pass != PixelFxRenderPass.Front)
            {
                FloorLight();
                Ring(first, true);
                Ring(second, true);
                Column(phase, Max(Swell(first), Swell(second)));
            }
            if (pass == PixelFxRenderPass.Back) return;
            DrawSword(phase);
            Ring(first, false);
            Ring(second, false);
            if (full) Motes(t);
        }

        private void FloorLight()
        {
            PickupDrawing.Pool(painter, 0.5, 0, 34, 5, colors[4], 0.14);
            for (int y = -1; y < 6; y++)
            for (int x = -30; x <= 30; x++)
            {
                double dx = x / 30.0, dy = (y + 0.5) / 6, d = dx * dx + dy * dy;
                if (d >= 1) continue;
                double f = 1 - Sqrt(d);
                painter.Light(x, y, colors[5], 0.4 * (f * f));
            }
            for (int x = -16; x <= 16; x++)
            {
                double q = Abs(x) / 16.5, a = 1.35 - q * 1.25;
                painter.Dot(x, 0, q < 0.3 ? White : colors[q < 0.6 ? 6 : 5], a);
                if (q < 0.75) painter.Dot(x, 1, colors[q < 0.3 ? 6 : q < 0.55 ? 5 : 4], a * 0.8);
                if (q < 0.4) painter.Dot(x, 2, colors[4], a * 0.5);
            }
        }

        private void Ring(double age, bool back)
        {
            double k = age / 1.1;
            if (k >= 1) return;
            double r = 3 + 24 * (1 - Pow(1 - k, 3)), thickness = Max(1, 3.2 * (1 - k));
            double alpha = Min(1, 1.25 * (1 - k));
            int count = (int)Ceiling(r * Tau * 1.2);
            for (int i = 0; i < count; i++)
            {
                double angle = i / (double)count * Tau, ca = Cos(angle), sa = Sin(angle);
                if ((sa < 0) != back) continue;
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness;
                    uint c = u < 0.15 ? (k < 0.12 ? White : colors[6]) : colors[u < 0.4 ? 5 : u < 0.7 ? 4 : 2];
                    painter.Dot(0.5 + ca * (r - offset), sa * (r - offset) * 0.2, c, alpha * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
            if (back) return;
            painter.Glow(0.5 - r, -1, 8, colors[5], 0.35 * (1 - k));
            painter.Glow(0.5 + r, -1, 8, colors[5], 0.35 * (1 - k));
        }

        private void Motes(double t)
        {
            for (int i = 0; i < 30; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(1, 2.2);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                bool inner = rng.Range(0, 1) < 0.3;
                int side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                double x0 = inner ? rng.Range(-3, 3) : side * rng.Range(4, 15);
                double speed = rng.Range(22, 52) * (inner ? 1.5 : 1);
                double x = x0 + Sin(age * rng.Range(1.5, 3.5) + rng.Range(0, Tau)) * 1.6;
                double y = -rng.Range(1, 10) - speed * age, k = Min(1, Min(age / 0.25, (life - age) / 0.5));
                if (k <= 0 || y < -BeamHeight) continue;
                if (rng.Range(0, 1) < 0.22)
                {
                    double twinkle = 0.5 + 0.5 * Sin(age * rng.Range(9, 14) + rng.Range(0, Tau));
                    if (twinkle * k > 0.3) PickupDrawing.Glint(painter, x, y, twinkle > 0.75 ? 2 : 1, colors[6], 0.4 * k);
                    continue;
                }
                painter.Dot(x, y, inner ? White : colors[6], k * 1.5);
                painter.Dot(x, y + 1, colors[inner ? 6 : 4], k);
                painter.Dot(x, y + 2, colors[3], k * 0.6);
                painter.Glow(x + 0.5, y + 0.5, 3.5, colors[5], 0.35 * k);
            }
        }
    }
}
