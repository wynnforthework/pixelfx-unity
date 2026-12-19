using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/power-star.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class PowerStarEffect : PixelFxSampledEffect
    {
        internal const int Width = 88, Height = 84, OriginX = 44, OriginY = 76;
        internal const double Period = 1.6;
        private const double Outer = 11.5;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new PowerStarEffect(timeline).Render;

        private PowerStarEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        private static double Since(double phase, double beat) => ((phase - beat) % 1 + 1) % 1;
        private static double Swell(double u) => 1 - u * 2.5 > 0 ? Exp(-u * 14) : 0;

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            double phase = t / Period, y = -25 - 1.5 * Sin(phase * Tau * 2);
            double first = Since(phase, 0.25), second = Since(phase, 0.75);
            double swell = Swell(first) + Swell(second);
            if (pass != PixelFxRenderPass.Front) DrawRays(phase, y, swell);
            if (pass == PixelFxRenderPass.Back) return;
            double rotation = 0.22 * Sin(phase * Tau), scale = 1 + 0.13 * swell;
            painter.GlowRing(0, y, Outer * scale + 3, 13, colors[4], 0.32 + 0.25 * swell);
            painter.Glow(0, y, 6, colors[6], 0.12 + 0.2 * swell);
            DrawStar(y, rotation, scale);
            if (full)
            {
                // JS hashes the integer part of (beat * 10) for each spark.
                TipSparks(first * Period, 2, y, rotation, scale);
                TipSparks(second * Period, 7, y, rotation, scale);
                Twinkles(t, phase, y);
            }
            double glint = (phase + 0.1) % 0.5 / 0.5;
            if (glint < 0.14) PickupDrawing.Glint(painter, -2 + rotation * 4, y - 6, 3 * Sin(glint / 0.14 * PI), White, 0.5);
        }

        private void TipSparks(double age, int beat, double cy, double rotation, double scale)
        {
            if (age > 0.45) return;
            double travel = (1 - Exp(-4 * age)) / 4, k = 1 - age / 0.45;
            for (int i = 0; i < 5; i++)
            {
                double a = rotation + i * Tau / 5 - PI / 2, speed = 70 + PixelFxRandom.At(i, beat, 3) * 30;
                double ca = Cos(a), sa = Sin(a), vx = ca * speed - sa * 35, vy = sa * speed + ca * 35;
                double x = ca * Outer * scale + vx * travel;
                double y = cy + sa * Outer * scale + 15 * age + (vy - 15) * travel;
                PickupDrawing.Glint(painter, x, y, RoundPixel(2 * k), k > 0.5 ? White : colors[6], 0.45 * k);
            }
        }

        private void Twinkles(double t, double phase, double y)
        {
            int frame = (int)Floor(phase * 24);
            for (int i = 0; i < 18; i++)
            {
                if (PixelFxRandom.At(frame + i * 3, i, seed) > 0.32) continue;
                double a = PixelFxRandom.At(i, 1, seed) * Tau, d = 13 + PixelFxRandom.At(i, 2, seed) * 20;
                double sy = y + Sin(a) * d * 0.85;
                if (sy < -2) painter.Dot(Cos(a) * d, sy, PixelFxRandom.At(frame, i, 5) < 0.5 ? White : colors[6]);
            }
            for (int i = 0; i < 4; i++)
            {
                double age = ((t - (i + 0.3) / 4 * Period) % Period + Period) % Period;
                if (age > 0.3) continue;
                double a = PixelFxRandom.At(i, 7, seed) * Tau, d = 15 + PixelFxRandom.At(i, 8, seed) * 12;
                double k = Sin(age / 0.3 * PI);
                PickupDrawing.Glint(painter, Cos(a) * d, y + Sin(a) * d * 0.85,
                    RoundPixel(2.5 * k), i % 2 != 0 ? colors[6] : White, 0.4 * k);
            }
        }
    }
}
