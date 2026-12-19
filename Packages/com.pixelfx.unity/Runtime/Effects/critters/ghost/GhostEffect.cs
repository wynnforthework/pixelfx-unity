using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/ghost.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class GhostEffect : CritterEffect
    {
        internal const int Width = 96, Height = 100, OriginX = 48, OriginY = 90;
        internal const double Period = 2.4;
        internal const float DefaultHover = 14, MinHover = 8, MaxHover = 44;
        private const double Radius = 10.5, Top = 2 * Radius + 9, Half = Radius + 2.2, Span = Half / 2;
        private readonly CritterGrid grid = new CritterGrid(-20, -40, 40, 46);
        private readonly double hover;
        private double phase, lag, armOffset, leftArm, rightArm;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new GhostEffect(timeline).Render;

        private GhostEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            hover = timeline.Settings.ghostHover;
        }

        private (double x, double y) At(double t)
        {
            double a = t / Period * Tau;
            return (4 * Sin(a), -hover - 3 * Sin(2 * a + 0.8));
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            var pos = At(t);
            if (pass != PixelFxRenderPass.Front)
            {
                double rise = Unit((-pos.y - 8) / 16);
                CritterShadow.Draw(painter, pos.x, 0, 11 - 3 * rise, 1.6, colors[0], 0.55 - 0.2 * rise);
                for (int i = -24; i <= 24; i += 6)
                    painter.Glow(pos.x + i, -1, 16, colors[4], 0.14 * (1 - Abs(i) / 34.0) * (1 - 0.4 * rise));
            }
            if (pass == PixelFxRenderPass.Back) return;

            phase = t / Period * Tau * 2;
            lag = At(t - 0.3).x - pos.x;
            armOffset = Offset(13);
            leftArm = -13 + 1.6 * Sin(phase - 1.3);
            rightArm = -13 + 1.6 * Sin(phase + 1.3);
            Sheet();
            Face(Wrap(t, Period));
            grid.Outline(colors, static (_, _, _, ny, c) => c[ny > 0 ? 2 : 1], 0.95);
            grid.Draw(painter, pos.x, pos.y);
            if (full) Motes(t);
            painter.Glow(pos.x, pos.y - Top * 0.55, 54, colors[3], 0.3);
            painter.Glow(pos.x - 3, pos.y - Top * 0.72, 14, colors[5], 0.12);
        }

        private double Offset(double h) => lag * Pow(1 - Unit(h / Top), 1.4);

        private (double u, double depth) Lobe(double x)
        {
            double j = Max(0, Min(3, Floor((x + Half) / Span)));
            double u = (x - (-Half + (j + 0.5) * Span)) / (Span / 2);
            return (u, (2.2 + 1.1 * Sin(phase - j * 1.5)) * Sqrt(Max(0, 1 - u * u)));
        }

        private static double Sq(double v) => v * v;

        private bool Inside(double x, double y)
        {
            if (y < -Top || y > 3.3) return false;
            double h = Max(0, -y), local = x - Offset(h);
            if (y <= 0 || y <= Lobe(local).depth)
            {
                double hw = h > Top - Radius ? Sqrt(Max(0, Radius * Radius - Sq(h - (Top - Radius)))) :
                    Lerp(Half, Radius, Pow(h / (Top - Radius), 0.7));
                if (Abs(local) <= hw) return true;
            }
            return Sq((x - (-Radius - 1.2 + armOffset)) / 3) + Sq((y - leftArm) / 2.2) <= 1 ||
                Sq((x - (Radius + 1.2 + armOffset)) / 3) + Sq((y - rightArm) / 2.2) <= 1;
        }

        private void Sheet()
        {
            grid.Clear();
            for (int py = -32; py <= 5; py++)
            for (int px = -19; px <= 19; px++)
            {
                double x = px + 0.5, y = py + 0.5;
                if (!Inside(x, y)) continue;
                double h = -y, local = x - Offset(h);
                int tone = Inside(-9 + (x + 9) / 0.62, -Top - 1 + (y + Top + 1) / 0.62) ? 5 : 4;
                if (!Inside(x + 2.4, y + 1.8)) tone = 3;
                if (!Inside(x + 1.2, y + 1) && local > 2) tone = 2;
                if (h > Top - Radius - 2 && local < 1 && !Inside(x - 1.5, y - 1.5) && Inside(x - 0.6, y - 0.6))
                    tone = 6;
                if (h < 1)
                {
                    var lobe = Lobe(local);
                    if (lobe.u > 0.1 || y > lobe.depth - 1.2) tone = Min(tone, 3);
                }
                if (h < 7 && h >= -0.5)
                {
                    for (int j = 1; j < 4; j++)
                    {
                        double cx = -Half + j * Span + 0.6 * Sin(phase - j), w = (7 - h) * 0.09;
                        if (Abs(local - cx) <= w + 0.3) tone = Min(tone, 3);
                        else if (cx - local > w + 0.3 && cx - local < w + 1.3 && tone == 4) tone = 5;
                    }
                }
                grid.Set(px, py, colors[tone], h < 2 ? 0.86 : 0.95);
            }
        }

        private void Face(double t)
        {
            const double ey = -Top + Radius - 1;
            int look = t < 0.7 ? 0 : t < 1.3 ? 1 : t < 1.9 ? -1 : 0;
            for (int side = -1; side <= 1; side += 2)
            {
                int ex = side * 4 - (side > 0 ? 1 : 0) + look;
                if (t > 1.95 && t < 2.03)
                {
                    grid.Set(ex, ey + 2, colors[1]);
                    grid.Set(ex + 1, ey + 2, colors[1]);
                    continue;
                }
                for (int i = 0; i < 4; i++)
                {
                    grid.Set(ex, ey + i, colors[0]);
                    grid.Set(ex + 1, ey + i, colors[0]);
                }
                grid.Set(ex + (look < 0 ? 0 : 1), ey, colors[2]);
            }
            for (int x = look - 1; x <= look; x++)
            {
                grid.Set(x, ey + 6, colors[1]);
                if (0.5 + 0.5 * Sin(phase) > 0.4) grid.Set(x, ey + 7, colors[0]);
            }
        }

        private void Motes(double t)
        {
            int key = unchecked(seed * 3 + 1);
            for (int i = 0; i < 12; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1, 1.7);
                if (age >= life) continue;
                var r = new PixelFxRandom(key, i);
                var start = At(Wrap(t - age, Period));
                double k = age / life, x = start.x + r.Range(-10, 10) + Sin(age * 2.2 + i) * 2.4;
                double y = start.y + 1.5 + r.Range(5, 11) * age - 3 * age * age;
                double alpha = Min(1, k * 6) * Min(1, (1 - k) * 2.2), twinkle = 0.6 + 0.4 * Sin(age * 8 + i * 1.7);
                painter.Dot(x, y, colors[twinkle > 0.8 ? 6 : 5], alpha);
                if (r.Range(0, 1) < 0.3) painter.Dot(x, y - 1, colors[4], alpha * 0.7);
                painter.Glow(x, y, 7, colors[4], 0.42 * alpha * twinkle);
            }
        }
    }
}
