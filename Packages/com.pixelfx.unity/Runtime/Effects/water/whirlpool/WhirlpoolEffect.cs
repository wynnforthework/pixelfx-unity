using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/whirlpool.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class WhirlpoolEffect : WaterEffect
    {
        internal const int Width = 128, Height = 84, OriginX = 64, OriginY = 42;
        internal const double Period = 3;
        private const double Radius = 60, Ry = Radius * 0.6, Twist = 2.4, Eye = 0.16;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new WhirlpoolEffect(timeline).Render;

        private WhirlpoolEffect(PixelFxTimeline timeline) : base(timeline)
        {
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            double t = seconds % Period, angle = t / Period * Tau;
            for (int row = -(int)Ry; row < Ry; row++)
            for (int col = -(int)Radius; col < Radius; col++)
            {
                double x = col + 0.5, y = row + 0.5, dx = x / Radius, dy = y / Ry;
                double scale = Max(Abs(dx), Abs(dy)), ratio = Min(Abs(dx), Abs(dy)) / scale;
                double rho = scale * Sqrt(1 + ratio * ratio);
                if (rho > 1) continue;
                if (rho < Eye)
                {
                    double far = -dy / rho, wall = (rho / Eye - 0.35) / 0.65;
                    int band = far > 0 ? (wall > 0.8 ? (far > 0.6 ? 5 : 4) : wall > 0.45 ? 3 : wall > 0.15 ? 2 : 0)
                        : wall > 0.85 && far > -0.5 ? 2 : 0;
                    painter.Dot(x, y, colors[band]);
                    continue;
                }
                double theta = Atan2(dy, dx), k = (rho - Eye) / (1 - Eye);
                painter.BlendPixel(x, y, colors[k < 0.25 ? 0 : 1], (0.75 - 0.25 * k) * (1 - Smooth(0.8, 1, k)));
                if (k > 0.3 && k < 0.8) painter.BlendPixel(x, y, colors[2], 0.18 * Sin(PI * (k - 0.3) / 0.5));
                if (k < 0.035)
                {
                    double g = 0.5 + 0.5 * Cos(theta * 9 - angle * 6);
                    painter.Dot(x, y, g > 0.7 ? White : colors[g > 0.3 ? 6 : 4]);
                    continue;
                }
                double intensity = Foam(rho, theta, angle) * (1 - Smooth(0.62, 1, k)) * Min(1, (k - 0.08) * 4)
                    * (0.45 + 0.55 * Sin(PI * Min(1, k * 1.25)));
                if (intensity <= 0.12) continue;
                painter.Dot(x, y, intensity > 0.75 ? White : colors[intensity > 0.45 ? 6 : intensity > 0.25 ? 5 : 4]);
                if (intensity > 0.25) painter.Light(x, y, colors[5], 0.08 + 0.14 * Min(1, intensity));
            }
            if (full)
            {
                Streaks(t);
                Glints(t, angle);
            }
            painter.Glow(0, 0, Radius * 0.9, colors[4], 0.2);
            painter.Glow(0, 0, Radius * Eye * 1.6 + 6, colors[5], 0.28);
            painter.Glow(0, -Ry * Eye * 0.8, 14, colors[5], 0.32);
        }

        private double Foam(double rho, double theta, double angle)
        {
            double s = Log(Max(rho, 0.02)), a = theta + Twist * s + angle;
            double one = Pow(0.5 + 0.5 * Cos(7 * a + 0.9 * Sin(3 * a + s * 4)), 26);
            double dash = 0.55 + 0.45 * Sin(s * 22 - angle * 4 + a * 2);
            if (!full) return one * dash;
            double b = theta + Twist * 1.35 * s + angle * 2;
            double two = Pow(0.5 + 0.5 * Cos(11 * b + 1.3), 34) * 0.7;
            double three = Pow(0.5 + 0.5 * Cos(17 * (theta + Twist * 0.8 * s + angle * 3)), 30)
                * 0.8 * Max(0, 1 - (rho - Eye) * 2.2);
            return (one + two + three) * dash;
        }

        private void Streaks(double t)
        {
            for (int i = 0; i < 30; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1.2, 2.2);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                double u = age / life, r = 0.8 - 0.62 * u * u, theta = rng.Range(0, Tau) - Twist * Log(r);
                double a = theta - age * (1.5 + 2.2 / r), tail = a + 0.12 / r;
                if (u > 0.85 && rng.Range(0, 1) < (u - 0.85) * 6) continue;
                painter.Line(Cos(tail) * r * Radius, Sin(tail) * r * Ry, Cos(a) * r * Radius, Sin(a) * r * Ry,
                    u < 0.2 ? colors[5] : u < 0.6 ? White : colors[6]);
            }
        }

        private void Glints(double t, double angle)
        {
            for (int i = 0; i < 8; i++)
            {
                var timing = new PixelFxRandom(seed + 3, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.25, 0.45);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 3, i);
                double r = rng.Range(0.35, 0.8), theta = rng.Range(0, Tau) - age * 2.5, k = Sin(PI * age / life);
                if (Foam(r, theta, angle) < 0.35) continue;
                double x = Cos(theta) * r * Radius, y = Sin(theta) * r * Ry;
                painter.Dot(x, y, White);
                if (k > 0.55)
                {
                    painter.Dot(x + 1, y, colors[6]);
                    painter.Dot(x - 1, y, colors[6]);
                    painter.Dot(x, y + 1, colors[6]);
                    painter.Dot(x, y - 1, colors[6]);
                }
                painter.Glow(x, y, 5, colors[5], 0.4 * k);
            }
        }
    }
}
