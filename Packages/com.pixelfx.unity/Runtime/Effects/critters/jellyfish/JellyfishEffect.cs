using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/jellyfish.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class JellyfishEffect : CritterEffect
    {
        internal const int Width = 96, Height = 120, OriginX = 48, OriginY = 38;
        internal const double Period = 3.2;
        private const double Beat = Period / 2;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new JellyfishEffect(timeline).Render;

        private JellyfishEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            var b = new Bell(t);
            if (full) Specks(t);
            for (int i = 0; i < 2; i++) Pulse(t, i);
            Tentacles(t, b, true);
            Arms(t, b, true);
            DrawBell(b, t);
            Arms(t, b, false);
            Tentacles(t, b, false);
            if (full) Bubbles(t);
            painter.Glow(b.x, b.y + 6, 58, colors[3], 0.14);
        }

        private void Specks(double t)
        {
            int key = unchecked(seed * 5 + 1);
            for (int i = 0; i < 16; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing);
                var r = new PixelFxRandom(key, i);
                double x = r.Range(-42, 42) + Sin(age * 0.8 + r.Range(0, 6)) * 3;
                double y = r.Range(-34, 66) + age * r.Range(1, 4), tw = Sin(age * 2.2 + r.Range(0, 6));
                double alpha = Min(1, Min(age * 2, (Period - age) * 2)) * (0.35 + 0.35 * tw);
                painter.Dot(x, y, colors[tw > 0.8 ? 10 : 3], alpha);
            }
        }

        private void Pulse(double t, int beat)
        {
            double age = Wrap(t - beat * Beat - 0.05, Period);
            if (age > 0.9) return;
            var start = new Bell(beat * Beat + 0.05);
            double ease = Cubic(age / 0.9), k = 1 - age / 0.9;
            double cy = start.y + 3 + 14 * ease, rx = start.width * 0.32 + 9 * ease, ry = 1.5 + 2.5 * ease;
            for (int i = 0; i < 8; i++)
            {
                double a = i / 8.0 * Tau + ease * 0.8;
                painter.Glow(start.x + Cos(a) * rx, cy + Sin(a) * ry, 5 + 3 * ease, colors[5], 0.14 * k);
            }
            if (!full) return;
            for (int i = 0; i < 7; i++)
            {
                if (k < 0.15 && i % 2 != 0) continue;
                double a = i / 7.0 * Tau + ease * 2.4 + beat;
                double x = start.x + Cos(a) * rx * 1.05, y = cy + Sin(a) * ry * 1.4 - Cos(a * 2) * 0.6;
                painter.Dot(x, y, colors[Sin(a) > 0 ? 11 : 10], Min(1, k * 2.5));
                painter.Glow(x, y, 3, colors[10], 0.3 * k);
            }
            for (int i = 0; i < 4; i++)
            {
                var r = new PixelFxRandom(seed, beat, i, 13);
                double life = r.Range(1.4, 2.2), elapsed = Wrap(t - beat * Beat - 0.08 - i * 0.04, Period);
                if (elapsed > life) continue;
                double radius = r.Range(0.6, 1.5), side = r.Range(0, 1) < 0.5 ? -1 : 1;
                double x = start.x + side * (start.width * 0.4 + r.Range(0, 4) + elapsed * r.Range(4, 10));
                double y = start.y + 2 - (14 + 10 * radius) * elapsed + 6 * Exp(-elapsed * 4);
                if (y < -33) continue;
                double alpha = Min(Min(1, elapsed * 6), Min((life - elapsed) * 3, (y + 33) / 6));
                CritterBubble.Draw(painter, x + Sin(elapsed * 5 + i) * 0.8, y, radius,
                    colors[11], colors[11], colors[10], colors[9], alpha);
            }
        }

        private void Bubbles(double t)
        {
            int key = unchecked(seed * 5 + 2);
            for (int i = 0; i < 7; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1.8, 3);
                var r = new PixelFxRandom(key, i);
                double radius = r.Range(0, 1) < 0.6 ? r.Range(0.6, 1.4) : r.Range(1.6, 2.6);
                double x0 = r.Range(-30, 30), y0 = r.Range(10, 70), speed = 20 + 13 * radius;
                double end = Min(life, (y0 + 30) / speed);
                if (age > end) continue;
                double phase = r.Range(0, Tau);
                double x = x0 + Sin(age * (4 + 2 / radius) + phase) * (0.6 + radius * 0.8);
                CritterBubble.Draw(painter, x, y0 - speed * age, radius, colors[11], colors[11], colors[10],
                    colors[9], Min(1, Min(age * 3, (end - age) * 3)), 0.1 * Sin(age * 9 + phase));
            }
        }
    }
}
