using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/water-orb.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class WaterOrbEffect : WaterEffect
    {
        internal const int Width = 100, Height = 108, OriginX = 50, OriginY = 100;
        internal const double Period = 3;
        internal const float DefaultRadius = 19, MinRadius = 8, MaxRadius = OriginX - 16;
        private const double Drip = 1.5, Gravity = 700;
        private readonly double radius;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new WaterOrbEffect(timeline).Render;

        private WaterOrbEffect(PixelFxTimeline timeline) : base(timeline)
        {
            radius = timeline.Settings.waterOrbRadius;
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period, phase = t / Period, angle = phase * Tau, cy = -52 + Sin(angle) * 2;
            if (pass != PixelFxRenderPass.Front)
            {
                painter.Glow(0, 0, 22, colors[5], 0.32);
                painter.Shade(-9, -2, 9, 2, colors, static (x, y, c) =>
                {
                    double d = x * x / 64 + (y * 2.5) * (y * 2.5) / 9;
                    if (d > 1) return default;
                    return (d < 0.25 ? White : c[d < 0.6 ? 6 : 5], 1.2 - d);
                });
                if (full) Motes(angle, cy, true);
                painter.Glow(0, cy, radius * 3.2, colors[4], 0.3 + 0.05 * Sin(angle * 2));
            }
            if (pass == PixelFxRenderPass.Back) return;
            Body(phase, angle, cy);
            Current(angle, cy);
            if (full) Bubbles(t, cy);
            Shine(cy);
            if (full) Motes(angle, cy, false);
            Drips(t, cy);
            double fx = radius * 0.36, fy = cy + radius * 0.4;
            painter.Circle(fx, fy, 1.6, colors[6]);
            painter.Dot(fx, fy, White);
            painter.Glow(fx, fy, 9, colors[5], 0.45 * (0.8 + 0.2 * Sin(angle * 4)));
            painter.Glow(0, cy, radius * 1.4, colors[5], 0.22);
            painter.Glow(-radius * 0.4, cy - radius * 0.5, 6, White, 0.25);
        }

        private void Motes(double angle, double cy, bool back)
        {
            for (int i = 0; i < 7; i++)
            {
                double a = i / 7.0 * Tau + angle * (i % 2 == 1 ? 1 : -1), z = Sin(a);
                if ((z < 0) != back) continue;
                double r = radius + 5 + i % 3 * 3, tilt = (i - 3) * 0.22, px = Cos(a) * r;
                double x = px * Cos(tilt), y = cy + (px * Sin(tilt) + z * r * 0.28);
                painter.Dot(x, y, back ? colors[4] : White);
                if (back) continue;
                painter.Dot(x - (i % 2 == 1 ? -1 : 1), y, colors[5]);
                painter.Glow(x, y, 4, colors[5], 0.35);
            }
        }

        private void Body(double phase, double angle, double cy)
        {
            double progress = (phase * Period % Drip) / Drip;
            double sag = progress < 0.5 ? Smooth(0.1, 0.5, progress) : 0;
            double root = Sqrt(2);
            for (int row = (int)Floor(cy - radius - 4); row <= cy + radius + 6; row++)
            for (int col = (int)Floor(-radius - 4); col <= radius + 4; col++)
            {
                double x = col + 0.5, dy = row + 0.5 - cy;
                double large = Max(Abs(x), Abs(dy)), small = Min(Abs(x), Abs(dy)) / large;
                double d = large * Sqrt(1 + small * small), a = Atan2(dy, x);
                double r = radius + Sin(a * 3 + angle * 2) * 0.6 + Sin(a * 5 - angle * 3) * 0.35
                    + Pow(Max(0, Sin(a)), 6) * 2.2 * sag;
                if (d > r) continue;
                double q = d / r, lit = (-x - dy) / root / Max(0.5, d);
                if (q > 0.9)
                {
                    painter.Dot(col, row, lit > 0.35 ? White : colors[lit > -0.2 ? 5 : 3]);
                    continue;
                }
                double gather = Max(0, (x + dy) / root / r) * q;
                painter.BlendPixel(col, row, colors[gather > 0.45 ? 4 : gather > 0.25 ? 3 : q > 0.7 ? 2 : 1],
                    gather > 0.25 ? 0.7 : 0.35 + 0.3 * q);
            }
        }

        private void Current(double angle, double cy)
        {
            for (int i = 0; i < 3; i++)
            {
                double r = radius * (0.38 + 0.2 * i), tilt = -0.5 + i * 0.35;
                double spin = angle * (i % 2 == 1 ? -2 : 3) + i * 2;
                for (double s = 0; s < 1; s += 0.012)
                {
                    double dash = (s * 3 + i * 0.3) % 1;
                    if (dash > 0.62) continue;
                    double a = spin + s * Tau, x = Cos(a) * r, z = Sin(a);
                    double y = x * Sin(tilt) * 0.6 + z * r * 0.62;
                    painter.Dot(x * Cos(tilt), cy + y, z > 0 ? (dash < 0.1 ? White : colors[dash < 0.4 ? 6 : 5]) : colors[3]);
                }
            }
        }

        private void Bubbles(double t, double cy)
        {
            for (int i = 0; i < 8; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1, 1.8);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                double k = age / life, x = rng.Range(-0.5, 0.5) * radius + Sin(age * 4 + rng.Range(0, Tau)) * 1.5;
                double y = radius * 0.6 - k * radius * 1.2;
                if (Sqrt(x * x + y * y) > radius * 0.8) continue;
                painter.Dot(x, cy + y, k < 0.8 ? colors[6] : White);
                if (rng.Range(0, 1) < 0.35) painter.Dot(x + 1, cy + y, colors[5]);
            }
        }

        private void Shine(double cy)
        {
            double r = radius * 0.74;
            painter.Shade(-r, cy - r, r, cy + r, (r, cy, colors), static (x, y, s) =>
            {
                double dy = y - s.cy, d = Sqrt(x * x + dy * dy);
                if (d > s.r || d < s.r - 1.8) return default;
                double a = Atan2(dy, x) - PI * 1.12;
                a -= Floor(a / Tau) * PI * 2;
                double u = a / (PI * 1.4 - PI * 1.12), v = (d - (s.r - 1.8)) / 1.8;
                if (u > 1) return default;
                return (u > 0.25 && u < 0.75 && v > 0.4 ? White : s.colors[6], 1);
            });
            painter.Dot(-radius * 0.45, cy - radius * 0.62, White);
            painter.Dot(radius * 0.48, cy + radius * 0.5, colors[6]);
            painter.Dot(radius * 0.48 + 1, cy + radius * 0.5, colors[5]);
        }

        private void Drips(double t, double cy)
        {
            double dt = t % Drip / Drip, fall = t % Drip - Drip * 0.5;
            double start = cy + radius + 3, landing = Sqrt(2 * -start / Gravity);
            if (fall < 0 && dt > 0.2)
            {
                double s = Smooth(0.2, 0.5, dt);
                painter.Circle(0, cy + radius + 1 + s * 1.5, 0.8 + s * 1.2, colors[5]);
                painter.Dot(-0.5, cy + radius + s * 1.5, colors[6]);
            }
            else if (fall >= 0 && fall < landing) Bead(0, start + 0.5 * Gravity * fall * fall, 0, Gravity * fall, 2);
            else if (fall >= landing)
            {
                double since = fall - landing;
                if (since < 0.08) painter.Dot(0, 0, White);
                Ring(0, 0, 1.5 + since * 18, 0.3, 1.1 * (1 - since / 0.4), 1, half: 1, hot: since < 0.05, pattern: 3);
            }
        }
    }
}
