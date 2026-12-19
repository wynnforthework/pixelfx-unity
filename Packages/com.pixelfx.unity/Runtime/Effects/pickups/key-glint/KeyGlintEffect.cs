using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/key-glint.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class KeyGlintEffect : PixelFxSampledEffect
    {
        internal const int Width = 72, Height = 60, OriginX = 36, OriginY = 54;
        internal const double Period = 2;
        private const double Middle = 8, Tip = 17.5;
        private readonly PickupLayer key = new PickupLayer(48, 40);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new KeyGlintEffect(timeline).Render;

        private KeyGlintEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            double phase = t / Period, y = -19 - 1.6 * Sin(phase * Tau);
            if (pass != PixelFxRenderPass.Front)
                PickupDrawing.Shadow(painter, 0, 10, 0.8 - (-y - 19 + 1.6) * 0.06);
            if (pass == PixelFxRenderPass.Back) return;
            double angle = 0.42 + 0.11 * Sin(phase * Tau + 0.9), ca = Cos(angle), sa = Sin(angle);
            double q = (phase - 0.18) / (0.5 - 0.18);
            double sweep = q > 0 && q < 1 ? -5 + (Tip + 7) * ((1 - Cos(PI * q)) / 2) : -100;
            double tx = (Tip - Middle) * ca, ty = y + (Tip - Middle) * sa;
            painter.Glow(0, y, 24, colors[4], 0.3);
            painter.GlowLine(-Middle * ca, y - Middle * sa, tx, ty, 7, colors[5], 0.16);
            DrawKey(y, ca, sa, sweep);
            if (full)
                for (int i = 0; i < 4; i++)
                {
                    double age = ((t - (i + 0.6) / 4 * Period) % Period + Period) % Period;
                    if (age > 0.4) continue;
                    double a = PixelFxRandom.At(i, seed, 8) * Tau, d = 9 + PixelFxRandom.At(i, seed, 9) * 6;
                    double k = Sin(age / 0.4 * PI);
                    PickupDrawing.Glint(painter, Cos(a) * d, y + Sin(a) * d * 0.8 - age * 6,
                        RoundPixel(1.8 * k), i % 2 != 0 ? colors[6] : White, 0.35 * k);
                }
            if (sweep > -6)
            {
                double u = Max(0, Min(Tip, sweep)) - Middle;
                painter.Glow(u * ca, y + u * sa, 10, colors[6], 0.45 * Sin(q * PI));
            }
            double elapsed = (phase - 0.5 + 0.02) * Period;
            if (elapsed > 0 && elapsed < 0.3)
                PickupDrawing.Glint(painter, tx, ty, 4.5 * (1 - elapsed / 0.3), colors[6], 0.6 * (1 - elapsed / 0.3));
            if (full && elapsed >= 0) Sparks(tx, ty, angle, elapsed);
        }

        private static int Part(double u, double v, double radius)
        {
            if (radius <= 4.6 && radius >= 2.1) return 1;
            if (u >= 4.3 && u <= 6 && Abs(v) <= 1.9) return 2;
            if (u >= 6 && u <= Tip && Abs(v) <= 1) return 3;
            if (u >= 12.6 && u <= Tip - 0.3 && v > 1 && v <= 4.6 && !(u > 14.3 && u < 15.4 && v > 2.7)) return 4;
            return 0;
        }

        private void DrawKey(double cy, double ca, double sa, double sweep)
        {
            int top = (int)Floor(cy) - 20;
            key.Begin(-24, top);
            for (int y = top; y < top + 40; y++)
            for (int x = -24; x < 24; x++)
            {
                double dx = x + 0.5, dy = y + 0.5 - cy;
                double u = dx * ca + dy * sa + Middle, v = -dx * sa + dy * ca, radius = Sqrt(u * u + v * v);
                int part = Part(u, v, radius);
                if (part == 0) continue;
                double light;
                if (part == 1)
                {
                    int sign = radius > 3.4 ? 1 : -1;
                    double wx = u / radius * sign, wy = v / radius * sign;
                    light = (wx * ca - wy * sa) * 0.6 + (wx * sa + wy * ca) * 0.8;
                }
                else light = v < -0.35 ? 0.8 : v > 0.35 && part != 4 ? -0.6 : part == 4 ? (v > 3.6 ? -0.5 : 0.1) : 0.2;
                int level = light > 0.55 ? 6 : light > 0.15 ? 4 : light > -0.3 ? 3 : 2;
                if (part == 2) level++;
                double d = Abs(u + v * 0.45 - sweep);
                key[x, y] = d < 0.8 ? White : colors[d < 2 ? Min(7, level + 2) : level];
            }
            key.Outline(colors[0]);
            key.Draw(painter);
        }

        private void Sparks(double tx, double ty, double angle, double elapsed)
        {
            // Closed form of core/particles.js fly and flyV with gravity 380 and drag 2.5.
            const double terminal = 380 / 2.5;
            for (int i = 0; i < 9; i++)
            {
                double life = 0.32 + PixelFxRandom.At(i, seed, 4) * 0.3, age = elapsed - PixelFxRandom.At(i, seed, 5) * 0.05;
                if (age < 0 || age > life) continue;
                double speed = 25 + PixelFxRandom.At(i, seed, 1) * 45, a = angle + (PixelFxRandom.At(i, seed, 2) - 0.5) * 2.2;
                double vx = Cos(a) * speed, vy = Sin(a) * speed - 25, e = Exp(-2.5 * age), f = (1 - e) / 2.5;
                double x = tx + vx * f, y = ty + terminal * age + (vy - terminal) * f;
                if (y > -0.5) continue;
                vx *= e;
                vy = terminal + (vy - terminal) * e;
                double s = Sqrt(vx * vx + vy * vy);
                if (s == 0) s = 1;
                double length = Min(4, 1 + s * 0.03), k = 1 - age / life;
                painter.Line(x - vx / s * length, y - vy / s * length, x, y,
                    (ink: colors[5], k), static (u, state) => (u > 0.6 ? White : state.ink, state.k * 1.6));
                painter.Glow(x, y, 3, colors[5], 0.4 * k);
            }
        }
    }
}
