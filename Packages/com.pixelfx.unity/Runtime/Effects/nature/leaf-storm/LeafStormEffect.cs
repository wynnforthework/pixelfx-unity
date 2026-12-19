using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/leaf-storm.js and nature/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class LeafStormEffect : PixelFxSampledEffect
    {
        internal const int Width = 112, Height = 104, OriginX = 56, OriginY = 92;
        internal const double Period = 2.4;
        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new LeafStormEffect(timeline).Render;

        private LeafStormEffect(PixelFxTimeline timeline) : base(timeline, Period, true)
        {
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Front)
            {
                painter.Glow(0, -30, 46, colors[4], 0.12);
                painter.Glow(0, -2, 26, colors[8], 0.12);
                Layer(t, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            PreviewActor(pass);
            Layer(t, false);
        }

        private void Layer(double t, bool back)
        {
            if (full) Swirl(t, seed * 3 + 1, back);
            Wind(t, seed * 5 + 2, back);
            Leaves(t, seed * 7 + 3, back);
        }

        private static double Radius(double y) => 15 + 9 * Unit(-y / 64);

        private void Leaves(double t, int key, bool back)
        {
            for (int i = 0; i < 28; i += full ? 1 : 2)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(1.5, 2.3);
                if (age >= life) continue;
                var rng = new PixelFxRandom(key, i);
                double k = age / life, turns = rng.Range(1.4, 2.2), a = rng.Range(0, Tau) + turns * Tau * k;
                double sn = Sin(a);
                if ((sn > 0) == back) continue;
                double y = -Lerp(1, 64, Pow(k, 0.9)) - rng.Range(0, 6);
                double r = Radius(y) * rng.Range(0.85, 1.15) + Smooth(0.75, 1, k) * 22;
                double x = Cos(a) * r, py = y + sn * r * 0.3, alpha = Min(1, k * 7) * (1 - Smooth(0.85, 1, k));
                double spin = rng.Range(-9, 9) * age + a, flip = age * rng.Range(5, 11);
                int o = 6 + (int)rng.Range(0, 3) * 4;
                NatureLeaf.Draw(painter, x, py, rng.Range(6.5, 9), rng.Range(2.4, 3.3), spin, flip,
                    back ? (colors[o], colors[o], colors[o + 1], colors[o + 2])
                        : (colors[o], colors[o + 1], colors[o + 2], colors[o + 3]), alpha);
                if (!back && Abs(Cos(flip)) > 0.97)
                {
                    painter.Dot(x, py, White);
                    painter.Glow(x, py, 5, colors[o + 3], 0.35 * alpha);
                }
            }
        }

        private void Wind(double t, int key, bool back)
        {
            for (int i = 0; i < 16; i++)
            {
                var rng = new PixelFxRandom(key, i);
                double y0 = -rng.Range(4, 60), r = Radius(y0) * rng.Range(1, 1.25);
                int turns = (int)rng.Range(2, 4);
                double span = rng.Range(1.1, 2.4), head = rng.Range(0, Tau) + Tau * turns * t / Period;
                double rise = rng.Range(-0.18, 0.18);
                for (double s = 0; s <= span; s += 0.45 / r)
                {
                    double a = head - s, sn = Sin(a);
                    if ((sn > 0) == back) continue;
                    double k = s / span, x = Cos(a) * r, y = y0 + sn * r * 0.3 + (a - head) * rise * 4;
                    uint c = back ? colors[k < 0.3 ? 3 : 2] : k < 0.06 ? White : colors[k < 0.15 ? 5 : k < 0.4 ? 4 : 3];
                    if (k < 0.45) painter.Dot(x, y, c);
                    else painter.BlendPixel(x, y, c, 1.6 * (1 - k));
                }
                if (!back && Sin(head) > 0)
                    painter.Glow(Cos(head) * r, y0 + Sin(head) * r * 0.3, 5, colors[4], 0.25);
            }
        }

        private void Swirl(double t, int key, bool back)
        {
            for (int i = 0; i < 14; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(0.6, 1.1);
                if (age >= life) continue;
                var rng = new PixelFxRandom(key, i);
                double k = age / life, a = rng.Range(0, Tau) + rng.Range(6, 9) * age, sn = Sin(a);
                if ((sn > 0) == back) continue;
                double r = rng.Range(10, 22) + k * 8, y = -1 - k * rng.Range(2, 8) + sn * r * 0.25;
                painter.SoftDisc(Cos(a) * r, y, rng.Range(2, 3.5) * (0.6 + k), colors[back ? 2 : 3],
                    (1 - k) * Min(1, k * 6) * 0.3, 0);
            }
            for (int i = 0; i < 6; i++)
            {
                var rng = new PixelFxRandom(key + 9, i);
                double r = rng.Range(12, 24), start = rng.Range(0, Tau) + Tau * 3 * t / Period;
                double span = rng.Range(0.5, 1);
                for (double s = 0; s < span; s += 0.6 / r)
                {
                    double a = start - s;
                    if ((Sin(a) > 0) == back) continue;
                    painter.Dot(Cos(a) * r, 0.5 + r * 0.2 * Sin(a), colors[s < span * 0.4 ? 3 : 2], 1 - s / span);
                }
            }
        }
    }
}
