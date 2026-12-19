using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/water-jet.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class WaterJetEffect : WaterEffect
    {
        internal const int Width = 188, Height = 80, OriginX = 14, OriginY = 32;
        internal const double Period = 1;
        internal const float DefaultLength = 118, MinLength = 24, MaxLength = Width - OriginX - 54;
        private const double Gravity = 520, Speed = 260;
        private readonly double length;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new WaterJetEffect(timeline).Render;

        private WaterJetEffect(PixelFxTimeline timeline) : base(timeline)
        {
            length = timeline.Settings.waterJetLength;
        }

        private double Drop(double x) => Pow(x / length, 2) * 9;
        private double Thickness(double x) => 2.6 + 5.4 * Pow(x / length, 1.1);

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            double t = seconds % Period, phase = t / Period, a = phase * Tau;
            Stream(phase);
            double flare = 0.85 + 0.15 * Sin(a * 6);
            painter.Circle(0, 0, 4.4 * flare, colors[5]);
            painter.Circle(0, 0, 3.4 * flare, colors[6]);
            painter.Circle(0, 0, 2.2 * flare, White);
            for (double f = 0; f < Tau; f += 0.35)
                painter.Dot(Cos(f + a * 2) * 5.2 * flare, Sin(f + a * 2) * 5.2 * flare, colors[5], 0.6);
            painter.Glow(0, 0, 24, colors[5], 0.6 * flare);
            painter.Glow(0, 0, 8, White, 0.4 * flare);
            for (int k = 0; k < 6; k++)
            {
                double x = length * 0.82 + (k * 13 + phase * Speed) % 78;
                double y = Drop(Min(x, length)) + (x > length ? Pow((x - length) / 60, 2) * 10 : 0) + Sin(k * 2.1) * 1.5;
                if (x < length + 34) Bead(x, y, Speed, 40, k % 3 == 0 ? 3 : 2);
            }
            if (full)
            {
                Spray(t);
                Mist(t);
            }
            for (int x = 0; x < length; x += 10)
                painter.Glow(x, Drop(x), 14 + x * 0.1, colors[4], 0.26 * (1 - x / length * 0.5));
            painter.Glow(length * 0.9, Drop(length * 0.9), 26, colors[5], 0.22);
        }

        private void Stream(double phase)
        {
            for (int col = 0; col + 0.5 <= length; col++)
            {
                double x = col + 0.5, u = x / length, center = Drop(x), rough = Smooth(0.25, 1, u);
                double offset = ((x - phase * Speed * 2) % 130 + 130) % 130 - 65;
                double radius = Thickness(x) + Exp(-(offset * offset) / 90) * 1.4 * (1 - u * 0.5);
                double top = radius + Noise(x * 0.18 - phase * 30, 9, seed + 1, 30) * 2.2 * rough;
                double bottom = radius + Noise(x * 0.18 - phase * 30, 3, seed + 1, 30) * 2.2 * rough;
                for (int row = (int)Floor(center - top); row <= Ceiling(center + bottom); row++)
                {
                    double y = row + 0.5, q = (y - center) / Max(0.8, y < center ? top : bottom), aq = Abs(q);
                    if (aq > 1) continue;
                    if (u > 0.55 && Noise(x * 0.12 - phase * 25, (y - center) * 0.25, seed + 2, 25)
                        < -0.9 + 1.6 * Smooth(0.55, 1, u)) continue;
                    double streak = Noise(x * 0.06 - phase * 40, Floor(y - center + 20) * 1.7, seed, 40);
                    int level = aq < 0.2 ? 0 : aq < 0.48 ? 1 : aq < 0.78 ? 2 : 3;
                    if (streak > 0.35) level = Max(0, level - 1);
                    if (q > 0.4) level = Min(3, level + 1);
                    painter.Dot(col, row, level == 0 ? White : colors[7 - level]);
                    if (level == 0) painter.Light(x, y, colors[5], 0.12);
                }
            }
        }

        private void Spray(double t)
        {
            for (int i = 0; i < 70; i++)
            {
                var timing = new PixelFxRandom(seed + 3, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.2, 0.42);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 3, i);
                double f = Sqrt(rng.Range(0, 1)), start = length * (0.3 + 0.7 * f);
                double y0 = Drop(start) + rng.Range(-1, 1) * Thickness(start);
                double vx = rng.Range(150, 270) * (0.55 + 0.45 * f), vy = rng.Range(-1, 1) * 110 * f + rng.Range(-10, 20);
                double x = start + vx * age, y = y0 + vy * age + 0.5 * Gravity * age * age, k = age / life;
                if (x > length + 50 || y > 40 || y < -28 || k > 0.75 && rng.Range(0, 1) < (k - 0.75) * 4) continue;
                if (rng.Range(0, 1) < 0.45) painter.Dot(x, y, k < 0.5 ? White : colors[6]);
                else Bead(x, y, vx, vy + Gravity * age, rng.Range(0, 1) < 0.2 ? 2 : 1);
            }
        }

        private void Mist(double t)
        {
            for (int i = 0; i < 12; i++)
            {
                var timing = new PixelFxRandom(seed + 4, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.7, 1);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 4, i);
                double k = age / life, x = length * rng.Range(0.7, 1) + age * rng.Range(20, 45);
                double y = Drop(Min(x, length)) + rng.Range(-5, 5) + age * rng.Range(4, 14);
                double radius = rng.Range(3, 5) + k * rng.Range(5, 9);
                double alpha = rng.Range(0.1, 0.18) * Min(1, k / 0.15) * Pow(1 - k, 1.5);
                painter.SoftDisc(x, y, radius, colors[6], alpha, 1);
            }
        }
    }
}
