using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/snake.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class SnakeEffect : CritterEffect
    {
        internal const int Width = 136, Height = 56, OriginX = 68, OriginY = 48;
        internal const double Period = 2.4;
        private const int Head = 30, Length = 70;
        private const double Frequency = Tau / 30, Speed = Tau * 2 / Period;
        private readonly CritterGrid grid = new CritterGrid(-44, -24, 88, 26);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SnakeEffect(timeline).Render;

        private SnakeEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        private static double Lift(double u, double t)
        {
            double wave = Pow(Max(0, Sin(Frequency * u - Speed * t)), 0.85);
            double envelope = Smooth(8, 18, u) * (1 - Smooth(Length - 14, Length - 2, u));
            double neck = u < 12 ? 6 * Pow(1 - u / 12, 2) : 0;
            return 7 * wave * envelope + neck;
        }

        private static double Radius(double u) => u < 6 ? 3.3 : Lerp(3.4, 0.6, Pow((u - 6) / (Length - 6), 1.3));

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Front)
            {
                for (int i = 2; i <= Length; i += 2)
                    CritterShadow.Draw(painter, Head - i, -0.2, 2.2 + Radius(i) * 0.4, 1.2, colors[0],
                        0.5 * (1 - Unit(Lift(i, t) / 10)) + 0.1);
                CritterShadow.Draw(painter, Head + 2, -0.2, 5, 1.2, colors[0], 0.35);
            }
            if (pass == PixelFxRenderPass.Back) return;
            double bob = 0.8 * Sin(Speed * t);
            Tongue(t, bob);
            grid.Clear();
            Body(t, bob);
            Face(bob);
            grid.Outline(colors[0]);
            grid.Draw(painter);
            if (full) Dust(t);
            painter.Glow(Head + 3.5, -11 + bob, 4, colors[9], 0.35);
        }

        private void Tongue(double t, double bob)
        {
            double k = (t - (t >= 1.5 ? 1.5 : 0.3)) / 0.5;
            if (k < 0 || k >= 1) return;
            double e = Pow(Max(0, Sin(k * PI * 3)), 0.6);
            if (e <= 0.05) return;
            double x = Head + 7.5, y = -8.2 + bob, length = 7 * e, endY = y + Sin(t * 60) * 0.6 * e;
            uint tongue = Hex(0xe8304a);
            painter.Line(x, y, x + length, endY, tongue);
            if (length <= 3) return;
            painter.Dot(x + length + 1, endY - 1, tongue);
            painter.Dot(x + length + 1, endY + 1, tongue);
        }

        private void Body(double t, double bob)
        {
            for (double u = Length; u >= 2; u -= 0.5)
            {
                double radius = Radius(u), rise = Lift(u, t);
                double cy = -radius - rise + (u < 12 ? bob * (1 - u / 12) : 0);
                // Thicken vertical slices on steep slopes to preserve the apparent body width.
                double slope = Lift(u + 0.5, t) - Lift(u - 0.5, t);
                double r = radius * Sqrt(1 + slope * slope);
                for (int y = (int)Floor(cy - r); y <= Ceiling(cy + r); y++)
                {
                    double v = (y + 0.5 - cy) / r;
                    if (Abs(v) > 1) continue;
                    int tone = v < -0.5 ? 4 : v < 0.1 ? 3 : v < 0.45 ? 2 : v < 0.8 ? 8 : 7;
                    double diamond = Abs((u + 2) % 7 - 3.5) / 3.5 + Abs(v + 0.25) / 0.55;
                    if (diamond < 0.85 && v < 0.35 && u > 4) tone = diamond < 0.5 ? 1 : 2;
                    if (v < -0.62 && rise > 4.5 && diamond >= 0.85) tone = rise > 6 ? 6 : 5;
                    if (v > 0.45 && v < 0.8 && Floor(u) % 3 == 0) tone = 9;
                    grid.Set(Head - u, y, colors[tone]);
                }
            }
        }

        private void Face(double bob)
        {
            const int hx = Head + 2;
            double hy = -9.5 + bob;
            for (int y = (int)Floor(hy - 4); y <= hy + 4; y++)
            for (int x = hx - 5; x <= hx + 6; x++)
            {
                double side = x + 0.5 - hx, dx = side / (side > 0 ? 5.6 : 4.6);
                double dy = (y + 0.5 - hy) / (3.6 - Max(0, side) * 0.18);
                if (dx * dx + dy * dy <= 1)
                    grid.Set(x, y, colors[dy > 0.55 ? 8 : dy < -0.3 ? (dx < 0.3 ? 5 : 4) : 3]);
            }
            grid.Line(hx - 1, hy + 1.5, hx + 5, hy + 1.2, colors[1]);
            grid.Set(hx + 1, hy - 2, colors[0]);
            grid.Set(hx + 2, hy - 2, colors[9]);
            grid.Set(hx + 1, hy - 1, colors[9]);
            grid.Set(hx + 2, hy - 1, colors[0]);
            grid.Set(hx + 1, hy - 3, colors[6]);
            grid.Set(hx + 5, hy - 1, colors[1]);
        }

        private void Dust(double t)
        {
            int key = unchecked(seed * 7 + 1);
            for (int i = 0; i < 26; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.6, 1.1);
                if (age >= life) continue;
                var r = new PixelFxRandom(key, i);
                double born = Wrap(t - age, Period), u = (PI + Speed * born + Floor(r.Range(0, 3)) * Tau) / Frequency;
                if (u < 18 || u > Length - 10) continue;
                double x = Head - u + r.Range(-2, 2) - r.Range(6, 16) * age, y = -0.5 - age * r.Range(3, 8);
                FireDrawing.SmokePuff(painter, x, y, (life - age) / life, r.Range(1.8, 3.4), Hex(0x8a7f92), false, 1);
            }
        }
    }
}
