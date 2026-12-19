using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/waterfall.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class WaterfallEffect : WaterEffect
    {
        internal const int Width = 144, Height = 136, OriginX = 72, OriginY = 118;
        internal const double Period = 2;
        internal const int MinHeight = 32, MaxHeight = OriginY - 18, DefaultHeight = 92;
        internal const int MinHalfWidth = 4, MaxHalfWidth = 23, DefaultHalfWidth = 13;
        private const double Gravity = 760, Sy = 0.2;
        private readonly int height, width;
        private readonly Ledge ledge;
        private readonly (double A, double B)[] caustics = new (double, double)[112];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new WaterfallEffect(timeline).Render;

        private WaterfallEffect(PixelFxTimeline timeline) : base(timeline)
        {
            height = timeline.Settings.waterfallHeight;
            width = timeline.Settings.waterfallHalfWidth;
            if (timeline.Settings.waterfallLedge) ledge = new Ledge(width, height, seed);
        }

        private double HalfWidth(double depth) => width + 3.2 * Pow(Unit(depth / height), 1.6);

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period, phase = t / Period;
            if (pass != PixelFxRenderPass.Front)
            {
                Pool(phase);
                Waves(phase, -1);
                if (full) Mist(t, 7, 20);
            }
            if (pass == PixelFxRenderPass.Back) return;
            Waves(phase, 1);
            River(phase);
            ledge?.Draw(this, phase);
            Sheet(phase);
            Curl(phase);
            Churn(t, phase);
            if (full)
            {
                Mist(t, 5, 21);
                FineSpray(t);
            }
            painter.GlowLine(0, -height + 6, 0, -8, 26, colors[4], 0.12);
            painter.Glow(0, -5, 40, colors[5], 0.32 + 0.05 * Sin(phase * Tau * 2));
            painter.Glow(0, 4, 50, colors[3], 0.14);
        }

        private void Waves(double phase, int half)
        {
            for (int i = 0; i < 3; i++)
            {
                double f = (phase + i / 3.0) % 1;
                Ring(0, 1, width + 6 + f * 38, Sy, 0.95 * Pow(1 - f, 1.5), 1, half: half,
                    glint: half > 0 && f < 0.4 ? 1 - f * 2.5 : 0, pattern: i + 1);
            }
        }

        private void River(double phase)
        {
            int top = -height - 6;
            painter.Shade(-width - 3, top, width + 4, -height + 1, (top, height, width, seed, phase, colors),
                static (x, y, s) =>
                {
                    double back = s.top + 1.5 + Noise(x * 0.3, 4, s.seed + 62) * 1.5;
                    double v = (y - back) / (-s.height - back);
                    if (y < back || Abs(x) > s.width + 2 - (1 - v) * 3) return default;
                    double n = Noise(x * 0.32, (y - s.top) * 0.7 - s.phase * 8, s.seed + 3, periodY: 8);
                    return (s.colors[n > 0.66 ? 6 : n > 0.4 ? 5 : v < 0.5 ? 3 : 4], 1);
                });
        }

        private void Curl(double phase)
        {
            for (int x = -width; x <= width; x++)
            {
                double g = Noise(x * 0.45, phase * 4, seed + 4, periodY: 4);
                painter.Dot(x, -height - 1, colors[4]);
                painter.Dot(x, -height, White);
                painter.Dot(x, -height + 1, colors[g > 0.2 ? 6 : 5]);
            }
            painter.GlowLine(-width, -height, width, -height, 6, colors[6], 0.18);
            painter.Glow(0, -height, 34, colors[5], 0.2);
            if (!full) return;
            for (int i = 0; i < 4; i++)
            {
                var timing = new PixelFxRandom(seed + 5, i, 911);
                double age = CycleAge(phase * Period, Period, ref timing);
                if (age >= 0.36) continue;
                var rng = new PixelFxRandom(seed + 5, i);
                double k = Sin(PI * age / 0.36), x = rng.Range(-width, width);
                if (k > 0.5) Cross(x, -height, 1, colors[6]);
                painter.Glow(x, -height, 6, colors[5], 0.4 * k);
            }
        }

        private void Sheet(double phase)
        {
            for (int y = -height + 2; y <= -1; y++)
            {
                double depth = y + 0.5 + height, v = depth / height, fall = Sqrt(depth + 3), radius = HalfWidth(depth);
                double split = Smooth(0.56, 0.95, v), glass = 1 - Smooth(4, 24, depth);
                double left = Noise(2, fall * 1.4 - phase * 12, seed + 2, periodY: 12) * (0.4 + 1.8 * v);
                double right = Noise(11, fall * 1.4 - phase * 12, seed + 2, periodY: 12) * (0.4 + 1.8 * v);
                double fan = split > 0 ? Noise(3, fall * 0.8 - phase * 4, seed + 61, periodY: 4) * 1.6 : 0;
                double fine = fall * 1.5 - phase * 20, coarse = fall * 0.45 - phase * 6;
                for (int col = -width - 8; col <= width + 8; col++)
                {
                    double x = col + 0.5, half = radius + (x < 0 ? left : right), ax = Abs(x);
                    if (ax > half) continue;
                    double e = ax / half;
                    bool edge = false;
                    if (split > 0)
                    {
                        double f = (((x / (1 + 0.22 * split) + fan + 64) / 5.4) % 1 + 1) % 1;
                        if (f > 1 - 0.46 * split) continue;
                        edge = f < 0.2;
                    }
                    double dash = Noise(col * 1.618 + 0.31, fine, seed, periodY: 20);
                    if (PixelFxRandom.At(col, seed + 60) < 0.48 && e < 0.86 && !edge)
                    {
                        painter.BlendPixel(x, y + 0.5, colors[dash > 0.45 ? 4 : glass > 0.5 ? 3 : 2],
                            dash > 0.45 ? 0.7 : 0.42 + 0.15 * v);
                        continue;
                    }
                    double broad = Noise(Floor((x + 40) / 3) * 2.7, coarse, seed + 1, periodY: 6);
                    double b = -0.34 + 0.46 * v + 0.3 * broad - glass * 0.5
                        + 0.35 * Smooth(0.7, 1, e) * (x < 0 ? 1 : 0.3) - (x > 0 ? 0.12 * e : 0) + (edge ? 0.3 : 0);
                    if (dash > 0.2 - 0.22 * v) b += 0.36 + 0.7 * (dash - 0.2);
                    if (b > -0.2) painter.Dot(col, y, b > 0.62 ? White : colors[b > 0.34 ? 6 : b > 0.08 ? 5 : 4]);
                    else painter.BlendPixel(x, y + 0.5, colors[3], 0.8);
                }
            }
            if (!full) return;
            for (int i = 0; i < 16; i++)
            {
                var timing = new PixelFxRandom(seed + 30, i, 911);
                double age = CycleAge(phase * Period, Period, ref timing);
                if (age >= 0.4) continue;
                var rng = new PixelFxRandom(seed + 30, i);
                int side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                double depth = rng.Range(14, height * 0.7) + 50 * age + 260 * age * age, k = age / 0.4;
                if (depth > height - 6) continue;
                double x = side * (HalfWidth(depth) + 1.5 + age * rng.Range(6, 16)), y = -height + depth;
                painter.Line(x, y - (2 + 6 * k), x, y, (colors, k), static (u, s) => (s.colors[u > 0.7 ? 6 : 4], 1 - s.k * 0.5));
            }
        }

        private void Pool(double phase)
        {
            double t = phase * Tau;
            if (full)
            {
                for (int col = -56; col < 56; col++)
                {
                    double x = col + 0.5;
                    caustics[col + 56] = (Sin(x * 0.11 - t * 2), Sin(t + x * 0.05) * 1.4 + x * 0.13);
                }
            }
            for (int row = -9; row < 13; row++)
            {
                double y = row + 0.5, dy = (y - 2) / 11, sy = Sin(y * 0.5 + t);
                for (int col = -56; col < 56; col++)
                {
                    double x = col + 0.5, dx = x / 56, d = dx * dx + dy * dy;
                    if (d > 1) continue;
                    painter.BlendPixel(x, y, colors[d < 0.12 ? 2 : 1], 0.62 * Min(1, (1 - d) * 4));
                    if (!full) continue;
                    var c = caustics[col + 56];
                    double u = x * 0.2 + 1.8 * sy, w = y * 0.55 + 1.8 * c.A;
                    double f = (Max(0, 1 - Abs(Sin(u) + Sin(w)) * 2.6) + 0.6 * Max(0, 1 - Abs(Sin(c.B + y * 0.3)) * 3)) * (1 - d);
                    if (f > 0.5) painter.Light(x, y, colors[5], 0.18 * f);
                }
            }
            if (full)
            {
                for (int i = 0; i < 7; i++)
                {
                    double a = PI * (1.12 + 0.76 * ((i + 0.5) / 7)), g = Sin(t * 2 + i * 2.4);
                    if (g > 0.2) painter.Dot(Cos(a) * 56 * 0.96, 2 + Sin(a) * 11 * 0.96, colors[g > 0.8 ? 6 : 4]);
                }
            }
            painter.Shade(-width - 3, 3, width + 4, 11, (width, seed, colors, phase), static (x, y, s) =>
            {
                double n = Noise(x * 0.9, (y - 3) * 0.35 + s.phase * 6, s.seed + 6, periodY: 6), k = 1 - (y - 3) / 7;
                if (Abs(x) > s.width + 2 - (y - 3) * 0.4 || n < 0.25 + (1 - k) * 0.4) return default;
                return (s.colors[n > 0.6 && k > 0.6 ? 6 : 5], 1);
            });
        }
    }
}
