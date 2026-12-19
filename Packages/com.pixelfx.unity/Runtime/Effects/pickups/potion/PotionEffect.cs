using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/potion.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class PotionEffect : PixelFxSampledEffect
    {
        internal const int Width = 56, Height = 72, OriginX = 28, OriginY = 64;
        internal const double Period = 2.4;
        private static readonly uint Glass = Hex(0x2a2236);
        private static readonly uint[] Cork = { Hex(0x2a160c), Hex(0x4e2c16), Hex(0x7a4a26), Hex(0xa8703a), Hex(0xd09a5a) };
        private readonly PickupLayer flask = new PickupLayer(40, 44);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new PotionEffect(timeline).Render;

        private PotionEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            double phase = t / Period, y = -17 - 1.4 * Sin(phase * Tau), tilt = 0.13 * Sin(phase * Tau + 0.4);
            if (pass != PixelFxRenderPass.Front)
            {
                PickupDrawing.Shadow(painter, 0, 7.5, 0.8 - (-y - 17 + 1.4) * 0.06);
                PickupDrawing.Pool(painter, 0, 0.5, 18, 3, colors[5], 0.3);
                if (full) Wisps(t, y);
            }
            if (pass == PixelFxRenderPass.Back) return;
            painter.Glow(0, y + 1.5, 26, colors[4], 0.22);
            Flask(phase, y, tilt);
            if (full) Bubbles(t, y);
            painter.Glow(0, y + 2, 10, colors[5], 0.38 + 0.08 * Sin(phase * Tau * 2));
            double g = (phase + 0.2) % 0.5 / 0.5;
            if (g < 0.16) PickupDrawing.Glint(painter, -4, y - 4, 2.6 * Sin(g / 0.16 * PI), White, 0.4);
        }

        private static double Surface(double x, double phase) =>
            -0.5 + 0.17 * Sin(phase * Tau - 0.9) * x + 0.45 * Sin(x * 0.85 + phase * Tau * 3);

        private void Flask(double phase, double cy, double tilt)
        {
            double ct = Cos(tilt), st = Sin(tilt);
            int top = (int)Floor(cy) - 22;
            flask.Begin(-20, top);
            for (int j = top; j <= top + 34; j++)
            for (int i = -20; i < 20; i++)
            {
                double x = i + 0.5, y = j + 0.5 - cy;
                flask[i, j] = ShadeFlask(x, y, x * ct + y * st, -x * st + y * ct, phase);
            }
            flask.Outline(Hex(0x120d1a));
            flask.Draw(painter);
            for (double a = 3.45; a < 4.35; a += 0.04)
                painter.Dot(Cos(a + tilt) * 4.8, cy + Sin(a + tilt) * 4.8,
                    a > 3.7 && a < 4.1 ? White : Mix(White, colors[6], 0.5));
            painter.Dot(RoundPixel(2 * ct + 3 * st), RoundPixel(cy - 3), White);
        }

        // The wall tilts with the flask. Measure depth against the independently moving surface.
        private uint ShadeFlask(double x, double y, double fx, double fy, double phase)
        {
            if (fy < -12.5 && fy >= -16 && Abs(fx) <= 2.2)
                return Cork[fy < -15 ? 4 : fx < -0.6 ? 3 : fx > 1 ? 1 : 2];
            if (fy >= -12.5 && fy < -11 && Abs(fx) <= 3.4)
                return fx < 0 ? Mix(White, colors[6], 0.4) : Mix(Glass, colors[5], 0.45);
            bool neck = fy >= -11 && fy < -5 && Abs(fx) <= 2.6;
            double d = Sqrt(fx * fx + fy * fy);
            if (d > 7 && !neck) return 0;
            bool wall = neck ? Abs(fx) > 1.5 : d > 6;
            double depth = y - Surface(x, phase);
            if (!wall && !neck && depth > 0)
            {
                double dx = x * 0.85, dy = y - 1.8, core = 1 - Sqrt(dx * dx + dy * dy) / 7;
                if (depth < 0.9) return x < -1.5 && x > -4.5 ? White : colors[6];
                int k = core > 0.62 ? 5 : core > 0.38 ? 4 : core > 0.18 ? 3 : 2;
                if (depth < 1.9 && k < 5) k++;
                if (x > 1.5 && y > 2) k--;
                return colors[Max(2, Min(6, k))];
            }
            if (!wall) return Glass;
            if (neck) return fx < 0 ? Mix(Glass, colors[6], 0.55) : Mix(Glass, colors[5], 0.3);
            double light = (-fx * 0.75 - fy * 0.66) / Max(1, d);
            if (light > 0.82) return Mix(White, colors[6], 0.3);
            if (light > 0.3) return Mix(Glass, colors[6], 0.5);
            return depth > 0 ? colors[3] : Mix(Glass, colors[5], 0.28);
        }

        private void Bubbles(double t, double cy)
        {
            for (int i = 0; i < 10; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(0.7, 1.3);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                double start = rng.Range(-4, 4), radius = rng.Range(0.6, 1.7), speed = rng.Range(7, 13);
                double x = start + Sin(age * rng.Range(5, 9) + rng.Range(0, Tau)) * 0.7;
                double y = cy + 5.5 - speed * age, top = cy + Surface(x, (t + age) / Period);
                if (y > top + 0.8)
                {
                    double r = radius * (0.7 + 0.5 * (age / life));
                    if (Sqrt(x * x + (y - cy) * (y - cy)) > 5.5) continue;
                    if (r < 0.95) painter.Dot(x, y, colors[6]);
                    else
                    {
                        painter.Dot(x, y, colors[3]);
                        painter.Dot(x + 1, y, colors[6]);
                        painter.Dot(x, y - 1, White);
                        painter.Dot(x + 1, y - 1, colors[6]);
                        if (r > 1.4)
                        {
                            painter.Dot(x - 1, y, colors[5]);
                            painter.Dot(x, y + 1, colors[4]);
                        }
                    }
                    painter.Glow(x + 0.5, y, 3, colors[6], 0.15);
                }
                else
                {
                    double k = Unit((top + 0.8 - y) / 3);
                    if (k >= 1) continue;
                    for (double a = PI; a < Tau; a += 0.6)
                        painter.Dot(x + Cos(a) * (1 + k * 2), top - 0.5 + Sin(a) * (1 + k * 2) * 0.5,
                            k < 0.5 ? White : colors[6], 1.2 - k);
                    painter.Dot(x - 1, top - 1.5 - k * 3, colors[6], 1 - k);
                    painter.Dot(x + 1.5, top - 2 - k * 4, White, 1 - k);
                }
            }
        }

        private void Wisps(double t, double cy)
        {
            int stream = unchecked(seed + 1);
            for (int i = 0; i < 7; i++)
            {
                var timing = new PixelFxRandom(stream, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(1.2, 1.8);
                if (age >= life) continue;
                var rng = new PixelFxRandom(stream, i);
                int side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                double frequency = rng.Range(3, 4.5), phase = rng.Range(0, Tau);
                double speed = rng.Range(11, 16), start = rng.Range(-1, 1);
                for (int j = 0; j < 9; j++)
                {
                    double a = age - j * 0.04;
                    if (a < 0) break;
                    double x = start + Sin(a * frequency + phase) * (0.8 + a * 3.2) * side;
                    double y = cy - 17 - a * speed, k = (1 - a / life) * Min(1, a / 0.15) * (1 - j / 9.0);
                    painter.Dot(x, y, j == 0 ? White : colors[j < 3 ? 6 : 5], k * 1.4);
                    if (j == 0) painter.Glow(x, y, 4, colors[5], 0.3 * k);
                }
            }
        }
    }
}
