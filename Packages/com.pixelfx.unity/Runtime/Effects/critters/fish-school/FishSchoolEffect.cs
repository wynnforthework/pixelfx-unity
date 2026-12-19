using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/fish-school.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FishSchoolEffect : CritterEffect
    {
        internal const int Width = 136, Height = 80, OriginX = 68, OriginY = 40;
        internal const double Period = 4.8;
        private static readonly (double x, double y, double size, bool back, double phase)[] School =
        {
            (-34, -16, 0.72, true, 0.1), (2, -20, 0.68, true, 0.55), (30, -10, 0.7, true, 0.3),
            (-22, 4, 1, false, 0.8), (12, -4, 1, false, 0.2), (-40, -2, 0.95, false, 0.45), (26, 14, 0.96, false, 0.65)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new FishSchoolEffect(timeline).Render;

        private FishSchoolEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        private static (double x, double y, double dart) Place(int i, double t)
        {
            var fish = School[i];
            double a = t / Period * Tau, age = Wrap(t - i * 0.71 * Period % Period, Period);
            double offset = 0;
            if (i == 4)
            {
                if (age < 0.25) offset = 1 - Pow(1 - age / 0.25, 3);
                else if (age < 1.6) offset = 1 - (1 - Cos(PI * ((age - 0.25) / 1.35))) / 2;
            }
            return (fish.x + 3 * Sin(a + fish.phase * Tau) + 8 * offset, fish.y + 1.8 * Sin(2 * a + fish.phase * 5),
                i == 4 && age < 0.6 ? 1 - age / 0.6 : 0);
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            double phase = t / Period * Tau;
            Shaft(-30 + Sin(phase) * 4, 10);
            Shaft(14 + Sin(phase + 2.1) * 4, 7);
            Shaft(44 + Sin(phase + 4) * 4, 12);
            // The source lists the back row first. Both rows share a single surface.
            for (int i = 0; i < School.Length; i++)
            {
                var f = School[i];
                var (x, y, dart) = Place(i, t);
                Fish(f.size, t, f.phase, dart);
                if (f.back) grid.Recolor(colors[1], static (_, _, ink, _, _, tint) => Mix(ink, tint, 0.42));
                grid.Draw(painter, x, y);
            }
            if (full)
            {
                Bubbles(t);
                Caustics(phase);
            }
            painter.Glow(0, -8, 74, colors[2], 0.2);
            painter.Glow(-6, -18, 40, colors[3], 0.1);
        }

        private void Shaft(double x, double width) =>
            painter.GlowLine(x - 12, -40, x + 8, 40, width, colors[4], 0.05);

        private void Bubbles(double t)
        {
            int key = unchecked(seed * 13 + 1);
            for (int i = 0; i < 9; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1.6, 2.6);
                if (age >= life) continue;
                int index = i % School.Length;
                var pos = Place(index, Wrap(t - age, Period));
                var random = new PixelFxRandom(key, i);
                double radius = random.Range(0.6, 1.6) * School[index].size, phase = random.Range(0, Tau);
                double x = pos.x + 1 + Sin(age * (4 + 2 / radius) + phase) * (0.5 + radius * 0.7);
                double y = pos.y - 1 - (16 + 12 * radius) * age;
                if (y < -38) continue;
                double alpha = Min(Min(1, age * 4), Min((life - age) * 3, (y + 38) / 4));
                CritterBubble.Draw(painter, x, y, radius, colors[6], colors[5], colors[4], colors[3], alpha);
            }
        }

        private void Caustics(double a)
        {
            for (int y = -38; y < 38; y++)
            {
                double sway = 1.9 * Sin(y * 0.12 + a), depth = 0.6 + 0.4 * Unit(-y / 40.0 + 0.6);
                for (int x = -66; x < 66; x++)
                {
                    double fall = Unit(1 - (x / 64.0 * (x / 64.0) + y / 40.0 * (y / 40.0))) * depth;
                    if (fall <= 0) continue;
                    double u = x * 0.16 + sway, v = y * 0.19 + 1.9 * Sin(x * 0.1 - a);
                    double wave = Sin(u) + Sin(v), shimmer = 0.75 + 0.25 * Sin(x * 0.05 - y * 0.04 + 2 * a);
                    double light = Max(0, 1 - Abs(wave) * 5) * fall * shimmer;
                    if (light > 0.55) painter.Light(x, y, colors[4], 0.3);
                    else if (light > 0.25) painter.Light(x, y, colors[3], 0.14);
                }
            }
        }
    }
}
