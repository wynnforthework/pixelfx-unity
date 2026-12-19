using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/geyser.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class GeyserEffect : WaterEffect
    {
        internal const int Width = 184, Height = 168, OriginX = 92, OriginY = 146;
        internal const double Period = 5;
        internal const float DefaultHeight = 100, MinHeight = 24, MaxHeight = OriginY - 32;
        private const double Ratio = 0.22, Gravity = 820, Erupt = 1.15, Fall = 2.6, Gone = 3.3;
        private static readonly (double Start, double Height)[] Spurts =
        {
            (0.46, 7), (0.72, 12), (0.92, 9), (1.04, 15), (Gone + 0.15, 15), (Gone + 0.55, 8),
        };

        private readonly Spray spray;
        private readonly double height, speed;
        private readonly uint[] rear;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new GeyserEffect(timeline).Render;

        private GeyserEffect(PixelFxTimeline timeline) : base(timeline)
        {
            height = timeline.Settings.height;
            speed = Sqrt(2 * Gravity * height);
            if (full) spray = new Spray(this);
            rear = new[] { colors[0], colors[1], colors[2], colors[3], colors[3], colors[4], colors[5], colors[5] };
        }

        private static double Out(double u) => 1 - Pow(1 - Unit(u), 3);

        private static double PoolRadius(double t) => (12 + 7 * Smooth(0, 1, t) + 15 * Out((t - Erupt) / 1.2))
            * (1 - 0.25 * Smooth(Gone, 4.6, t));

        private static double Head(double t) =>
            Smooth(Erupt + 0.08, Erupt + 0.3, t) * (1 - Smooth(Fall + 0.1, Fall + 0.45, t));

        private double Top(double t)
        {
            if (t < Erupt || t > Gone) return 0;
            double f = Unit((t - Fall) / (Gone - Fall));
            return height * Out((t - Erupt) / 0.3) * (0.93 + 0.07 * FireDrawing.Noise(t * 2.2, seed)) * (1 - f * f);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            spray?.Advance(seconds);
            double t = spray?.Time ?? Floor(seconds * 120 + 1e-8) / 120;
            double h = Top(t), head = Head(t), k = Unit(t / Erupt);
            double thin = Smooth(Erupt, Erupt + 0.12, t) * (1 - 0.55 * Smooth(Fall, Gone, t));
            double opacity = Smooth(0, 0.2, t) * (1 - Smooth(4, 4.85, t));
            if (pass != PixelFxRenderPass.Front)
            {
                if (opacity > 0) Pool(PoolRadius(t), opacity);
                Waves(t, -1);
                FoamHead(t, h, head, true);
                spray?.DrawDrops(true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            Waves(t, 1);
            double foam = Smooth(Erupt, Erupt + 0.3, t) * (1 - Smooth(Gone - 0.3, 4.4, t));
            if (full && foam > 0) Lace(0, 0, 8 + 10 * foam, (8 + 10 * foam) * Ratio + 0.5, foam, t, seed);
            if (t < Erupt + 0.05) Mound(t, k);
            if (h < 1) Spurt(t);
            else Column(t, h, thin);
            if (head > 0 || h > 1 && t < Gone)
            {
                for (int i = 0; i < 7; i++)
                {
                    double a = i / 7.0 * Tau + t * 2.1, r = 4 + 2 * Sin(t * 5 + i * 1.7);
                    Billow(Cos(a) * r * 1.3, Sin(a) * r * Ratio - 2,
                        (1.6 + 1.2 * PixelFxRandom.At(i, seed + 4)) * Max(head, thin * 0.6));
                }
            }
            FoamHead(t, h, head, false);
            spray?.Contacts();
            spray?.DrawDrops(false);
            double f = (t - Erupt) / 0.07;
            if (f >= 0 && f < 1)
            {
                painter.Circle(0, -4, 7 * (1 - f * 0.4), White);
                painter.Shade(-12, -2.6, 12, 2.6, colors[6], static (x, y, c) =>
                {
                    double d = Sqrt(x / 12 * (x / 12) + y / 2.6 * (y / 2.6));
                    return d > 1 ? default : (d < 0.6 ? White : c, 1);
                });
            }
            spray?.DrawSpray();
            if (h > 1) painter.GlowLine(0, 0, 0, -h, 26, colors[4], 0.2 * thin);
            painter.Glow(0, -2, 46, colors[4], 0.24 * Max(head, t < Erupt ? 0.3 * k : 0));
            painter.Glow(0, 2, 60, colors[3], 0.12 * opacity);
        }

        private void Pool(double radius, double opacity)
        {
            double ry = radius * Ratio;
            for (int row = (int)Floor(-ry); row < ry; row++)
            for (int col = (int)Floor(-radius); col < radius; col++)
            {
                double dx = (col + 0.5) / radius, dy = (row + 0.5) / ry, d = dx * dx + dy * dy;
                if (d > 1) continue;
                painter.BlendPixel(col, row, colors[d < 0.15 ? 2 : 1], 0.6 * opacity * Min(1, (1 - d) * 4));
                if (row < 0 && d > 0.78 && d < 0.95) painter.BlendPixel(col, row, colors[4], 0.7 * opacity);
            }
        }

        private void Waves(double t, int half)
        {
            spray?.DrawRipples(half);
            double u = (t - Erupt) / 0.4;
            if (u > 0 && u < 1)
                Ring(0, 0.5, 6 + 42 * Out(u), Ratio, 1.5 * (1 - u), 3, 1.6 + 2 * u, half, u < 0.3, pattern: 9);
        }

        private void Mound(double t, double k)
        {
            double beat = Pow(Max(0, Sin(t * (8 + 18 * k * k))), 3);
            double r = 4 + 3.5 * k + 1.5 * beat, h = 1.5 + 3 * k + 3 * beat;
            painter.Shade(-r, -h, r, 0.5, (r, h, colors), static (x, y, s) =>
            {
                double dx = x / s.r, dy = y / s.h, d = dx * dx + dy * dy;
                if (d > 1) return default;
                double lit = -dx * 0.7 - dy * 0.7;
                if (d > 0.68) return (lit > 0.3 ? White : s.colors[lit > -0.15 ? 6 : 4], 1);
                return (s.colors[lit > 0.55 ? 6 : lit > 0.12 ? 5 : lit > -0.3 ? 4 : 3], 1);
            });
            painter.Dot(-r * 0.35, -h * 0.6, White);
            painter.Glow(0, -5, 16 + 16 * k + 8 * beat, colors[5], 0.06 + 0.12 * k + 0.12 * beat);
        }

        private void Spurt(double t)
        {
            double h = 0;
            foreach (var q in Spurts) h = Max(h, q.Height * Sin(PI * Unit((t - q.Start) / 0.2)));
            if (h <= 1) return;
            painter.Shade(-2, Floor(-h - 1), 3, 1, (h, colors), static (x, y, s) =>
            {
                double q = x / (1 + 0.8 * (1 + y / s.h));
                if (Abs(q) > 1) return default;
                return (q < -0.3 ? s.colors[6] : q < 0.35 ? White : s.colors[5], 1);
            });
            painter.Circle(0, -h, 1.3, colors[6]);
            painter.Dot(0, -h - 1, White);
            painter.GlowLine(0, 0, 0, -h, 8, colors[5], 0.3);
        }

        private void Column(double t, double h, double thin)
        {
            // The inclusive shader includes one row below the vent. JS treats its negative
            // fractional power as NaN, selecting the outer band across the whole row.
            painter.Shade(-22, Floor(-h - 2), 23, 1, (t, h, thin, seed, speed, height, colors), static (x, y, s) =>
            {
                double v = -y / s.h, sway = FireDrawing.Noise(s.t * 1.6 - y * 0.025, s.seed + 5) * 2.5 * v;
                double rag = Noise(-y * 0.2 - s.t * 11, x < sway ? 3 : 7, s.seed + 6) * (0.5 + 1.8 * v);
                double w = (3.6 + 7.5 * Pow(v, 1.8)) * s.thin + rag;
                double q = v < 0 ? double.NaN : (x - sway) / Max(1, w), aq = Abs(q);
                if (aq > 1) return default;
                double tau = (s.speed - Sqrt(Max(0, s.speed * s.speed - 2 * Gravity * Min(-y, s.height * 0.96)))) / Gravity;
                double streak = Noise(Floor(x) * 1.618 + 0.3, (tau - s.t) * 14, s.seed);
                double body = Noise(Floor((x + 40) / 2) * 2.3, (tau - s.t) * 5, s.seed + 1);
                int band = aq < 0.42 ? 0 : aq < 0.7 ? 1 : aq < 0.9 ? 2 : 3;
                if (q > 0.38) band++;
                if (streak > 0.28) band--;
                if (body < -0.4) band++;
                return (band <= 0 ? White : s.colors[7 - Min(4, band)], 1);
            });
            painter.GlowLine(0, 0, 0, -h, 16 + 8 * thin, colors[5], 0.12 * thin);
        }

        private void FoamHead(double t, double h, double k, bool back)
        {
            if (k <= 0.01 || h < 4) return;
            if (full && back)
            {
                for (int i = 0; i < 16; i++)
                {
                    int side = i % 2 == 1 ? 1 : -1;
                    double start = side * (5 + 9 * PixelFxRandom.At(i, seed + 20)) * k;
                    double length = (14 + 26 * PixelFxRandom.At(i, seed + 21)) * k;
                    double velocity = 70 + 50 * PixelFxRandom.At(i, seed + 22);
                    for (int j = 0; j < 3; j++)
                    {
                        double f = (t * velocity / length + j / 3.0 + PixelFxRandom.At(i, seed + 23)) % 1;
                        if (f >= 0.85) continue;
                        double x = start + side * f * f * 6, y = -h + 2 + f * length;
                        painter.Line(x, y, x + side * 0.6, y + (1 + 4 * f * (1 - f) * 2), colors[f < 0.4 ? 6 : f < 0.7 ? 5 : 4]);
                    }
                }
            }
            for (int i = 0; i < 12; i++)
            {
                double a = i / 12.0 * Tau + t * (i % 2 == 1 ? 1.3 : -1.1), z = Sin(a);
                if ((z < 0) != back) continue;
                double rho = (3 + 7 * PixelFxRandom.At(i, seed)) * k;
                double x = Cos(a) * rho * 1.25 + FireDrawing.Noise(t * 3 + i, seed + 8) * 2.5;
                double y = -h + z * rho * 0.45 + rho / 10 * 4 - 4 * (1 - rho / (10 * k))
                    + FireDrawing.Noise(t * 3 + i + 50, seed + 9) * 2.5;
                double r = (2 + 2.6 * PixelFxRandom.At(i, seed + 2) + 0.7 * Sin(t * 7 + i)) * k;
                if (back) Billow(x, y, r, ramp: rear);
                else
                {
                    painter.Circle(x + r * 0.15, y + r * 0.25, r, colors[4]);
                    painter.Circle(x, y, r * 0.82, colors[rho > 6 * k ? 5 : 6]);
                    painter.Circle(x - r * 0.25, y - r * 0.3, r * 0.5, White);
                }
            }
            if (!back) painter.Glow(0, -h - 2, 38, colors[5], 0.34 * k);
        }
    }
}
